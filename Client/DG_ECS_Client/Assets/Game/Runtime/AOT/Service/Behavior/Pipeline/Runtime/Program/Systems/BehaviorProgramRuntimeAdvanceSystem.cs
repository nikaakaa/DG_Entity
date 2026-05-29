using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorRuntimeStartInputTransferSystemGroup))]
[UpdateBefore(typeof(BehaviorResolverDeclarationCountResetSystem))]
public partial class BehaviorProgramRuntimeAdvanceSystem : SystemBase
{
    private const int DefaultRuntimeMaxStepsPerTick = 32;
    private const int DefaultWorldMaxBehaviorStepsPerTick = 1024;

    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        var currentTick = ReadSimulationTick();
        ResumeTickWaits(currentTick);

        var worldBudget = ReadWorldBudget();

        if (worldBudget <= 0)
        {
            return;
        }

        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRuntime),
            typeof(BehaviorDefinitionRef),
            typeof(BehaviorStackFrame));
        using var runtimeEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < runtimeEntities.Length && worldBudget > 0; i++)
        {
            AdvanceRuntime(runtimeEntities[i], currentTick, ref worldBudget);
        }
    }

    private void ResumeTickWaits(uint currentTick)
    {
        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRuntime),
            typeof(BehaviorWaitTick));
        using var runtimeEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < runtimeEntities.Length; i++)
        {
            var runtimeEntity = runtimeEntities[i];
            var runtime = EntityManager.GetComponentData<BehaviorRuntime>(runtimeEntity);

            if (runtime.State != BehaviorRuntimeState.WaitingForTick)
            {
                continue;
            }

            var wait = EntityManager.GetComponentData<BehaviorWaitTick>(runtimeEntity);

            if (currentTick < wait.ResumeTick)
            {
                continue;
            }

            runtime.State = BehaviorRuntimeState.Running;
            EntityManager.SetComponentData(runtimeEntity, runtime);
            EntityManager.RemoveComponent<BehaviorWaitTick>(runtimeEntity);
        }
    }

    private void AdvanceRuntime(Entity runtimeEntity, uint currentTick, ref int worldBudget)
    {
        var runtime = EntityManager.GetComponentData<BehaviorRuntime>(runtimeEntity);

        if (runtime.State != BehaviorRuntimeState.Running)
        {
            return;
        }

        var definitionRef = EntityManager.GetComponentData<BehaviorDefinitionRef>(runtimeEntity);

        if (definitionRef.Definition == Entity.Null
            || !EntityManager.Exists(definitionRef.Definition)
            || !EntityManager.HasBuffer<BehaviorStep>(definitionRef.Definition))
        {
            return;
        }

        var steps = EntityManager.GetBuffer<BehaviorStep>(definitionRef.Definition);
        var stack = EntityManager.GetBuffer<BehaviorStackFrame>(runtimeEntity);
        EnsureRootFrame(stack, definitionRef.Definition);

        var runtimeBudget = ReadRuntimeBudget(definitionRef.Definition);
        var runtimeSteps = 0;

        while (runtime.State == BehaviorRuntimeState.Running
            && runtimeSteps < runtimeBudget
            && worldBudget > 0)
        {
            var frameIndex = stack.Length - 1;
            var frame = stack[frameIndex];

            if (frame.StepIndex >= steps.Length)
            {
                runtime.State = BehaviorRuntimeState.Finished;
                break;
            }

            var step = steps[frame.StepIndex];
            runtimeSteps++;
            worldBudget--;

            ApplyStep(runtimeEntity, ref runtime, definitionRef.Definition, stack, frameIndex, frame, step, steps.Length, currentTick);
        }

        EntityManager.SetComponentData(runtimeEntity, runtime);
    }

    private void ApplyStep(
        Entity runtimeEntity,
        ref BehaviorRuntime runtime,
        Entity definition,
        DynamicBuffer<BehaviorStackFrame> stack,
        int frameIndex,
        BehaviorStackFrame frame,
        BehaviorStep step,
        int stepCount,
        uint currentTick)
    {
        switch (step.AdvanceMode)
        {
            case BehaviorStepAdvanceMode.SameTick:
                frame.StepIndex++;
                stack[frameIndex] = frame;
                break;
            case BehaviorStepAdvanceMode.NextTick:
                frame.StepIndex++;
                stack[frameIndex] = frame;
                runtime.State = BehaviorRuntimeState.WaitingForTick;
                SetWaitTick(runtimeEntity, currentTick + 1);
                break;
            case BehaviorStepAdvanceMode.WaitTicks:
                frame.StepIndex++;
                stack[frameIndex] = frame;
                runtime.State = BehaviorRuntimeState.WaitingForTick;
                SetWaitTick(runtimeEntity, currentTick + step.WaitTicks);
                break;
            case BehaviorStepAdvanceMode.WaitRequest:
                frame.StepIndex++;
                stack[frameIndex] = frame;
                CreateBehaviorRequest(runtimeEntity, runtime, step, currentTick);
                runtime.State = BehaviorRuntimeState.WaitingForRequest;
                break;
            case BehaviorStepAdvanceMode.Finish:
                runtime.State = BehaviorRuntimeState.Finished;
                break;
            case BehaviorStepAdvanceMode.Fail:
                runtime.State = BehaviorRuntimeState.Failed;
                break;
            case BehaviorStepAdvanceMode.BranchOnLastResult:
                ApplyBranch(runtimeEntity, ref runtime, definition, stack, frameIndex, frame, step, stepCount);
                break;
            case BehaviorStepAdvanceMode.Jump:
                ApplyJump(ref runtime, stack, frameIndex, frame, step.TargetStepIndex, stepCount);
                break;
        }
    }

    private void ApplyBranch(
        Entity runtimeEntity,
        ref BehaviorRuntime runtime,
        Entity definition,
        DynamicBuffer<BehaviorStackFrame> stack,
        int frameIndex,
        BehaviorStackFrame frame,
        BehaviorStep step,
        int stepCount)
    {
        if (!EntityManager.HasComponent<BehaviorLastResult>(runtimeEntity))
        {
            ApplyBranchFallback(ref runtime, stack, frameIndex, frame, step, stepCount);
            return;
        }

        var lastResult = EntityManager.GetComponentData<BehaviorLastResult>(runtimeEntity);

        if (TryFindTransition(definition, frame.StepIndex, lastResult, out var nextStepIndex))
        {
            ApplyJump(ref runtime, stack, frameIndex, frame, nextStepIndex, stepCount);
            return;
        }

        ApplyBranchFallback(ref runtime, stack, frameIndex, frame, step, stepCount);
    }

    private bool TryFindTransition(
        Entity definition,
        int fromStepIndex,
        BehaviorLastResult lastResult,
        out int nextStepIndex)
    {
        nextStepIndex = -1;

        if (!EntityManager.HasBuffer<BehaviorResultTransition>(definition))
        {
            return false;
        }

        var transitions = EntityManager.GetBuffer<BehaviorResultTransition>(definition);
        var anyReasonStep = -1;

        for (int i = 0; i < transitions.Length; i++)
        {
            var transition = transitions[i];

            if (transition.FromStepIndex != fromStepIndex
                || transition.ResultClassId != lastResult.ClassId)
            {
                continue;
            }

            if (transition.ReasonMatchMode == BehaviorResultReasonMatchMode.Exact
                && transition.ReasonId == lastResult.ReasonId)
            {
                nextStepIndex = transition.NextStepIndex;
                return true;
            }

            if (transition.ReasonMatchMode == BehaviorResultReasonMatchMode.Any)
            {
                anyReasonStep = transition.NextStepIndex;
            }
        }

        if (anyReasonStep < 0)
        {
            return false;
        }

        nextStepIndex = anyReasonStep;
        return true;
    }

    private void ApplyBranchFallback(
        ref BehaviorRuntime runtime,
        DynamicBuffer<BehaviorStackFrame> stack,
        int frameIndex,
        BehaviorStackFrame frame,
        BehaviorStep step,
        int stepCount)
    {
        if (step.BranchFallbackMode == BehaviorBranchFallbackMode.JumpToTarget)
        {
            ApplyJump(ref runtime, stack, frameIndex, frame, step.TargetStepIndex, stepCount);
            return;
        }

        runtime.State = BehaviorRuntimeState.Failed;
    }

    private static void ApplyJump(
        ref BehaviorRuntime runtime,
        DynamicBuffer<BehaviorStackFrame> stack,
        int frameIndex,
        BehaviorStackFrame frame,
        int nextStepIndex,
        int stepCount)
    {
        if (nextStepIndex < 0 || nextStepIndex >= stepCount)
        {
            runtime.State = BehaviorRuntimeState.Failed;
            return;
        }

        frame.StepIndex = nextStepIndex;
        stack[frameIndex] = frame;
    }

    private void CreateBehaviorRequest(
        Entity runtimeEntity,
        BehaviorRuntime runtime,
        BehaviorStep step,
        uint currentTick)
    {
        var runtimeId = EntityManager.GetComponentData<BehaviorRuntimeId>(runtimeEntity);
        var sequence = EntityManager.GetComponentData<BehaviorRequestSequence>(runtimeEntity);
        var requestId = new BehaviorRequestId
        {
            RuntimeId = runtimeId,
            LocalSequence = sequence.Next
        };

        sequence.Next++;
        EntityManager.SetComponentData(runtimeEntity, sequence);

        var requestEntity = EntityManager.CreateEntity();
        var target = BehaviorRuntimeRequestInputTransfer.ResolveTarget(EntityManager, runtimeEntity, step.RequestTypeId);
        EntityManager.AddComponentData(requestEntity, new BehaviorRequest
        {
            RequestId = requestId,
            Runtime = runtimeEntity,
            Owner = runtime.Owner,
            Anchor = runtime.Anchor,
            Actor = runtime.Owner,
            Target = target,
            RequestTypeId = step.RequestTypeId,
            CreatedTick = currentTick,
            Priority = step.Priority
        });
        BehaviorTagPolicyCopy.CopyRuntimePolicy(EntityManager, runtimeEntity, requestEntity);
        BehaviorTraceWriter.Append(
            EntityManager,
            requestEntity,
            currentTick,
            BehaviorTraceStage.RuntimeRequest,
            BehaviorTraceKind.RequestCreated,
            targetEntity: runtime.Owner);

        SetWaitRequest(runtimeEntity, requestId, step.ResultContinuationDelayTicks);
    }

    private void EnsureRootFrame(DynamicBuffer<BehaviorStackFrame> stack, Entity definition)
    {
        if (stack.Length > 0)
        {
            return;
        }

        stack.Add(new BehaviorStackFrame
        {
            Program = definition,
            StepIndex = 0,
            ReturnStepIndex = -1,
            LocalBase = 0
        });
    }

    private void SetWaitRequest(
        Entity runtimeEntity,
        BehaviorRequestId requestId,
        uint resultContinuationDelayTicks)
    {
        var wait = new BehaviorWaitRequest
        {
            RequestId = requestId,
            ResultContinuationDelayTicks = resultContinuationDelayTicks,
            RequestCreatedTick = ReadSimulationTick()
        };

        if (EntityManager.HasComponent<BehaviorWaitRequest>(runtimeEntity))
        {
            EntityManager.SetComponentData(runtimeEntity, wait);
            return;
        }

        EntityManager.AddComponentData(runtimeEntity, wait);
    }

    private void SetWaitTick(Entity runtimeEntity, uint resumeTick)
    {
        var wait = new BehaviorWaitTick { ResumeTick = resumeTick };

        if (EntityManager.HasComponent<BehaviorWaitTick>(runtimeEntity))
        {
            EntityManager.SetComponentData(runtimeEntity, wait);
            return;
        }

        EntityManager.AddComponentData(runtimeEntity, wait);
    }

    private int ReadRuntimeBudget(Entity definition)
    {
        var definitionConfig = EntityManager.GetComponentData<BehaviorDefinition>(definition);

        if (definitionConfig.RuntimeMaxStepsPerTick > 0)
        {
            return definitionConfig.RuntimeMaxStepsPerTick;
        }

        var settings = ReadSettings();
        return settings.DefaultRuntimeMaxStepsPerTick > 0
            ? settings.DefaultRuntimeMaxStepsPerTick
            : DefaultRuntimeMaxStepsPerTick;
    }

    private int ReadWorldBudget()
    {
        var settings = ReadSettings();
        return settings.WorldMaxBehaviorStepsPerTick > 0
            ? settings.WorldMaxBehaviorStepsPerTick
            : DefaultWorldMaxBehaviorStepsPerTick;
    }

    private BehaviorProgramRuntimeSettings ReadSettings()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorProgramRuntimeSettings));

        if (query.IsEmptyIgnoreFilter)
        {
            return default;
        }

        return EntityManager.GetComponentData<BehaviorProgramRuntimeSettings>(query.GetSingletonEntity());
    }

    private uint ReadSimulationTick()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }
}

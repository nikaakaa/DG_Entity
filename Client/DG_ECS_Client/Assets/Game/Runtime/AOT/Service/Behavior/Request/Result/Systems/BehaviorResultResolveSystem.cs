using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorControlRequestSystem))]
[UpdateBefore(typeof(BehaviorProgramRuntimeAdvanceSystem))]
public partial class BehaviorResultResolveSystem : SystemBase
{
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
        using var resultQuery = EntityManager.CreateEntityQuery(typeof(BehaviorResult));
        using var resultEntities = resultQuery.ToEntityArray(Allocator.Temp);

        if (resultEntities.Length == 0)
        {
            return;
        }

        using var runtimeQuery = EntityManager.CreateEntityQuery(
            typeof(BehaviorRuntime),
            typeof(BehaviorRuntimeId));
        using var runtimeEntities = runtimeQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < resultEntities.Length; i++)
        {
            var resultEntity = resultEntities[i];
            var result = EntityManager.GetComponentData<BehaviorResult>(resultEntity);

            if (!IsResultAvailable(resultEntity, result, currentTick))
            {
                continue;
            }

            if (!TryFindRuntime(runtimeEntities, result.RequestId.RuntimeId, out var runtimeEntity, out var runtime))
            {
                MarkResultClosed(resultEntity, BehaviorResultCloseReason.RuntimeMissing, currentTick);
                continue;
            }

            if (runtime.State != BehaviorRuntimeState.WaitingForRequest)
            {
                MarkResultClosed(
                    resultEntity,
                    IsTerminalState(runtime.State)
                        ? BehaviorResultCloseReason.RuntimeTerminal
                        : BehaviorResultCloseReason.RuntimeNotWaiting,
                    currentTick);
                continue;
            }

            if (!EntityManager.HasComponent<BehaviorWaitRequest>(runtimeEntity))
            {
                MarkResultClosed(resultEntity, BehaviorResultCloseReason.RuntimeNotWaiting, currentTick);
                continue;
            }

            var wait = EntityManager.GetComponentData<BehaviorWaitRequest>(runtimeEntity);

            if (!AreSameRequest(wait.RequestId, result.RequestId))
            {
                MarkResultClosed(resultEntity, BehaviorResultCloseReason.RequestMismatch, currentTick);
                continue;
            }

            ResolveResult(runtimeEntity, ref runtime, wait, result, currentTick);
            EntityManager.SetComponentData(runtimeEntity, runtime);
            MarkResultConsumed(resultEntity, currentTick);
        }
    }

    private void ResolveResult(
        Entity runtimeEntity,
        ref BehaviorRuntime runtime,
        BehaviorWaitRequest wait,
        BehaviorResult result,
        uint currentTick)
    {
        EntityManager.RemoveComponent<BehaviorWaitRequest>(runtimeEntity);
        SetLastResult(runtimeEntity, result, currentTick);

        if (wait.ResultContinuationDelayTicks > 0)
        {
            runtime.State = BehaviorRuntimeState.WaitingForTick;
            SetWaitTick(runtimeEntity, currentTick + wait.ResultContinuationDelayTicks);
            return;
        }

        runtime.State = BehaviorRuntimeState.Running;
    }

    private void SetLastResult(Entity runtimeEntity, BehaviorResult result, uint currentTick)
    {
        var lastResult = new BehaviorLastResult
        {
            RequestId = result.RequestId,
            Kind = result.Kind,
            ReasonId = result.ReasonId,
            Tick = currentTick
        };

        if (EntityManager.HasComponent<BehaviorLastResult>(runtimeEntity))
        {
            EntityManager.SetComponentData(runtimeEntity, lastResult);
            return;
        }

        EntityManager.AddComponentData(runtimeEntity, lastResult);
    }

    private bool TryFindRuntime(
        NativeArray<Entity> runtimeEntities,
        BehaviorRuntimeId runtimeId,
        out Entity runtimeEntity,
        out BehaviorRuntime runtime)
    {
        for (int i = 0; i < runtimeEntities.Length; i++)
        {
            runtimeEntity = runtimeEntities[i];
            var candidateId = EntityManager.GetComponentData<BehaviorRuntimeId>(runtimeEntity);

            if (candidateId.Value == runtimeId.Value)
            {
                runtime = EntityManager.GetComponentData<BehaviorRuntime>(runtimeEntity);
                return true;
            }
        }

        runtimeEntity = Entity.Null;
        runtime = default;
        return false;
    }

    private bool IsResultAvailable(Entity resultEntity, BehaviorResult result, uint currentTick)
    {
        return !EntityManager.HasComponent<BehaviorResultConsumed>(resultEntity)
            && !EntityManager.HasComponent<BehaviorResultClosed>(resultEntity)
            && result.ReadyTick <= currentTick;
    }

    private void MarkResultConsumed(Entity resultEntity, uint currentTick)
    {
        if (EntityManager.HasComponent<BehaviorResultConsumed>(resultEntity))
        {
            return;
        }

        EntityManager.AddComponentData(resultEntity, new BehaviorResultConsumed
        {
            Tick = currentTick
        });
    }

    private void MarkResultClosed(Entity resultEntity, BehaviorResultCloseReason reason, uint currentTick)
    {
        if (EntityManager.HasComponent<BehaviorResultClosed>(resultEntity)
            || EntityManager.HasComponent<BehaviorResultConsumed>(resultEntity))
        {
            return;
        }

        EntityManager.AddComponentData(resultEntity, new BehaviorResultClosed
        {
            Reason = reason,
            Tick = currentTick
        });
    }

    private static bool IsTerminalState(BehaviorRuntimeState state)
    {
        return state == BehaviorRuntimeState.Finished
            || state == BehaviorRuntimeState.Failed
            || state == BehaviorRuntimeState.Interrupted;
    }

    private static bool AreSameRequest(BehaviorRequestId left, BehaviorRequestId right)
    {
        return left.RuntimeId.Value == right.RuntimeId.Value
            && left.LocalSequence == right.LocalSequence;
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

    private uint ReadSimulationTick()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        var entity = query.GetSingletonEntity();
        return EntityManager.GetComponentData<SimulationTick>(entity).Value;
    }
}

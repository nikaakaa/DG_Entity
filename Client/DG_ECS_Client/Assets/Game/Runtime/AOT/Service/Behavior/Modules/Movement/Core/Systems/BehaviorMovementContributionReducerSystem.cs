using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorConsequenceReduceSystemGroup))]
public partial class BehaviorMovementContributionReducerSystem : SystemBase
{
    private EntityQuery tickQuery;
    private EntityQuery simulationTickQuery;
    private EntityQuery contributionQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        simulationTickQuery = GetEntityQuery(typeof(SimulationTick));
        contributionQuery = GetEntityQuery(typeof(BehaviorMovementContribution));
        RequireForUpdate(tickQuery);
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        var tick = ReadSimulationTick();
        using var subjects = contributionQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < subjects.Length; i++)
        {
            var subjectBody = subjects[i];

            if (!CanReduce(subjectBody, tick))
            {
                continue;
            }

            var contributions = EntityManager.GetBuffer<BehaviorMovementContribution>(subjectBody);
            var inputs = new NativeList<BehaviorMovementReductionInput>(Allocator.TempJob);

            for (int j = 0; j < contributions.Length; j++)
            {
                var contribution = contributions[j];

                if (contribution.Tick != tick)
                {
                    continue;
                }

                if (EntityManager.HasComponent<BehaviorRequestTerminal>(contribution.SourceRequestEntity))
                {
                    continue;
                }

                inputs.Add(new BehaviorMovementReductionInput
                {
                    RequestId = contribution.RequestId,
                    RequestEntity = contribution.SourceRequestEntity,
                    Direction = contribution.Direction,
                    Strength = contribution.Strength,
                    SourceKind = contribution.SourceKind,
                    Tick = contribution.Tick,
                    Priority = contribution.Priority,
                    StableSortKey = contribution.StableSortKey
                });
            }

            var currentSources = new NativeList<BehaviorMovementReductionSource>(math.max(1, inputs.Length), Allocator.TempJob);
            var jobResult = new NativeArray<BehaviorMovementReductionJobResult>(1, Allocator.TempJob);

            new BehaviorMovementReductionJob
            {
                Inputs = inputs.AsArray(),
                SubjectBody = subjectBody,
                Tick = tick,
                Result = jobResult,
                Sources = currentSources
            }.Schedule().Complete();

            var result = jobResult[0];

            if (result.HasDecision == 0)
            {
                ClearStaleContributionState(subjectBody);
                inputs.Dispose();
                currentSources.Dispose();
                jobResult.Dispose();
                continue;
            }

            var reduction = result.Reduction;
            EnsureSourceBuffer(subjectBody);
            var sources = EntityManager.GetBuffer<BehaviorMovementReductionSource>(subjectBody);
            sources.Clear();

            for (int j = 0; j < currentSources.Length; j++)
            {
                sources.Add(currentSources[j]);
            }

            inputs.Dispose();
            currentSources.Dispose();
            jobResult.Dispose();
            var reductions = EnsureReductionBuffer(subjectBody);
            reductions.Clear();
            reductions.Add(reduction);
            BehaviorTraceWriter.Append(
                EntityManager,
                reduction.RepresentativeRequestEntity,
                tick,
                BehaviorTraceStage.MovementReducer,
                BehaviorTraceKind.Reduced,
                detail: new FixedString64Bytes(reduction.Status.ToString()),
                targetEntity: subjectBody,
                cell: reduction.Direction);

            if (reduction.Status == BehaviorMovementReductionStatus.Neutralized)
            {
                TerminalSources(subjectBody, tick, BehaviorResultClasses.Blocked, BehaviorResultReasons.ConsequenceBlocked, "MovementNeutralized", BehaviorTraceKind.Neutralized);
            }
            else if (reduction.Status == BehaviorMovementReductionStatus.Unresolved)
            {
                TerminalSources(subjectBody, tick, BehaviorResultClasses.Failed, BehaviorResultReasons.ConsequenceFailed, "MovementUnresolved", BehaviorTraceKind.Unresolved);
            }

            ClearStaleContributionState(subjectBody);
            SetReductionGenerated(subjectBody, tick);
        }
    }

    private bool CanReduce(Entity subjectBody, uint tick)
    {
        if (!EntityLifecycle.CanUse(EntityManager, subjectBody))
        {
            return false;
        }

        if (!EntityManager.HasComponent<BehaviorMovementReductionGenerated>(subjectBody))
        {
            return true;
        }

        return EntityManager.GetComponentData<BehaviorMovementReductionGenerated>(subjectBody).Tick != tick;
    }

    private DynamicBuffer<BehaviorMovementReduction> EnsureReductionBuffer(Entity subjectBody)
    {
        return EntityManager.HasBuffer<BehaviorMovementReduction>(subjectBody)
            ? EntityManager.GetBuffer<BehaviorMovementReduction>(subjectBody)
            : EntityManager.AddBuffer<BehaviorMovementReduction>(subjectBody);
    }

    private void ClearStaleContributionState(Entity subjectBody)
    {
        if (EntityLifecycle.CanUse(EntityManager, subjectBody)
            && EntityManager.HasBuffer<BehaviorMovementContribution>(subjectBody))
        {
            EntityManager.RemoveComponent(subjectBody, ComponentType.ReadWrite<BehaviorMovementContribution>());
        }
    }

    private void SetReductionGenerated(Entity subjectBody, uint tick)
    {
        var generated = new BehaviorMovementReductionGenerated
        {
            Tick = tick
        };

        if (EntityManager.HasComponent<BehaviorMovementReductionGenerated>(subjectBody))
        {
            EntityManager.SetComponentData(subjectBody, generated);
            return;
        }

        EntityManager.AddComponentData(subjectBody, generated);
    }

    private void EnsureSourceBuffer(Entity subjectBody)
    {
        if (!EntityManager.HasBuffer<BehaviorMovementReductionSource>(subjectBody))
        {
            EntityManager.AddBuffer<BehaviorMovementReductionSource>(subjectBody);
        }
    }

    private void TerminalSources(
        Entity subjectBody,
        uint tick,
        BehaviorResultClassId ResultClassId,
        BehaviorResultReasonId reason,
        string detail,
        BehaviorTraceKind traceKind)
    {
        if (!EntityManager.HasBuffer<BehaviorMovementReductionSource>(subjectBody))
        {
            return;
        }

        var sources = EntityManager.GetBuffer<BehaviorMovementReductionSource>(subjectBody);
        var requests = new NativeList<Entity>(Allocator.Temp);

        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];

            if (source.Tick == tick)
            {
                requests.Add(source.RequestEntity);
            }
        }

        for (int i = 0; i < requests.Length; i++)
        {
            TerminalRequest(requests[i], tick, ResultClassId, reason, detail, traceKind);
        }

        requests.Dispose();
    }

    private void TerminalRequest(
        Entity requestEntity,
        uint tick,
        BehaviorResultClassId ResultClassId,
        BehaviorResultReasonId reason,
        string detail,
        BehaviorTraceKind traceKind)
    {
        BehaviorRequestTerminalWriter.TrySet(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.MovementReducer,
            traceKind,
            ResultClassId,
            reason,
            new FixedString64Bytes(detail));
    }

    private uint ReadSimulationTick()
    {
        if (simulationTickQuery.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(simulationTickQuery.GetSingletonEntity()).Value;
    }
}

public struct BehaviorMovementReductionJobResult
{
    public byte HasDecision;
    public BehaviorMovementReduction Reduction;
    public int SourceCount;
}

[BurstCompile]
public struct BehaviorMovementReductionJob : IJob
{
    [ReadOnly] public NativeArray<BehaviorMovementReductionInput> Inputs;
    public Entity SubjectBody;
    public uint Tick;
    public NativeArray<BehaviorMovementReductionJobResult> Result;
    public NativeList<BehaviorMovementReductionSource> Sources;

    public void Execute()
    {
        var hasDecision = BehaviorMovementReductionDecider.TryDecide(
            Inputs,
            SubjectBody,
            Tick,
            out var reduction,
            Sources);

        Result[0] = new BehaviorMovementReductionJobResult
        {
            HasDecision = hasDecision ? (byte)1 : (byte)0,
            Reduction = reduction,
            SourceCount = Sources.Length
        };
    }
}

public static class BehaviorMovementReductionDecider
{
    public static bool TryDecide(
        NativeArray<BehaviorMovementReductionInput> inputs,
        Entity subjectBody,
        uint tick,
        out BehaviorMovementReduction reduction,
        NativeList<BehaviorMovementReductionSource> sources)
    {
        sources.Clear();
        var right = 0;
        var up = 0;
        BehaviorMovementReductionInput representative = default;
        var hasRepresentative = false;

        for (int i = 0; i < inputs.Length; i++)
        {
            var input = inputs[i];

            if (input.Tick != tick)
            {
                continue;
            }

            if (!hasRepresentative || IsBetterInput(input, representative))
            {
                representative = input;
                hasRepresentative = true;
            }

            right += input.Direction.x * input.Strength;
            up += input.Direction.y * input.Strength;
            sources.Add(new BehaviorMovementReductionSource
            {
                RequestId = input.RequestId,
                RequestEntity = input.RequestEntity,
                SubjectBody = subjectBody,
                SourceKind = input.SourceKind,
                Tick = tick
            });
        }

        if (!hasRepresentative)
        {
            reduction = default;
            return false;
        }

        reduction = BuildReduction(subjectBody, tick, right, up, representative);
        return true;
    }

    private static BehaviorMovementReduction BuildReduction(
        Entity subjectBody,
        uint tick,
        int right,
        int up,
        BehaviorMovementReductionInput representative)
    {
        var direction = int2.zero;
        var strength = 0;
        var status = BehaviorMovementReductionStatus.Resolved;

        if (right == 0 && up == 0)
        {
            status = BehaviorMovementReductionStatus.Neutralized;
        }
        else if (right != 0 && up != 0)
        {
            status = BehaviorMovementReductionStatus.Unresolved;
        }
        else if (right != 0)
        {
            direction = new int2(math.sign(right), 0);
            strength = math.abs(right);
        }
        else
        {
            direction = new int2(0, math.sign(up));
            strength = math.abs(up);
        }

        return new BehaviorMovementReduction
        {
            SubjectBody = subjectBody,
            Direction = direction,
            Strength = strength,
            Status = status,
            Tick = tick,
            RepresentativeRequestId = representative.RequestId,
            RepresentativeRequestEntity = representative.RequestEntity,
            Priority = representative.Priority,
            StableSortKey = representative.StableSortKey
        };
    }

    private static bool IsBetterInput(BehaviorMovementReductionInput left, BehaviorMovementReductionInput right)
    {
        if (left.Priority != right.Priority)
        {
            return left.Priority > right.Priority;
        }

        if (left.StableSortKey != right.StableSortKey)
        {
            return left.StableSortKey < right.StableSortKey;
        }

        if (left.RequestId.RuntimeId.Value != right.RequestId.RuntimeId.Value)
        {
            return left.RequestId.RuntimeId.Value < right.RequestId.RuntimeId.Value;
        }

        return left.RequestId.LocalSequence < right.RequestId.LocalSequence;
    }
}

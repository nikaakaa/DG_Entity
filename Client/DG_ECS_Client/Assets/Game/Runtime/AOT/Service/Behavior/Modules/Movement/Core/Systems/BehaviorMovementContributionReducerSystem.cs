using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorConsequenceReduceSystemGroup))]
public partial class BehaviorMovementContributionReducerSystem : SystemBase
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

        var tick = ReadSimulationTick();
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorMovementContribution));
        using var subjects = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < subjects.Length; i++)
        {
            var subjectBody = subjects[i];

            if (!CanReduce(subjectBody, tick))
            {
                continue;
            }

            var contributions = EntityManager.GetBuffer<BehaviorMovementContribution>(subjectBody);
            var right = 0;
            var up = 0;
            BehaviorMovementContribution representative = default;
            var hasRepresentative = false;
            var currentSources = new NativeList<BehaviorMovementReductionSource>(Allocator.Temp);

            for (int j = 0; j < contributions.Length; j++)
            {
                var contribution = contributions[j];

                if (contribution.Tick != tick)
                {
                    continue;
                }

                if (!hasRepresentative || IsBetterContribution(contribution, representative))
                {
                    representative = contribution;
                    hasRepresentative = true;
                }

                right += contribution.Direction.x * contribution.Strength;
                up += contribution.Direction.y * contribution.Strength;
                currentSources.Add(new BehaviorMovementReductionSource
                {
                    RequestId = contribution.RequestId,
                    RequestEntity = contribution.SourceRequestEntity,
                    SubjectBody = subjectBody,
                    Tick = tick
                });
            }

            if (!hasRepresentative)
            {
                currentSources.Dispose();
                continue;
            }

            EnsureSourceBuffer(subjectBody);
            var sources = EntityManager.GetBuffer<BehaviorMovementReductionSource>(subjectBody);

            for (int j = 0; j < currentSources.Length; j++)
            {
                sources.Add(currentSources[j]);
            }

            currentSources.Dispose();
            var reduction = BuildReduction(subjectBody, tick, right, up, representative);
            EnsureReductionBuffer(subjectBody).Add(reduction);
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
                TerminalSources(subjectBody, tick, BehaviorResultKind.Blocked, BehaviorRequestTerminalReason.ConsequenceBlocked, "MovementNeutralized", BehaviorTraceKind.Neutralized);
            }
            else if (reduction.Status == BehaviorMovementReductionStatus.Unresolved)
            {
                TerminalSources(subjectBody, tick, BehaviorResultKind.Failed, BehaviorRequestTerminalReason.ConsequenceFailed, "MovementUnresolved", BehaviorTraceKind.Unresolved);
            }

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

    private BehaviorMovementReduction BuildReduction(
        Entity subjectBody,
        uint tick,
        int right,
        int up,
        BehaviorMovementContribution representative)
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
            RepresentativeRequestEntity = representative.SourceRequestEntity,
            Priority = representative.Priority,
            StableSortKey = representative.StableSortKey
        };
    }

    private DynamicBuffer<BehaviorMovementReduction> EnsureReductionBuffer(Entity subjectBody)
    {
        return EntityManager.HasBuffer<BehaviorMovementReduction>(subjectBody)
            ? EntityManager.GetBuffer<BehaviorMovementReduction>(subjectBody)
            : EntityManager.AddBuffer<BehaviorMovementReduction>(subjectBody);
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
        BehaviorResultKind resultKind,
        BehaviorRequestTerminalReason reason,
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
            TerminalRequest(requests[i], tick, resultKind, reason, detail, traceKind);
        }

        requests.Dispose();
    }

    private void TerminalRequest(
        Entity requestEntity,
        uint tick,
        BehaviorResultKind resultKind,
        BehaviorRequestTerminalReason reason,
        string detail,
        BehaviorTraceKind traceKind)
    {
        if (!EntityLifecycle.CanUse(EntityManager, requestEntity)
            || EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
        {
            return;
        }

        BehaviorTraceWriter.Append(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.MovementReducer,
            traceKind,
            reason,
            new FixedString64Bytes(detail));
        EntityManager.AddComponentData(requestEntity, new BehaviorRequestTerminal
        {
            ResultKind = resultKind,
            Reason = reason,
            Detail = new FixedString64Bytes(detail),
            ResultEmitted = 0,
            TerminalTick = tick
        });
    }

    private static bool IsBetterContribution(BehaviorMovementContribution left, BehaviorMovementContribution right)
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

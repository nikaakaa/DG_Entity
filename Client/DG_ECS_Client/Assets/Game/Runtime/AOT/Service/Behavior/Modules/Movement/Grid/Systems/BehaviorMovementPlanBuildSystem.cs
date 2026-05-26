using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorConsequenceResolveSystemGroup))]
[UpdateAfter(typeof(BehaviorMovementSolveSystem))]
public partial class BehaviorMovementPlanBuildSystem : SystemBase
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
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorMovementSolveOutcome));
        using var subjectBodies = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < subjectBodies.Length; i++)
        {
            var subjectBody = subjectBodies[i];
            var outcome = EntityManager.GetComponentData<BehaviorMovementSolveOutcome>(subjectBody);

            if (outcome.Tick != tick
                || outcome.Status != BehaviorMovementSolveOutcomeStatus.CanMove
                || !EntityLifecycle.CanUse(EntityManager, outcome.RepresentativeRequestEntity)
                || EntityManager.HasComponent<BehaviorRequestTerminal>(outcome.RepresentativeRequestEntity)
                || EntityManager.HasComponent<BehaviorConsequencePlanGenerated>(outcome.RepresentativeRequestEntity))
            {
                continue;
            }

            if (!TryCollectMembers(subjectBody, out var members))
            {
                FailRequest(outcome.RepresentativeRequestEntity, tick, "MissingResolvedBody");
                continue;
            }

            if (!TryCreatePlan(outcome, members, tick))
            {
                members.Dispose();
                continue;
            }

            members.Dispose();
        }
    }

    private bool TryCollectMembers(Entity subjectBody, out NativeList<Entity> members)
    {
        members = new NativeList<Entity>(Allocator.Temp);

        if (!EntityLifecycle.CanUse(EntityManager, subjectBody)
            || !EntityManager.HasBuffer<BodyMember>(subjectBody))
        {
            members.Dispose();
            members = default;
            return false;
        }

        var bodyMembers = EntityManager.GetBuffer<BodyMember>(subjectBody);

        for (int i = 0; i < bodyMembers.Length; i++)
        {
            AddUnique(members, bodyMembers[i].Member);
        }

        if (members.Length > 0)
        {
            return true;
        }

        members.Dispose();
        members = default;
        return false;
    }

    private bool TryCreatePlan(BehaviorMovementSolveOutcome outcome, NativeList<Entity> members, uint tick)
    {
        var requestEntity = outcome.RepresentativeRequestEntity;
        var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);
        var fromCells = new NativeList<int2>(Allocator.Temp);
        var toCells = new NativeList<int2>(Allocator.Temp);

        for (int i = 0; i < members.Length; i++)
        {
            var member = members[i];

            if (!EntityLifecycle.CanUse(EntityManager, member)
                || !EntityManager.HasComponent<GridPosition>(member))
            {
                fromCells.Dispose();
                toCells.Dispose();
                FailRequest(requestEntity, tick, "MissingMemberGridPosition");
                return false;
            }

            var fromCell = EntityManager.GetComponentData<GridPosition>(member).Value;
            fromCells.Add(fromCell);
            toCells.Add(fromCell + outcome.Direction);
        }

        var planId = new BehaviorConsequencePlanId
        {
            RequestId = request.RequestId,
            LocalSequence = 1
        };
        EnsurePlanBuffer(requestEntity).Add(new BehaviorConsequencePlan
        {
            PlanId = planId,
            RequestId = request.RequestId,
            PlanKind = BehaviorConsequencePlanKind.GridDisplacement,
            Status = BehaviorConsequencePlanStatus.Proposed,
            Priority = outcome.Priority,
            CreatedTick = tick,
            StableSortKey = outcome.StableSortKey
        });
        EnsureEffectBuffer(requestEntity);
        EnsureConflictKeyBuffer(requestEntity);
        var effects = EntityManager.GetBuffer<BehaviorGridDisplacementEffect>(requestEntity);
        var conflictKeys = EntityManager.GetBuffer<BehaviorPlanConflictKey>(requestEntity);

        for (int i = 0; i < members.Length; i++)
        {
            effects.Add(new BehaviorGridDisplacementEffect
            {
                PlanId = planId,
                RequestId = request.RequestId,
                Target = members[i],
                FromCell = fromCells[i],
                ToCell = toCells[i]
            });
            AddDisplacementConflictKeys(conflictKeys, planId, request.RequestId, members[i], toCells[i]);
        }

        EntityManager.AddComponentData(requestEntity, new BehaviorConsequencePlanGenerated { Tick = tick });
        AddPlanSources(outcome.SubjectBody, requestEntity, planId, request.RequestId, tick);
        fromCells.Dispose();
        toCells.Dispose();
        return true;
    }

    private DynamicBuffer<BehaviorConsequencePlan> EnsurePlanBuffer(Entity requestEntity)
    {
        return EntityManager.HasBuffer<BehaviorConsequencePlan>(requestEntity)
            ? EntityManager.GetBuffer<BehaviorConsequencePlan>(requestEntity)
            : EntityManager.AddBuffer<BehaviorConsequencePlan>(requestEntity);
    }

    private DynamicBuffer<BehaviorGridDisplacementEffect> EnsureEffectBuffer(Entity requestEntity)
    {
        return EntityManager.HasBuffer<BehaviorGridDisplacementEffect>(requestEntity)
            ? EntityManager.GetBuffer<BehaviorGridDisplacementEffect>(requestEntity)
            : EntityManager.AddBuffer<BehaviorGridDisplacementEffect>(requestEntity);
    }

    private DynamicBuffer<BehaviorPlanConflictKey> EnsureConflictKeyBuffer(Entity requestEntity)
    {
        return EntityManager.HasBuffer<BehaviorPlanConflictKey>(requestEntity)
            ? EntityManager.GetBuffer<BehaviorPlanConflictKey>(requestEntity)
            : EntityManager.AddBuffer<BehaviorPlanConflictKey>(requestEntity);
    }

    private DynamicBuffer<BehaviorConsequencePlanSource> EnsurePlanSourceBuffer(Entity requestEntity)
    {
        return EntityManager.HasBuffer<BehaviorConsequencePlanSource>(requestEntity)
            ? EntityManager.GetBuffer<BehaviorConsequencePlanSource>(requestEntity)
            : EntityManager.AddBuffer<BehaviorConsequencePlanSource>(requestEntity);
    }

    private static void AddDisplacementConflictKeys(
        DynamicBuffer<BehaviorPlanConflictKey> conflictKeys,
        BehaviorConsequencePlanId planId,
        BehaviorRequestId requestId,
        Entity target,
        int2 toCell)
    {
        conflictKeys.Add(new BehaviorPlanConflictKey
        {
            PlanId = planId,
            RequestId = requestId,
            KeyKind = BehaviorPlanConflictKeyKind.WriteGridPosition,
            TargetEntity = target,
            TargetCell = default
        });
        conflictKeys.Add(new BehaviorPlanConflictKey
        {
            PlanId = planId,
            RequestId = requestId,
            KeyKind = BehaviorPlanConflictKeyKind.OccupyGridCell,
            TargetEntity = Entity.Null,
            TargetCell = toCell
        });
        conflictKeys.Add(new BehaviorPlanConflictKey
        {
            PlanId = planId,
            RequestId = requestId,
            KeyKind = BehaviorPlanConflictKeyKind.MoveTarget,
            TargetEntity = target,
            TargetCell = default
        });
    }

    private void FailRequest(Entity requestEntity, uint tick, string detail)
    {
        if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
        {
            return;
        }

        EntityManager.AddComponentData(requestEntity, new BehaviorRequestTerminal
        {
            ResultKind = BehaviorResultKind.Failed,
            Reason = BehaviorRequestTerminalReason.ConsequenceFailed,
            Detail = new FixedString64Bytes(detail),
            ResultEmitted = 0,
            TerminalTick = tick
        });
    }

    private void AddPlanSources(
        Entity subjectBody,
        Entity representativeRequestEntity,
        BehaviorConsequencePlanId planId,
        BehaviorRequestId planRequestId,
        uint tick)
    {
        if (!EntityManager.HasBuffer<BehaviorMovementReductionSource>(subjectBody))
        {
            return;
        }

        var planSources = EnsurePlanSourceBuffer(representativeRequestEntity);
        var sources = EntityManager.GetBuffer<BehaviorMovementReductionSource>(subjectBody);

        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];

            if (source.Tick != tick)
            {
                continue;
            }

            planSources.Add(new BehaviorConsequencePlanSource
            {
                PlanId = planId,
                PlanRequestId = planRequestId,
                SourceRequestId = source.RequestId,
                SourceRequestEntity = source.RequestEntity,
                Tick = tick,
                SourceRole = source.RequestEntity == representativeRequestEntity
                    ? BehaviorConsequencePlanSourceRole.Representative
                    : BehaviorConsequencePlanSourceRole.Associated
            });
        }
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

    private static void AddUnique(NativeList<Entity> members, Entity member)
    {
        if (!Contains(members, member))
        {
            members.Add(member);
        }
    }

    private static bool Contains(NativeList<Entity> members, Entity member)
    {
        for (int i = 0; i < members.Length; i++)
        {
            if (members[i] == member)
            {
                return true;
            }
        }

        return false;
    }
}

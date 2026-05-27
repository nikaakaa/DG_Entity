using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public static class BehaviorConsequenceFailure
{
    public static void Fail(
        EntityManager entityManager,
        Entity requestEntity,
        uint tick,
        BehaviorTraceStage traceStage,
        BehaviorConsequenceTerminalDetail detail)
    {
        Fail(entityManager, requestEntity, tick, traceStage, BehaviorConsequenceTerminalDetails.ToFixedString(detail));
    }

    public static void Fail(
        EntityManager entityManager,
        Entity requestEntity,
        uint tick,
        BehaviorTraceStage traceStage,
        FixedString64Bytes detail)
    {
        if (entityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
        {
            return;
        }

        BehaviorTraceWriter.Append(
            entityManager,
            requestEntity,
            tick,
            traceStage,
            BehaviorTraceKind.Failed,
            BehaviorRequestTerminalReason.ConsequenceFailed,
            detail);
        entityManager.AddComponentData(requestEntity, new BehaviorRequestTerminal
        {
            ResultKind = BehaviorResultKind.Failed,
            Reason = BehaviorRequestTerminalReason.ConsequenceFailed,
            Detail = detail,
            ResultEmitted = 0,
            TerminalTick = tick
        });
    }
}

public static class BehaviorConsequenceGridDisplacementPlanWriter
{
    public static BehaviorConsequencePlanId CreatePlan(
        EntityManager entityManager,
        Entity requestEntity,
        BehaviorRequest request,
        int priority,
        ulong stableSortKey,
        uint tick)
    {
        var planId = new BehaviorConsequencePlanId
        {
            RequestId = request.RequestId,
            LocalSequence = 1
        };
        EnsurePlanBuffer(entityManager, requestEntity).Add(new BehaviorConsequencePlan
        {
            PlanId = planId,
            RequestId = request.RequestId,
            PlanKind = BehaviorConsequencePlanKind.GridDisplacement,
            Status = BehaviorConsequencePlanStatus.Proposed,
            Priority = priority,
            CreatedTick = tick,
            StableSortKey = stableSortKey
        });

        if (entityManager.HasComponent<BehaviorConsequencePlanGenerated>(requestEntity))
        {
            entityManager.SetComponentData(requestEntity, new BehaviorConsequencePlanGenerated { Tick = tick });
        }
        else
        {
            entityManager.AddComponentData(requestEntity, new BehaviorConsequencePlanGenerated { Tick = tick });
        }

        return planId;
    }

    public static void AddGridDisplacementEffect(
        EntityManager entityManager,
        Entity requestEntity,
        BehaviorConsequencePlanId planId,
        BehaviorRequestId requestId,
        Entity target,
        int2 fromCell,
        int2 toCell)
    {
        EnsureEffectBuffer(entityManager, requestEntity).Add(new BehaviorGridDisplacementEffect
        {
            PlanId = planId,
            RequestId = requestId,
            Target = target,
            FromCell = fromCell,
            ToCell = toCell
        });
        AddDisplacementConflictKeys(
            EnsureConflictKeyBuffer(entityManager, requestEntity),
            planId,
            requestId,
            target,
            toCell);
    }

    public static void AddSource(
        EntityManager entityManager,
        Entity planRequestEntity,
        BehaviorConsequencePlanId planId,
        BehaviorRequestId planRequestId,
        BehaviorRequestId sourceRequestId,
        Entity sourceRequestEntity,
        uint tick,
        BehaviorConsequencePlanSourceRole sourceRole)
    {
        EnsurePlanSourceBuffer(entityManager, planRequestEntity).Add(new BehaviorConsequencePlanSource
        {
            PlanId = planId,
            PlanRequestId = planRequestId,
            SourceRequestId = sourceRequestId,
            SourceRequestEntity = sourceRequestEntity,
            Tick = tick,
            SourceRole = sourceRole
        });
    }

    private static DynamicBuffer<BehaviorConsequencePlan> EnsurePlanBuffer(
        EntityManager entityManager,
        Entity requestEntity)
    {
        return entityManager.HasBuffer<BehaviorConsequencePlan>(requestEntity)
            ? entityManager.GetBuffer<BehaviorConsequencePlan>(requestEntity)
            : entityManager.AddBuffer<BehaviorConsequencePlan>(requestEntity);
    }

    private static DynamicBuffer<BehaviorGridDisplacementEffect> EnsureEffectBuffer(
        EntityManager entityManager,
        Entity requestEntity)
    {
        return entityManager.HasBuffer<BehaviorGridDisplacementEffect>(requestEntity)
            ? entityManager.GetBuffer<BehaviorGridDisplacementEffect>(requestEntity)
            : entityManager.AddBuffer<BehaviorGridDisplacementEffect>(requestEntity);
    }

    private static DynamicBuffer<BehaviorPlanConflictKey> EnsureConflictKeyBuffer(
        EntityManager entityManager,
        Entity requestEntity)
    {
        return entityManager.HasBuffer<BehaviorPlanConflictKey>(requestEntity)
            ? entityManager.GetBuffer<BehaviorPlanConflictKey>(requestEntity)
            : entityManager.AddBuffer<BehaviorPlanConflictKey>(requestEntity);
    }

    private static DynamicBuffer<BehaviorConsequencePlanSource> EnsurePlanSourceBuffer(
        EntityManager entityManager,
        Entity requestEntity)
    {
        return entityManager.HasBuffer<BehaviorConsequencePlanSource>(requestEntity)
            ? entityManager.GetBuffer<BehaviorConsequencePlanSource>(requestEntity)
            : entityManager.AddBuffer<BehaviorConsequencePlanSource>(requestEntity);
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
}

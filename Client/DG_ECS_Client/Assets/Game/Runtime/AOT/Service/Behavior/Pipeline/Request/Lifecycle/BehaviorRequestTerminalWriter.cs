using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public static class BehaviorRequestTerminalWriter
{
    public static bool TrySet(
        EntityManager entityManager,
        Entity requestEntity,
        uint tick,
        BehaviorTraceStage stage,
        BehaviorTraceKind traceKind,
        BehaviorResultClassId resultClassId,
        BehaviorResultReasonId reason,
        FixedString64Bytes detail,
        Entity targetEntity = default,
        int2 cell = default,
        BehaviorConsequencePlanId planId = default,
        Entity relatedRequestEntity = default,
        BehaviorRequestId relatedRequestId = default,
        BehaviorModuleId moduleId = default,
        BehaviorTraceStageId stageId = default,
        BehaviorTraceKindId kindId = default,
        FixedString64Bytes label = default)
    {
        if (!CanWrite(entityManager, requestEntity))
        {
            return false;
        }

        BehaviorTraceWriter.Append(
            entityManager,
            requestEntity,
            tick,
            stage,
            traceKind,
            reason,
            detail,
            targetEntity,
            cell,
            planId,
            relatedRequestEntity,
            relatedRequestId,
            moduleId,
            stageId,
            kindId,
            label);
        entityManager.AddComponentData(requestEntity, BuildTerminal(resultClassId, reason, detail, tick));
        return true;
    }

    public static bool TryMark(
        EntityManager entityManager,
        Entity requestEntity,
        uint tick,
        BehaviorResultClassId resultClassId,
        BehaviorResultReasonId reason,
        FixedString64Bytes detail)
    {
        if (!CanWrite(entityManager, requestEntity))
        {
            return false;
        }

        entityManager.AddComponentData(requestEntity, BuildTerminal(resultClassId, reason, detail, tick));
        return true;
    }

    private static bool CanWrite(EntityManager entityManager, Entity requestEntity)
    {
        return EntityLifecycle.CanUse(entityManager, requestEntity)
            && !entityManager.HasComponent<BehaviorRequestTerminal>(requestEntity);
    }

    private static BehaviorRequestTerminal BuildTerminal(
        BehaviorResultClassId resultClassId,
        BehaviorResultReasonId reason,
        FixedString64Bytes detail,
        uint tick)
    {
        return new BehaviorRequestTerminal
        {
            ResultClassId = resultClassId,
            ReasonId = reason,
            Detail = detail,
            ResultEmitted = 0,
            TerminalTick = tick
        };
    }
}

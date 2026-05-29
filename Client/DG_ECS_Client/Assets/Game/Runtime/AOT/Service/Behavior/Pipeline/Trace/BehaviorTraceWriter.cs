using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public static class BehaviorTraceWriter
{
    public static void Append(
        EntityManager entityManager,
        Entity requestEntity,
        uint tick,
        BehaviorTraceStage stage,
        BehaviorTraceKind kind,
        BehaviorResultReasonId reasonId = default,
        FixedString64Bytes detail = default,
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
        if (requestEntity == Entity.Null
            || !entityManager.Exists(requestEntity)
            || !entityManager.HasComponent<BehaviorRequest>(requestEntity))
        {
            return;
        }

        if (!IsEnabled(entityManager))
        {
            return;
        }

        var request = entityManager.GetComponentData<BehaviorRequest>(requestEntity);

        if (relatedRequestEntity != Entity.Null
            && relatedRequestId.Value == 0
            && entityManager.Exists(relatedRequestEntity)
            && entityManager.HasComponent<BehaviorRequest>(relatedRequestEntity))
        {
            relatedRequestId = entityManager.GetComponentData<BehaviorRequest>(relatedRequestEntity).RequestId;
        }

        var buffer = entityManager.HasBuffer<BehaviorTraceRecord>(requestEntity)
            ? entityManager.GetBuffer<BehaviorTraceRecord>(requestEntity)
            : entityManager.AddBuffer<BehaviorTraceRecord>(requestEntity);

        while (buffer.Length >= BehaviorTraceCapacity.MaxRecords)
        {
            buffer.RemoveAt(0);
        }

        buffer.Add(new BehaviorTraceRecord
        {
            Tick = tick,
            Stage = stage,
            Kind = kind,
            ModuleId = moduleId,
            StageId = stageId,
            KindId = kindId,
            RequestId = request.RequestId,
            RequestEntity = requestEntity,
            RelatedRequestId = relatedRequestId,
            RelatedRequestEntity = relatedRequestEntity,
            PlanId = planId,
            TargetEntity = targetEntity,
            Cell = cell,
            ReasonId = reasonId.Value == 0 ? BehaviorResultReasons.None : reasonId,
            Detail = detail,
            Label = label
        });
    }

    private static bool IsEnabled(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorTraceSettings));

        if (query.IsEmptyIgnoreFilter)
        {
            return true;
        }

        return entityManager.GetComponentData<BehaviorTraceSettings>(query.GetSingletonEntity()).Enabled != 0;
    }
}

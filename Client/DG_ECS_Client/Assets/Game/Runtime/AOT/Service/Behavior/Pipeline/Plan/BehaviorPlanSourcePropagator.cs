using Unity.Collections;
using Unity.Entities;

public static class BehaviorPlanSourcePropagator
{
    public static void Propagate(
        EntityManager entityManager,
        Entity planRequestEntity,
        BehaviorConsequencePlanId planId,
        uint tick,
        BehaviorTraceStage stage,
        BehaviorTraceKind traceKind,
        BehaviorResultClassId ResultClassId,
        BehaviorResultReasonId reason,
        FixedString64Bytes detail)
    {
        if (!entityManager.HasBuffer<BehaviorConsequencePlanSource>(planRequestEntity))
        {
            return;
        }

        var sources = entityManager.GetBuffer<BehaviorConsequencePlanSource>(planRequestEntity);
        var requests = new NativeList<Entity>(Allocator.Temp);

        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];

            if (source.Tick != tick || !AreSamePlan(source.PlanId, planId))
            {
                continue;
            }

            AddUnique(requests, source.SourceRequestEntity);
        }

        for (int i = 0; i < requests.Length; i++)
        {
            BehaviorRequestTerminalWriter.TrySet(
                entityManager,
                requests[i],
                tick,
                stage,
                traceKind,
                ResultClassId,
                reason,
                detail,
                planId: planId);
        }

        requests.Dispose();
    }

    private static bool AreSamePlan(BehaviorConsequencePlanId left, BehaviorConsequencePlanId right)
    {
        return left.RequestId.RuntimeId.Value == right.RequestId.RuntimeId.Value
            && left.RequestId.LocalSequence == right.RequestId.LocalSequence
            && left.LocalSequence == right.LocalSequence;
    }

    private static void AddUnique(NativeList<Entity> requests, Entity requestEntity)
    {
        for (int i = 0; i < requests.Length; i++)
        {
            if (requests[i] == requestEntity)
            {
                return;
            }
        }

        requests.Add(requestEntity);
    }
}

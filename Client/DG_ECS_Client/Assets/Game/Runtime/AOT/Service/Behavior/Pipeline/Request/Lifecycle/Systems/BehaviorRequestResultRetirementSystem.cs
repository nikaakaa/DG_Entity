using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorRequestResultLifecycleSystem))]
public partial class BehaviorRequestResultRetirementSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.Cleanup) == 0)
        {
            return;
        }

        RetireOrphanResults();
        CleanupConsumedRequests();
        CleanupConsumedResults();
        CleanupClosedResults();
    }

    private void CleanupConsumedRequests()
    {
        using var resultQuery = EntityManager.CreateEntityQuery(typeof(BehaviorResult));
        using var resultEntities = resultQuery.ToEntityArray(Allocator.Temp);

        using var requestQuery = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorRequestTerminal));
        using var requestEntities = requestQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];
            var terminal = EntityManager.GetComponentData<BehaviorRequestTerminal>(requestEntity);

            if (terminal.ResultEmitted == 0)
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (!HasFinalizedResult(resultEntities, request.RequestId))
            {
                continue;
            }

            EntityManager.DestroyEntity(requestEntity);
        }
    }

    private void CleanupConsumedResults()
    {
        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorResult),
            typeof(BehaviorResultConsumed));
        using var resultEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < resultEntities.Length; i++)
        {
            EntityManager.DestroyEntity(resultEntities[i]);
        }
    }

    private void RetireOrphanResults()
    {
        var currentTick = ReadSimulationTick();
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorResult));
        using var resultEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < resultEntities.Length; i++)
        {
            var resultEntity = resultEntities[i];

            if (EntityManager.HasComponent<BehaviorResultConsumed>(resultEntity)
                || EntityManager.HasComponent<BehaviorResultClosed>(resultEntity))
            {
                continue;
            }

            var result = EntityManager.GetComponentData<BehaviorResult>(resultEntity);
            var decision = BehaviorResultRuntimePolicy.Decide(
                EntityManager,
                resultEntity,
                result,
                currentTick,
                out _,
                out _,
                out var closeReason);

            if (decision == BehaviorResultDecision.TooEarly)
            {
                continue;
            }

            if (decision == BehaviorResultDecision.Deliver)
            {
                AppendDeliverDiagnosis(result, currentTick);
                continue;
            }

            MarkResultClosed(resultEntity, closeReason, currentTick);
        }
    }

    private void CleanupClosedResults()
    {
        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorResult),
            typeof(BehaviorResultClosed));
        using var resultEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < resultEntities.Length; i++)
        {
            EntityManager.DestroyEntity(resultEntities[i]);
        }
    }

    private bool HasFinalizedResult(NativeArray<Entity> resultEntities, BehaviorRequestId requestId)
    {
        for (int i = 0; i < resultEntities.Length; i++)
        {
            var result = EntityManager.GetComponentData<BehaviorResult>(resultEntities[i]);

            if (AreSameRequest(result.RequestId, requestId)
                && (EntityManager.HasComponent<BehaviorResultConsumed>(resultEntities[i])
                    || EntityManager.HasComponent<BehaviorResultClosed>(resultEntities[i])))
            {
                return true;
            }
        }

        return false;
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

    private void AppendDeliverDiagnosis(BehaviorResult result, uint currentTick)
    {
        if (!TryFindRequestEntity(result.RequestId, out var requestEntity))
        {
            return;
        }

        BehaviorTraceWriter.Append(
            EntityManager,
            requestEntity,
            currentTick,
            BehaviorTraceStage.RequestLifecycle,
            BehaviorTraceKind.Failed,
            detail: new FixedString64Bytes("RetireDeliverDiagnosis"));
    }

    private bool TryFindRequestEntity(BehaviorRequestId requestId, out Entity requestEntity)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorRequest));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            requestEntity = requestEntities[i];
            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (AreSameRequest(request.RequestId, requestId))
            {
                return true;
            }
        }

        requestEntity = Entity.Null;
        return false;
    }

    private static bool AreSameRequest(BehaviorRequestId left, BehaviorRequestId right)
    {
        return left.RuntimeId.Value == right.RuntimeId.Value
            && left.LocalSequence == right.LocalSequence;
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

using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorRequestResultLifecycleSystem))]
public partial class BehaviorRequestResultCleanupSystem : SystemBase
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

        CloseOrphanResults();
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

    private void CloseOrphanResults()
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

            if (result.ReadyTick > currentTick
                || HasMatchingWaitingRuntime(result.RequestId))
            {
                continue;
            }

            EntityManager.AddComponentData(resultEntity, new BehaviorResultClosed
            {
                Reason = GetCloseReason(result.RequestId),
                Tick = currentTick
            });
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

    private bool HasMatchingWaitingRuntime(BehaviorRequestId requestId)
    {
        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRuntime),
            typeof(BehaviorRuntimeId));
        using var runtimeEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < runtimeEntities.Length; i++)
        {
            var candidateId = EntityManager.GetComponentData<BehaviorRuntimeId>(runtimeEntities[i]);

            if (candidateId.Value != requestId.RuntimeId.Value)
            {
                continue;
            }

            var runtime = EntityManager.GetComponentData<BehaviorRuntime>(runtimeEntities[i]);

            if (runtime.State != BehaviorRuntimeState.WaitingForRequest
                || !EntityManager.HasComponent<BehaviorWaitRequest>(runtimeEntities[i]))
            {
                return false;
            }

            var wait = EntityManager.GetComponentData<BehaviorWaitRequest>(runtimeEntities[i]);
            return AreSameRequest(wait.RequestId, requestId);
        }

        return false;
    }

    private BehaviorResultCloseReason GetCloseReason(BehaviorRequestId requestId)
    {
        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRuntime),
            typeof(BehaviorRuntimeId));
        using var runtimeEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < runtimeEntities.Length; i++)
        {
            var candidateId = EntityManager.GetComponentData<BehaviorRuntimeId>(runtimeEntities[i]);

            if (candidateId.Value != requestId.RuntimeId.Value)
            {
                continue;
            }

            var runtime = EntityManager.GetComponentData<BehaviorRuntime>(runtimeEntities[i]);

            if (runtime.State == BehaviorRuntimeState.Finished
                || runtime.State == BehaviorRuntimeState.Failed
                || runtime.State == BehaviorRuntimeState.Interrupted)
            {
                return BehaviorResultCloseReason.RuntimeTerminal;
            }

            if (runtime.State == BehaviorRuntimeState.WaitingForRequest
                && EntityManager.HasComponent<BehaviorWaitRequest>(runtimeEntities[i]))
            {
                return BehaviorResultCloseReason.RequestMismatch;
            }

            return BehaviorResultCloseReason.RuntimeNotWaiting;
        }

        return BehaviorResultCloseReason.RuntimeMissing;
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

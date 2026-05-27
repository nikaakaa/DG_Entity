using Unity.Collections;
using Unity.Entities;

public enum BehaviorResultDecision : byte
{
    TooEarly = 0,
    Deliver = 1,
    Close = 2
}

public static class BehaviorResultRuntimePolicy
{
    public static BehaviorResultDecision Decide(
        EntityManager entityManager,
        Entity resultEntity,
        BehaviorResult result,
        uint currentTick,
        out Entity runtimeEntity,
        out BehaviorWaitRequest wait,
        out BehaviorResultCloseReason closeReason)
    {
        if (result.ReadyTick > currentTick)
        {
            runtimeEntity = Entity.Null;
            wait = default;
            closeReason = BehaviorResultCloseReason.None;
            return BehaviorResultDecision.TooEarly;
        }

        using var query = entityManager.CreateEntityQuery(
            typeof(BehaviorRuntime),
            typeof(BehaviorRuntimeId));
        using var runtimeEntities = query.ToEntityArray(Allocator.Temp);

        return Decide(
            entityManager,
            runtimeEntities,
            resultEntity,
            result,
            currentTick,
            out runtimeEntity,
            out wait,
            out closeReason);
    }

    public static BehaviorResultDecision Decide(
        EntityManager entityManager,
        NativeArray<Entity> runtimeEntities,
        Entity resultEntity,
        BehaviorResult result,
        uint currentTick,
        out Entity runtimeEntity,
        out BehaviorWaitRequest wait,
        out BehaviorResultCloseReason closeReason)
    {
        runtimeEntity = Entity.Null;
        wait = default;
        closeReason = BehaviorResultCloseReason.None;

        if (result.ReadyTick > currentTick)
        {
            return BehaviorResultDecision.TooEarly;
        }

        if (!TryFindRuntime(entityManager, runtimeEntities, result.RequestId.RuntimeId, out runtimeEntity, out var runtime))
        {
            closeReason = BehaviorResultCloseReason.RuntimeMissing;
            return BehaviorResultDecision.Close;
        }

        if (IsTerminalState(runtime.State))
        {
            closeReason = BehaviorResultCloseReason.RuntimeTerminal;
            return BehaviorResultDecision.Close;
        }

        if (runtime.State != BehaviorRuntimeState.WaitingForRequest
            || !entityManager.HasComponent<BehaviorWaitRequest>(runtimeEntity))
        {
            closeReason = BehaviorResultCloseReason.RuntimeNotWaiting;
            return BehaviorResultDecision.Close;
        }

        var candidateWait = entityManager.GetComponentData<BehaviorWaitRequest>(runtimeEntity);

        if (!AreSameRequest(candidateWait.RequestId, result.RequestId))
        {
            closeReason = BehaviorResultCloseReason.RequestMismatch;
            return BehaviorResultDecision.Close;
        }

        wait = candidateWait;
        return BehaviorResultDecision.Deliver;
    }

    private static bool TryFindRuntime(
        EntityManager entityManager,
        NativeArray<Entity> runtimeEntities,
        BehaviorRuntimeId runtimeId,
        out Entity runtimeEntity,
        out BehaviorRuntime runtime)
    {
        for (int i = 0; i < runtimeEntities.Length; i++)
        {
            runtimeEntity = runtimeEntities[i];
            var candidateId = entityManager.GetComponentData<BehaviorRuntimeId>(runtimeEntity);

            if (candidateId.Value == runtimeId.Value)
            {
                runtime = entityManager.GetComponentData<BehaviorRuntime>(runtimeEntity);
                return true;
            }
        }

        runtimeEntity = Entity.Null;
        runtime = default;
        return false;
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
}

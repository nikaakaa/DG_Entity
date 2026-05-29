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
        FixedString64Bytes detail)
    {
        BehaviorRequestTerminalWriter.TrySet(
            entityManager,
            requestEntity,
            tick,
            traceStage,
            BehaviorTraceKind.Failed,
            BehaviorResultClasses.Failed,
            BehaviorResultReasons.ConsequenceFailed,
            detail);
    }
}

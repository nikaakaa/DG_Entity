using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorControlRequestSystem))]
[UpdateBefore(typeof(BehaviorProgramRuntimeAdvanceSystem))]
public partial class BehaviorResultResolveSystem : SystemBase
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

        var currentTick = ReadSimulationTick();
        using var resultQuery = EntityManager.CreateEntityQuery(typeof(BehaviorResult));
        using var resultEntities = resultQuery.ToEntityArray(Allocator.Temp);

        if (resultEntities.Length == 0)
        {
            return;
        }

        for (int i = 0; i < resultEntities.Length; i++)
        {
            var resultEntity = resultEntities[i];
            var result = EntityManager.GetComponentData<BehaviorResult>(resultEntity);

            if (!IsResultAvailable(resultEntity, result, currentTick))
            {
                continue;
            }

            var decision = BehaviorResultRuntimePolicy.Decide(
                EntityManager,
                resultEntity,
                result,
                currentTick,
                out var runtimeEntity,
                out var wait,
                out var closeReason);

            if (decision == BehaviorResultDecision.TooEarly)
            {
                continue;
            }

            if (decision == BehaviorResultDecision.Close)
            {
                MarkResultClosed(resultEntity, closeReason, currentTick);
                continue;
            }

            var runtime = EntityManager.GetComponentData<BehaviorRuntime>(runtimeEntity);
            ResolveResult(runtimeEntity, ref runtime, wait, result, currentTick);
            EntityManager.SetComponentData(runtimeEntity, runtime);
            MarkResultConsumed(resultEntity, currentTick);
        }
    }

    private void ResolveResult(
        Entity runtimeEntity,
        ref BehaviorRuntime runtime,
        BehaviorWaitRequest wait,
        BehaviorResult result,
        uint currentTick)
    {
        EntityManager.RemoveComponent<BehaviorWaitRequest>(runtimeEntity);
        SetLastResult(runtimeEntity, result, currentTick);

        if (wait.ResultContinuationDelayTicks > 0)
        {
            runtime.State = BehaviorRuntimeState.WaitingForTick;
            SetWaitTick(runtimeEntity, currentTick + wait.ResultContinuationDelayTicks);
            return;
        }

        runtime.State = BehaviorRuntimeState.Running;
    }

    private void SetLastResult(Entity runtimeEntity, BehaviorResult result, uint currentTick)
    {
        var lastResult = new BehaviorLastResult
        {
            RequestId = result.RequestId,
            ClassId = result.ClassId,
            ReasonId = result.ReasonId,
            Tick = currentTick
        };

        if (EntityManager.HasComponent<BehaviorLastResult>(runtimeEntity))
        {
            EntityManager.SetComponentData(runtimeEntity, lastResult);
            return;
        }

        EntityManager.AddComponentData(runtimeEntity, lastResult);
    }

    private bool IsResultAvailable(Entity resultEntity, BehaviorResult result, uint currentTick)
    {
        return !EntityManager.HasComponent<BehaviorResultConsumed>(resultEntity)
            && !EntityManager.HasComponent<BehaviorResultClosed>(resultEntity);
    }

    private void MarkResultConsumed(Entity resultEntity, uint currentTick)
    {
        if (EntityManager.HasComponent<BehaviorResultConsumed>(resultEntity))
        {
            return;
        }

        EntityManager.AddComponentData(resultEntity, new BehaviorResultConsumed
        {
            Tick = currentTick
        });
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

    private void SetWaitTick(Entity runtimeEntity, uint resumeTick)
    {
        var wait = new BehaviorWaitTick { ResumeTick = resumeTick };

        if (EntityManager.HasComponent<BehaviorWaitTick>(runtimeEntity))
        {
            EntityManager.SetComponentData(runtimeEntity, wait);
            return;
        }

        EntityManager.AddComponentData(runtimeEntity, wait);
    }

    private uint ReadSimulationTick()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        var entity = query.GetSingletonEntity();
        return EntityManager.GetComponentData<SimulationTick>(entity).Value;
    }
}

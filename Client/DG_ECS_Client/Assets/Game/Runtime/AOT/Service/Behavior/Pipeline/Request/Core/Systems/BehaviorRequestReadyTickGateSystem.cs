using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(BehaviorRequestGateSystemGroup))]
[UpdateBefore(typeof(BehaviorRequestTagGateSystem))]
public partial class BehaviorRequestReadyTickGateSystem : SystemBase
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
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorRequestReadyTick));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
            {
                continue;
            }

            var readyTick = EntityManager.GetComponentData<BehaviorRequestReadyTick>(requestEntity).ReadyTick;

            if (tick < readyTick)
            {
                SetWaiting(requestEntity, tick);
                continue;
            }

            if (EntityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(requestEntity))
            {
                EntityManager.RemoveComponent<BehaviorRequestWaitingForReadyTick>(requestEntity);
            }
        }
    }

    private void SetWaiting(Entity requestEntity, uint tick)
    {
        var waiting = new BehaviorRequestWaitingForReadyTick
        {
            LastCheckedTick = tick
        };
        BehaviorTraceWriter.Append(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.RequestGate,
            BehaviorTraceKind.WaitingForReadyTick,
            detail: new FixedString64Bytes("ReadyTick"));

        if (EntityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(requestEntity))
        {
            EntityManager.SetComponentData(requestEntity, waiting);
            return;
        }

        EntityManager.AddComponentData(requestEntity, waiting);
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

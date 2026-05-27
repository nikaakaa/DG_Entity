using Unity.Entities;

[UpdateInGroup(typeof(BehaviorConsequenceInputSystemGroup), OrderFirst = true)]
public partial class BehaviorConsequenceRequestReadySystem : SystemBase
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
        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorResolveResult));
        using var requests = query.ToEntityArray(Unity.Collections.Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];

            if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
                || !BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
            {
                RemoveReady(requestEntity);
                continue;
            }

            var resolveResult = EntityManager.GetComponentData<BehaviorResolveResult>(requestEntity);

            if (resolveResult.Status != BehaviorResolveStatus.Succeeded)
            {
                RemoveReady(requestEntity);
                continue;
            }

            if (EntityManager.HasComponent<BehaviorConsequenceReady>(requestEntity))
            {
                EntityManager.SetComponentData(requestEntity, new BehaviorConsequenceReady { Tick = tick });
            }
            else
            {
                EntityManager.AddComponentData(requestEntity, new BehaviorConsequenceReady { Tick = tick });
            }
        }
    }

    private void RemoveReady(Entity requestEntity)
    {
        if (EntityManager.HasComponent<BehaviorConsequenceReady>(requestEntity))
        {
            EntityManager.RemoveComponent<BehaviorConsequenceReady>(requestEntity);
        }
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

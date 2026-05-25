using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(GridSpatialIndexBuildSystem))]
[UpdateBefore(typeof(PresentationMaterializationSystem))]
public partial class BehaviorPresentationNodeEmissionSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & (TickPipelineFlags.ActiveGameplay | TickPipelineFlags.Commit | TickPipelineFlags.Cleanup)) == 0)
        {
            return;
        }

        var tick = ReadSimulationTick();
        EmitEligibleNodeViews(tick);
        RemoveIneligibleNodeViews();
    }

    private void EmitEligibleNodeViews(uint tick)
    {
        using var query = EntityManager.CreateEntityQuery(
            typeof(GridPosition),
            typeof(GridPresenceTag),
            typeof(StableEntityId));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            var source = entities[i];

            if (!EntityLifecycle.CanUse(EntityManager, source))
            {
                continue;
            }

            SetNodeView(source, tick);
        }
    }

    private void RemoveIneligibleNodeViews()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorPresentationNodeView));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            var source = entities[i];
            var view = EntityManager.GetComponentData<BehaviorPresentationNodeView>(source);

            if (view.Source != source)
            {
                continue;
            }

            if (IsEligible(source))
            {
                continue;
            }

            EntityManager.RemoveComponent<BehaviorPresentationNodeView>(source);
        }
    }

    private bool IsEligible(Entity source)
    {
        return EntityLifecycle.CanUse(EntityManager, source)
            && EntityManager.HasComponent<GridPosition>(source)
            && EntityManager.HasComponent<GridPresenceTag>(source)
            && EntityManager.HasComponent<StableEntityId>(source);
    }

    private void SetNodeView(Entity source, uint tick)
    {
        var view = new BehaviorPresentationNodeView
        {
            Source = source,
            Body = Entity.Null,
            TreeRoot = Entity.Null,
            GridPosition = EntityManager.GetComponentData<GridPosition>(source).Value,
            StableId = EntityManager.GetComponentData<StableEntityId>(source).Value,
            Tick = tick
        };

        if (EntityManager.HasComponent<BehaviorPresentationNodeView>(source))
        {
            EntityManager.SetComponentData(source, view);
            return;
        }

        EntityManager.AddComponentData(source, view);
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

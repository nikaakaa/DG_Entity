using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickCommitSystemGroup))]
[UpdateAfter(typeof(DeferredDestroySystem))]
public partial class GraphIncidentIndexDirtyFromDestroySystem : SystemBase
{
    private EntityQuery tickQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        RequireForUpdate(tickQuery);
        RequireForUpdate<EntityDestroyingEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.Cleanup) == 0)
        {
            return;
        }

        using var query = EntityManager.CreateEntityQuery(typeof(EntityDestroyingEvent));
        using var events = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < events.Length; i++)
        {
            var destroyingEvent = EntityManager.GetComponentData<EntityDestroyingEvent>(events[i]);

            if (AffectsIncidentIndex(destroyingEvent.Target))
            {
                GraphIncidentIndexDirty.Mark(EntityManager);
                return;
            }
        }
    }

    private bool AffectsIncidentIndex(Entity target)
    {
        if (target == Entity.Null || !EntityManager.Exists(target))
        {
            return false;
        }

        return EntityManager.HasComponent<GraphEdge>(target)
            || HasIncidentBuffer(target)
            || IsGraphEdgeEndpoint(target);
    }

    private bool HasIncidentBuffer(Entity target)
    {
        return EntityManager.HasBuffer<GraphIncidentEdge>(target)
            && EntityManager.GetBuffer<GraphIncidentEdge>(target).Length > 0;
    }

    private bool IsGraphEdgeEndpoint(Entity target)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(GraphEdge));
        using var edges = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!EntityLifecycle.CanUse(EntityManager, edge))
            {
                continue;
            }

            var graphEdge = EntityManager.GetComponentData<GraphEdge>(edge);

            if (graphEdge.A == target || graphEdge.B == target)
            {
                return true;
            }
        }

        return false;
    }
}

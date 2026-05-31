using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickCommitSystemGroup))]
[UpdateAfter(typeof(DeferredDestroySystem))]
public partial class GraphIncidentIndexDirtyFromDestroySystem : SystemBase
{
    private EntityQuery tickQuery;
    private EntityQuery destroyEventQuery;
    private EntityQuery graphEdgeQuery;
    private EntityQuery dirtyQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        destroyEventQuery = GetEntityQuery(typeof(EntityDestroyingEvent));
        graphEdgeQuery = GetEntityQuery(typeof(GraphEdge));
        dirtyQuery = GetEntityQuery(typeof(GraphIncidentIndexDirtyTag));
        RequireForUpdate(tickQuery);
        RequireForUpdate(destroyEventQuery);
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.Cleanup) == 0)
        {
            return;
        }

        using var events = destroyEventQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < events.Length; i++)
        {
            var destroyingEvent = EntityManager.GetComponentData<EntityDestroyingEvent>(events[i]);

            if (AffectsIncidentIndex(destroyingEvent.Target))
            {
                MarkIncidentIndexDirty();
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
        using var edges = graphEdgeQuery.ToEntityArray(Allocator.Temp);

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

    private void MarkIncidentIndexDirty()
    {
        if (!dirtyQuery.IsEmptyIgnoreFilter)
        {
            return;
        }

        var entity = EntityManager.CreateEntity();
        EntityManager.AddComponentData(entity, new GraphIncidentIndexDirtyTag());
    }
}

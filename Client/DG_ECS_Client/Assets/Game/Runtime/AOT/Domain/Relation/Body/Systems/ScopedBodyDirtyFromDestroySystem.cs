using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodyDirtyFromDestroySystem<TScope, TEdgeTag> : SystemBase
    where TScope : unmanaged, IComponentData
    where TEdgeTag : unmanaged, IComponentData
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

        var query = EntityManager.CreateEntityQuery(typeof(EntityDestroyingEvent));
        var events = query.ToEntityArray(Allocator.Temp);
        var shouldMarkDirty = false;

        for (int i = 0; i < events.Length; i++)
        {
            var destroyingEvent = EntityManager.GetComponentData<EntityDestroyingEvent>(events[i]);

            if (AffectsBodyLifecycle(destroyingEvent.Target))
            {
                shouldMarkDirty = true;
                break;
            }
        }

        if (shouldMarkDirty)
        {
            MarkBodyDirty();
        }

        events.Dispose();
        query.Dispose();
    }

    private bool AffectsBodyLifecycle(Entity target)
    {
        if (target == Entity.Null || !EntityManager.Exists(target))
        {
            return false;
        }

        if (EntityManager.HasComponent<BodySourceTag<TScope>>(target))
        {
            return true;
        }

        if (EntityManager.HasComponent<GraphEdge>(target)
            && EntityManager.HasComponent<TEdgeTag>(target))
        {
            return true;
        }

        return IsScopeEdgeEndpoint(target);
    }

    private bool IsScopeEdgeEndpoint(Entity target)
    {
        var query = EntityManager.CreateEntityQuery(typeof(GraphEdge), typeof(TEdgeTag));
        var edges = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!EntityManager.Exists(edge) || EntityManager.HasComponent<PendingDestroy>(edge))
            {
                continue;
            }

            var graphEdge = EntityManager.GetComponentData<GraphEdge>(edge);

            if (graphEdge.A == target || graphEdge.B == target)
            {
                edges.Dispose();
                query.Dispose();
                return true;
            }
        }

        edges.Dispose();
        query.Dispose();
        return false;
    }

    private void MarkBodyDirty()
    {
        var query = EntityManager.CreateEntityQuery(typeof(BodyDirtyTag<TScope>));

        if (query.IsEmptyIgnoreFilter)
        {
            var dirty = EntityManager.CreateEntity();
            EntityManager.AddComponentData(dirty, new BodyDirtyTag<TScope>());
        }

        query.Dispose();
    }
}

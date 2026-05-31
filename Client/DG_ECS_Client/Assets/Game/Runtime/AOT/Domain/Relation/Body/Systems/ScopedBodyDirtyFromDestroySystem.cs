using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodyDirtyFromDestroySystem<TScope, TEdgeTag> : SystemBase
    where TScope : unmanaged, IComponentData
    where TEdgeTag : unmanaged, IComponentData
{
    private EntityQuery tickQuery;
    private EntityQuery destroyEventQuery;
    private EntityQuery scopeEdgeQuery;
    private EntityQuery dirtyQuery;
    private EntityQuery affectedSetQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        destroyEventQuery = GetEntityQuery(typeof(EntityDestroyingEvent));
        scopeEdgeQuery = GetEntityQuery(typeof(GraphEdge), typeof(TEdgeTag));
        dirtyQuery = GetEntityQuery(typeof(BodyDirtyTag<TScope>));
        affectedSetQuery = GetEntityQuery(
            typeof(BodyAffectedSource<TScope>),
            typeof(BodyAffectedEndpoint<TScope>),
            typeof(BodyAffectedEdge<TScope>),
            typeof(BodyAffectedBody<TScope>));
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

        var events = destroyEventQuery.ToEntityArray(Allocator.Temp);
        var shouldMarkDirty = false;

        for (int i = 0; i < events.Length; i++)
        {
            var destroyingEvent = EntityManager.GetComponentData<EntityDestroyingEvent>(events[i]);

            if (RecordAffectedDestroyTarget(destroyingEvent.Target))
            {
                shouldMarkDirty = true;
            }
        }

        if (shouldMarkDirty)
        {
            MarkBodyDirty();
        }

        events.Dispose();
    }

    private bool RecordAffectedDestroyTarget(Entity target)
    {
        if (target == Entity.Null || !EntityManager.Exists(target))
        {
            return false;
        }

        var affectedSet = Entity.Null;
        var changed = false;

        if (EntityManager.HasComponent<BodySourceTag<TScope>>(target))
        {
            affectedSet = GetOrCreateAffectedSet(affectedSet);
            BodyAffectedSet.AddSource<TScope>(EntityManager, affectedSet, target);
            MarkAffectedOwnerBody(affectedSet, target);
            changed = true;
        }

        if (EntityManager.HasComponent<GraphEdge>(target)
            && EntityManager.HasComponent<TEdgeTag>(target))
        {
            affectedSet = GetOrCreateAffectedSet(affectedSet);
            MarkAffectedEdge(affectedSet, target);
            changed = true;
        }

        if (IsScopeEdgeEndpoint(target, ref affectedSet))
        {
            BodyAffectedSet.AddEndpoint<TScope>(EntityManager, affectedSet, target);
            MarkAffectedOwnerBody(affectedSet, target);
            changed = true;
        }

        if (EntityManager.HasComponent<BodyTag<TScope>>(target))
        {
            affectedSet = GetOrCreateAffectedSet(affectedSet);
            BodyAffectedSet.AddBody<TScope>(EntityManager, affectedSet, target);
            changed = true;
        }

        return changed;
    }

    private Entity GetOrCreateAffectedSet(Entity affectedSet)
    {
        return affectedSet == Entity.Null
            ? BodyAffectedSet.GetOrCreate<TScope>(EntityManager, affectedSetQuery)
            : affectedSet;
    }

    private bool IsScopeEdgeEndpoint(Entity target, ref Entity affectedSet)
    {
        var edges = scopeEdgeQuery.ToEntityArray(Allocator.Temp);
        var isEndpoint = false;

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
                affectedSet = GetOrCreateAffectedSet(affectedSet);
                MarkAffectedEdge(affectedSet, edge);
                isEndpoint = true;
            }
        }

        edges.Dispose();
        return isEndpoint;
    }

    private void MarkBodyDirty()
    {
        if (dirtyQuery.IsEmptyIgnoreFilter)
        {
            var dirty = EntityManager.CreateEntity();
            EntityManager.AddComponentData(dirty, new BodyDirtyTag<TScope>());
        }
    }

    private void MarkAffectedEdge(Entity affectedSet, Entity edge)
    {
        BodyAffectedSet.AddEdge<TScope>(EntityManager, affectedSet, edge);

        if (!EntityManager.HasComponent<GraphEdge>(edge))
        {
            return;
        }

        var graphEdge = EntityManager.GetComponentData<GraphEdge>(edge);
        BodyAffectedSet.AddEndpoint<TScope>(EntityManager, affectedSet, graphEdge.A);
        BodyAffectedSet.AddEndpoint<TScope>(EntityManager, affectedSet, graphEdge.B);
        MarkAffectedOwnerBody(affectedSet, graphEdge.A);
        MarkAffectedOwnerBody(affectedSet, graphEdge.B);
    }

    private void MarkAffectedOwnerBody(Entity affectedSet, Entity member)
    {
        if (!EntityManager.Exists(member)
            || !EntityManager.HasComponent<BodyMemberOwner<TScope>>(member))
        {
            return;
        }

        var owner = EntityManager.GetComponentData<BodyMemberOwner<TScope>>(member);

        if (owner.Body != Entity.Null)
        {
            BodyAffectedSet.AddBody<TScope>(EntityManager, affectedSet, owner.Body);
        }
    }
}

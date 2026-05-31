using Unity.Entities;

public abstract partial class ScopedBodyGraphDirtySystem<TScope, TEdgeTag> : SystemBase
    where TScope : unmanaged, IComponentData
    where TEdgeTag : unmanaged, IComponentData
{
    private EntityQuery tickQuery;
    private EntityQuery createRequestQuery;
    private EntityQuery retagRequestQuery;
    private EntityQuery destroyRequestQuery;
    private EntityQuery dirtyQuery;
    private EntityQuery affectedSetQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        createRequestQuery = GetEntityQuery(
            ComponentType.ReadOnly<GraphCreateRequest>(),
            ComponentType.ReadOnly<TEdgeTag>());
        retagRequestQuery = GetEntityQuery(ComponentType.ReadOnly<GraphRetagRequest>());
        destroyRequestQuery = GetEntityQuery(ComponentType.ReadOnly<GraphDestroyRequest>());
        dirtyQuery = GetEntityQuery(typeof(BodyDirtyTag<TScope>));
        affectedSetQuery = GetEntityQuery(
            typeof(BodyAffectedSource<TScope>),
            typeof(BodyAffectedEndpoint<TScope>),
            typeof(BodyAffectedEdge<TScope>),
            typeof(BodyAffectedBody<TScope>));
        RequireForUpdate(tickQuery);
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.ActiveGameplay) == 0)
        {
            return;
        }

        if (RecordGraphRequestChanges())
        {
            MarkBodyDirty();
        }
    }

    private bool RecordGraphRequestChanges()
    {
        var changed = false;
        changed |= RecordCreateRequestChanges();
        changed |= RecordRetagRequestChanges();
        changed |= RecordDestroyRequestChanges();
        return changed;
    }

    private bool RecordCreateRequestChanges()
    {
        using var requests = createRequestQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
        var changed = false;

        for (int i = 0; i < requests.Length; i++)
        {
            var request = EntityManager.GetComponentData<GraphCreateRequest>(requests[i]);

            if (request.A != request.B
                && EntityLifecycle.CanUse(EntityManager, request.A)
                && EntityLifecycle.CanUse(EntityManager, request.B))
            {
                var affectedSet = BodyAffectedSet.GetOrCreate<TScope>(EntityManager, affectedSetQuery);
                MarkAffectedEndpoint(affectedSet, request.A);
                MarkAffectedEndpoint(affectedSet, request.B);
                changed = true;
            }
        }

        return changed;
    }

    private bool RecordRetagRequestChanges()
    {
        using var requests = retagRequestQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
        var changed = false;

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var request = EntityManager.GetComponentData<GraphRetagRequest>(requestEntity);
            var hadScopeTag = EntityLifecycle.CanUse(EntityManager, request.Edge)
                && EntityManager.HasComponent<GraphEdge>(request.Edge)
                && EntityManager.HasComponent<TEdgeTag>(request.Edge);
            var willHaveScopeTag = EntityManager.HasComponent<TEdgeTag>(requestEntity);

            if (hadScopeTag != willHaveScopeTag)
            {
                var affectedSet = BodyAffectedSet.GetOrCreate<TScope>(EntityManager, affectedSetQuery);
                MarkAffectedEdge(affectedSet, request.Edge);
                changed = true;
            }
        }

        return changed;
    }

    private bool RecordDestroyRequestChanges()
    {
        using var requests = destroyRequestQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
        var changed = false;

        for (int i = 0; i < requests.Length; i++)
        {
            var request = EntityManager.GetComponentData<GraphDestroyRequest>(requests[i]);

            if (EntityManager.Exists(request.Edge)
                && EntityManager.HasComponent<GraphEdge>(request.Edge)
                && EntityManager.HasComponent<TEdgeTag>(request.Edge))
            {
                var affectedSet = BodyAffectedSet.GetOrCreate<TScope>(EntityManager, affectedSetQuery);
                MarkAffectedEdge(affectedSet, request.Edge);
                changed = true;
            }
        }

        return changed;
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
        if (edge == Entity.Null || !EntityManager.Exists(edge))
        {
            return;
        }

        BodyAffectedSet.AddEdge<TScope>(EntityManager, affectedSet, edge);

        if (!EntityManager.HasComponent<GraphEdge>(edge))
        {
            return;
        }

        var graphEdge = EntityManager.GetComponentData<GraphEdge>(edge);
        MarkAffectedEndpoint(affectedSet, graphEdge.A);
        MarkAffectedEndpoint(affectedSet, graphEdge.B);
    }

    private void MarkAffectedEndpoint(Entity affectedSet, Entity endpoint)
    {
        if (endpoint == Entity.Null)
        {
            return;
        }

        BodyAffectedSet.AddEndpoint<TScope>(EntityManager, affectedSet, endpoint);

        if (!EntityManager.Exists(endpoint)
            || !EntityManager.HasComponent<BodyMemberOwner<TScope>>(endpoint))
        {
            return;
        }

        var owner = EntityManager.GetComponentData<BodyMemberOwner<TScope>>(endpoint);

        if (owner.Body != Entity.Null)
        {
            BodyAffectedSet.AddBody<TScope>(EntityManager, affectedSet, owner.Body);
        }
    }
}

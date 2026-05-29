using Unity.Entities;

public abstract partial class ScopedBodyGraphDirtySystem<TScope, TEdgeTag> : SystemBase
    where TScope : unmanaged, IComponentData
    where TEdgeTag : unmanaged, IComponentData
{
    private EntityQuery tickQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        RequireForUpdate(tickQuery);
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.ActiveGameplay) == 0)
        {
            return;
        }

        if (HasGraphRequestChange())
        {
            MarkBodyDirty();
        }
    }

    private bool HasGraphRequestChange()
    {
        return HasCreateRequestChange()
            || HasRetagRequestChange()
            || HasDestroyRequestChange();
    }

    private bool HasCreateRequestChange()
    {
        using var query = EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<GraphCreateRequest>(),
            ComponentType.ReadOnly<TEdgeTag>());
        using var requests = query.ToEntityArray(Unity.Collections.Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var request = EntityManager.GetComponentData<GraphCreateRequest>(requests[i]);

            if (request.A != request.B
                && EntityLifecycle.CanUse(EntityManager, request.A)
                && EntityLifecycle.CanUse(EntityManager, request.B))
            {
                return true;
            }
        }

        return false;
    }

    private bool HasRetagRequestChange()
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<GraphRetagRequest>());
        using var requests = query.ToEntityArray(Unity.Collections.Allocator.Temp);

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
                return true;
            }
        }

        return false;
    }

    private bool HasDestroyRequestChange()
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<GraphDestroyRequest>());
        using var requests = query.ToEntityArray(Unity.Collections.Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var request = EntityManager.GetComponentData<GraphDestroyRequest>(requests[i]);

            if (EntityManager.Exists(request.Edge)
                && EntityManager.HasComponent<GraphEdge>(request.Edge)
                && EntityManager.HasComponent<TEdgeTag>(request.Edge))
            {
                return true;
            }
        }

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

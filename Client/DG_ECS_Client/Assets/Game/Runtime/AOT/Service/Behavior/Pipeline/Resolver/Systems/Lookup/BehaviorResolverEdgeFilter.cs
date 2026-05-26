using Unity.Entities;

public static class BehaviorResolverEdgeFilter
{
    public static bool IsSelectedGraphEdge<TEdgeTag>(
        EntityManager entityManager,
        Entity edge,
        out GraphEdge graphEdge)
        where TEdgeTag : unmanaged, IComponentData
    {
        graphEdge = default;

        if (!EntityLifecycle.CanUse(entityManager, edge)
            || !entityManager.HasComponent<GraphEdge>(edge)
            || !entityManager.HasComponent<TEdgeTag>(edge))
        {
            return false;
        }

        graphEdge = entityManager.GetComponentData<GraphEdge>(edge);
        return EntityLifecycle.CanUse(entityManager, graphEdge.A)
            && EntityLifecycle.CanUse(entityManager, graphEdge.B);
    }
}

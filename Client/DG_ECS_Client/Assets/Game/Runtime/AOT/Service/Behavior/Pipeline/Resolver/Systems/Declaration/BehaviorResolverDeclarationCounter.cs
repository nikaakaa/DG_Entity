using Unity.Entities;

public static class BehaviorResolverDeclarationCounter
{
    public static void IncrementStrategy(EntityManager entityManager, Entity requestEntity)
    {
        Increment<BehaviorResolveStrategyDeclarationCount>(entityManager, requestEntity);
    }

    public static void IncrementScope(EntityManager entityManager, Entity requestEntity)
    {
        Increment<BehaviorResolveScopeDeclarationCount>(entityManager, requestEntity);
    }

    public static void IncrementEdgeFilter(EntityManager entityManager, Entity requestEntity)
    {
        Increment<BehaviorResolveEdgeFilterDeclarationCount>(entityManager, requestEntity);
    }

    private static void Increment<TCount>(EntityManager entityManager, Entity requestEntity)
        where TCount : unmanaged, IComponentData
    {
        if (typeof(TCount) == typeof(BehaviorResolveStrategyDeclarationCount))
        {
            var count = entityManager.HasComponent<BehaviorResolveStrategyDeclarationCount>(requestEntity)
                ? entityManager.GetComponentData<BehaviorResolveStrategyDeclarationCount>(requestEntity)
                : default;
            count.Value++;
            Set(entityManager, requestEntity, count);
            return;
        }

        if (typeof(TCount) == typeof(BehaviorResolveScopeDeclarationCount))
        {
            var count = entityManager.HasComponent<BehaviorResolveScopeDeclarationCount>(requestEntity)
                ? entityManager.GetComponentData<BehaviorResolveScopeDeclarationCount>(requestEntity)
                : default;
            count.Value++;
            Set(entityManager, requestEntity, count);
            return;
        }

        if (typeof(TCount) == typeof(BehaviorResolveEdgeFilterDeclarationCount))
        {
            var count = entityManager.HasComponent<BehaviorResolveEdgeFilterDeclarationCount>(requestEntity)
                ? entityManager.GetComponentData<BehaviorResolveEdgeFilterDeclarationCount>(requestEntity)
                : default;
            count.Value++;
            Set(entityManager, requestEntity, count);
        }
    }

    private static void Set<TCount>(EntityManager entityManager, Entity requestEntity, TCount count)
        where TCount : unmanaged, IComponentData
    {
        if (entityManager.HasComponent<TCount>(requestEntity))
        {
            entityManager.SetComponentData(requestEntity, count);
            return;
        }

        entityManager.AddComponentData(requestEntity, count);
    }
}

using Unity.Entities;

public static class BehaviorResolverContractWriter
{
    public static void RequireTargetScopedBody<TScope>(EntityManager entityManager, Entity requestEntity)
        where TScope : unmanaged, IComponentData
    {
        if (!entityManager.HasComponent<BehaviorResolveWithTargetScopedBody>(requestEntity))
        {
            entityManager.AddComponentData(requestEntity, new BehaviorResolveWithTargetScopedBody());
        }

        if (!entityManager.HasComponent<BehaviorResolveScope<TScope>>(requestEntity))
        {
            entityManager.AddComponentData(requestEntity, new BehaviorResolveScope<TScope>());
        }
    }
}

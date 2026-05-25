using Unity.Entities;

public static class BehaviorResolverBodyLookup
{
    public static BehaviorScopedBodyLookupResult FindScopedBody<TScope>(EntityManager entityManager, Entity member)
        where TScope : unmanaged, IComponentData
    {
        if (!EntityLifecycle.CanUse(entityManager, member)
            || !entityManager.HasComponent<BodyMemberOwner<TScope>>(member))
        {
            return default;
        }

        var owner = entityManager.GetComponentData<BodyMemberOwner<TScope>>(member);

        return new BehaviorScopedBodyLookupResult
        {
            Body = owner.Body,
            IsAmbiguous = owner.IsAmbiguous
        };
    }
}

public static class HealthBodyRelationTagIds
{
    public static readonly GameplayTagId BodySourceHealth = new GameplayTagId { Value = 412001 };
}

public static class HealthBodyRelationEffectSpecIds
{
    public static readonly GameplayEffectSpecId BodySourceHealth = new GameplayEffectSpecId { Value = 422001 };
}

public static class HealthBodyRelationEffectSpecRegistration
{
    public static void Register()
    {
        GameplayEffectStaticSpecRegistry.Register(new GameplayEffectSpec
        {
            Id = HealthBodyRelationEffectSpecIds.BodySourceHealth,
            DurationTicks = 0,
            Priority = 0,
            GrantedTags = new[] { HealthBodyRelationTagIds.BodySourceHealth },
            Modifiers = null
        });
    }
}

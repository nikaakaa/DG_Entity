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

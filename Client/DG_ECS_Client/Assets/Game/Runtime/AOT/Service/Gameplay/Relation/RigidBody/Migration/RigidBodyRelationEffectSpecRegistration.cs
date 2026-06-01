public static class RigidBodyRelationEffectSpecRegistration
{
    public static void Register()
    {
        Register(RigidBodyRelationEffectSpecIds.BodySourceRigid, RigidBodyRelationTagIds.BodySourceRigid);
        Register(RigidBodyRelationEffectSpecIds.PortRight, RigidBodyRelationTagIds.PortRight);
        Register(RigidBodyRelationEffectSpecIds.PortDown, RigidBodyRelationTagIds.PortDown);
        Register(RigidBodyRelationEffectSpecIds.PortLeft, RigidBodyRelationTagIds.PortLeft);
        Register(RigidBodyRelationEffectSpecIds.PortUp, RigidBodyRelationTagIds.PortUp);
    }

    private static void Register(GameplayEffectSpecId specId, GameplayTagId tag)
    {
        GameplayEffectStaticSpecRegistry.Register(new GameplayEffectSpec
        {
            Id = specId,
            DurationTicks = 0,
            Priority = 0,
            GrantedTags = new[] { tag },
            Modifiers = null
        });
    }
}

public static class PortEffectSpecRegistration
{
    public static void Register()
    {
        RigidBodyRelationEffectSpecRegistration.Register();
    }
}

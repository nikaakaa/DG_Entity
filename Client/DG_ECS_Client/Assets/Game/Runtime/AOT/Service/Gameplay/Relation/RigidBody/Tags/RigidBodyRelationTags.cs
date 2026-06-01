public static class RigidBodyRelationTagIds
{
    public static readonly GameplayTagId BodySourceRigid = new GameplayTagId { Value = 411001 };
    public static readonly GameplayTagId PortRight = new GameplayTagId { Value = 410001 };
    public static readonly GameplayTagId PortDown = new GameplayTagId { Value = 410002 };
    public static readonly GameplayTagId PortLeft = new GameplayTagId { Value = 410003 };
    public static readonly GameplayTagId PortUp = new GameplayTagId { Value = 410004 };
}

public static class RigidBodyRelationEffectSpecIds
{
    public static readonly GameplayEffectSpecId BodySourceRigid = new GameplayEffectSpecId { Value = 421001 };
    public static readonly GameplayEffectSpecId PortRight = new GameplayEffectSpecId { Value = 420001 };
    public static readonly GameplayEffectSpecId PortDown = new GameplayEffectSpecId { Value = 420002 };
    public static readonly GameplayEffectSpecId PortLeft = new GameplayEffectSpecId { Value = 420003 };
    public static readonly GameplayEffectSpecId PortUp = new GameplayEffectSpecId { Value = 420004 };
}

public static class GameplayPortTagIds
{
    public static readonly GameplayTagId Right = RigidBodyRelationTagIds.PortRight;
    public static readonly GameplayTagId Down = RigidBodyRelationTagIds.PortDown;
    public static readonly GameplayTagId Left = RigidBodyRelationTagIds.PortLeft;
    public static readonly GameplayTagId Up = RigidBodyRelationTagIds.PortUp;
}

public static class GameplayPortEffectSpecIds
{
    public static readonly GameplayEffectSpecId Right = RigidBodyRelationEffectSpecIds.PortRight;
    public static readonly GameplayEffectSpecId Down = RigidBodyRelationEffectSpecIds.PortDown;
    public static readonly GameplayEffectSpecId Left = RigidBodyRelationEffectSpecIds.PortLeft;
    public static readonly GameplayEffectSpecId Up = RigidBodyRelationEffectSpecIds.PortUp;
}

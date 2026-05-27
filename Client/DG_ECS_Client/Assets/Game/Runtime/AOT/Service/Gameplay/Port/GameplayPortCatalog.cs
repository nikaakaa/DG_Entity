public static class GameplayPortTagIds
{
    public static readonly GameplayTagId Right = new GameplayTagId { Value = 410001 };
    public static readonly GameplayTagId Down = new GameplayTagId { Value = 410002 };
    public static readonly GameplayTagId Left = new GameplayTagId { Value = 410003 };
    public static readonly GameplayTagId Up = new GameplayTagId { Value = 410004 };
}

public static class GameplayPortEffectSpecIds
{
    public static readonly GameplayEffectSpecId Right = new GameplayEffectSpecId { Value = 420001 };
    public static readonly GameplayEffectSpecId Down = new GameplayEffectSpecId { Value = 420002 };
    public static readonly GameplayEffectSpecId Left = new GameplayEffectSpecId { Value = 420003 };
    public static readonly GameplayEffectSpecId Up = new GameplayEffectSpecId { Value = 420004 };
}

public static class PortEffectSpecRegistration
{
    public static void Register()
    {
        Register(GameplayPortEffectSpecIds.Right, GameplayPortTagIds.Right);
        Register(GameplayPortEffectSpecIds.Down, GameplayPortTagIds.Down);
        Register(GameplayPortEffectSpecIds.Left, GameplayPortTagIds.Left);
        Register(GameplayPortEffectSpecIds.Up, GameplayPortTagIds.Up);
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

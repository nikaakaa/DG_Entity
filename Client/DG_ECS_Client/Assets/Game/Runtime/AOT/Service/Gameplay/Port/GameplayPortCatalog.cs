using System;
using Unity.Entities;
using Unity.Mathematics;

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

public readonly struct GameplayEffectMenuEntry
{
    public readonly string Category;
    public readonly string Label;
    public readonly GameplayEffectSpecId SpecId;
    public readonly Action EnsureRegistered;

    public GameplayEffectMenuEntry(string category, string label, GameplayEffectSpecId specId, Action ensureRegistered)
    {
        Category = category ?? "";
        Label = label ?? "";
        SpecId = specId;
        EnsureRegistered = ensureRegistered;
    }
}

public static class GameplayEffectMenuCatalog
{
    private static readonly GameplayEffectMenuEntry[] entries =
    {
        new GameplayEffectMenuEntry("Port", "Right", GameplayPortEffectSpecIds.Right, PortEffectSpecRegistration.Register),
        new GameplayEffectMenuEntry("Port", "Down", GameplayPortEffectSpecIds.Down, PortEffectSpecRegistration.Register),
        new GameplayEffectMenuEntry("Port", "Left", GameplayPortEffectSpecIds.Left, PortEffectSpecRegistration.Register),
        new GameplayEffectMenuEntry("Port", "Up", GameplayPortEffectSpecIds.Up, PortEffectSpecRegistration.Register)
    };

    public static int Count => entries.Length;

    public static GameplayEffectMenuEntry Get(int index)
    {
        return entries[index];
    }
}

public static class GameplayPortDiagnostics
{
    public const string Prefix = "[DEBUG-GEPORT-7B2F]";

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
    public static void Log(string message)
    {
        UnityEngine.Debug.Log(Prefix + " " + message);
    }

    public static string Format(Entity entity)
    {
        return entity == Entity.Null ? "null" : entity.Index + ":" + entity.Version;
    }

    public static string Format(int2 cell)
    {
        return "(" + cell.x + "," + cell.y + ")";
    }

    public static string Format(GameplayEffectSpecId specId)
    {
        return specId.Value.ToString();
    }

    public static string Format(GameplayTagId tagId)
    {
        return tagId.Value.ToString();
    }
}

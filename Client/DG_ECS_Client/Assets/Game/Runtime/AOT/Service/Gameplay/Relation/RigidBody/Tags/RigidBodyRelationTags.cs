using System;
using Unity.Entities;
using Unity.Mathematics;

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

public static class PortEffectSpecRegistration
{
    public static void Register()
    {
        RigidBodyRelationEffectSpecRegistration.Register();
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
        new GameplayEffectMenuEntry("BodySource", "Rigid", RigidBodyRelationEffectSpecIds.BodySourceRigid, RigidBodyRelationEffectSpecRegistration.Register),
        new GameplayEffectMenuEntry("Capability", "Ropeable", RopeConstraintGameplayEffectSpecIds.Ropeable, null),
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
    public const string Prefix = "GameplayPort";
    public static bool Enabled;

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
    public static void Log(string message)
    {
        if (!Enabled)
        {
            return;
        }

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

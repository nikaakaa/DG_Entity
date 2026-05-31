using System.Collections.Generic;

public struct GameplayEffectModifierSpec
{
    public GameplayModifierChannelId Channel;
    public GameplayModifierOp Op;
    public int Value;
    public int Priority;
}

public struct GameplayEffectSpec
{
    public GameplayEffectSpecId Id;
    public uint DurationTicks;
    public int Priority;
    public GameplayTagId[] GrantedTags;
    public GameplayEffectModifierSpec[] Modifiers;
}

public static class GameplayEffectStaticSpecRegistry
{
    private static readonly List<GameplayEffectSpec> Specs = new List<GameplayEffectSpec>();

    public static void Clear()
    {
        Specs.Clear();
    }

    public static void Register(GameplayEffectSpec spec)
    {
        for (int i = 0; i < Specs.Count; i++)
        {
            if (Specs[i].Id.Value == spec.Id.Value)
            {
                Specs[i] = spec;
                return;
            }
        }

        Specs.Add(spec);
    }

    public static bool TryGet(GameplayEffectSpecId id, out GameplayEffectSpec spec)
    {
        for (int i = 0; i < Specs.Count; i++)
        {
            if (Specs[i].Id.Value == id.Value)
            {
                spec = Specs[i];
                return true;
            }
        }

        spec = default;
        return false;
    }
}

public static class GameplayEffectSpecProvider
{
    public static bool TryGet(GameplayEffectSpecId id, out GameplayEffectSpec spec)
    {
        if (GameplayEffectGeneratedSpecProvider.TryGet(id, out spec))
        {
            return true;
        }

        return GameplayEffectStaticSpecRegistry.TryGet(id, out spec);
    }
}

public static class GameplayEffectGeneratedSpecProvider
{
    public static bool TryGet(GameplayEffectSpecId id, out GameplayEffectSpec spec)
    {
        for (int i = 0; i < GameplayEffectGeneratedStaticCatalog.SpecCount; i++)
        {
            var entry = GameplayEffectGeneratedStaticCatalog.GetSpec(i);
            if (entry.SpecId.Value != id.Value)
            {
                continue;
            }

            spec = BuildSpec(entry);
            return true;
        }

        spec = default;
        return false;
    }

    public static bool TryGetSpecEntry(GameplayEffectSpecId id, out GameplayEffectGeneratedSpecEntry entry)
    {
        for (int i = 0; i < GameplayEffectGeneratedStaticCatalog.SpecCount; i++)
        {
            entry = GameplayEffectGeneratedStaticCatalog.GetSpec(i);
            if (entry.SpecId.Value == id.Value)
            {
                return true;
            }
        }

        entry = default;
        return false;
    }

    private static GameplayEffectSpec BuildSpec(GameplayEffectGeneratedSpecEntry entry)
    {
        return new GameplayEffectSpec
        {
            Id = entry.SpecId,
            DurationTicks = entry.DurationTicks,
            Priority = entry.Priority,
            GrantedTags = BuildTags(entry),
            Modifiers = BuildModifiers(entry)
        };
    }

    private static GameplayTagId[] BuildTags(GameplayEffectGeneratedSpecEntry entry)
    {
        if (entry.TagCount <= 0)
        {
            return null;
        }

        var tags = new GameplayTagId[entry.TagCount];

        for (int i = 0; i < entry.TagCount; i++)
        {
            tags[i] = GameplayEffectGeneratedStaticCatalog.GetGrantedTag(entry.TagStart + i);
        }

        return tags;
    }

    private static GameplayEffectModifierSpec[] BuildModifiers(GameplayEffectGeneratedSpecEntry entry)
    {
        if (entry.ModifierCount <= 0)
        {
            return null;
        }

        var modifiers = new GameplayEffectModifierSpec[entry.ModifierCount];

        for (int i = 0; i < entry.ModifierCount; i++)
        {
            var source = GameplayEffectGeneratedStaticCatalog.GetModifier(entry.ModifierStart + i);
            modifiers[i] = new GameplayEffectModifierSpec
            {
                Channel = source.Channel,
                Op = source.Op,
                Value = source.Value,
                Priority = source.Priority
            };
        }

        return modifiers;
    }
}

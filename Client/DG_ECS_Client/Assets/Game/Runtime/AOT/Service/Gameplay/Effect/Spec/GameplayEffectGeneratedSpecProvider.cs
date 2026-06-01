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

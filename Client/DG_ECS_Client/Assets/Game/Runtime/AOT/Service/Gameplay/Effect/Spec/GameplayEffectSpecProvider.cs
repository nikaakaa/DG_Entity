using System.Collections.Generic;

public struct GameplayEffectModifierSpec
{
    public GameplayModifierChannelId Channel;
    public GameplayModifierOp Op;
    public int Value;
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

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

using Unity.Entities;

public struct GameplayEffectSpecId
{
    public ulong Value;
}

public struct GameplayTagId
{
    public ulong Value;
}

public struct GameplayModifierChannelId
{
    public ulong Value;
}

public enum GameplayModifierOp : byte
{
    Add = 1,
    Override = 2
}

public enum ActiveGameplayEffectState : byte
{
    Active = 1,
    Expired = 2,
    Removed = 3
}

public struct GameplayEffectApplyRequest : IComponentData
{
    public GameplayEffectSpecId SpecId;
    public Entity Source;
    public Entity Instigator;
    public Entity Target;
}

public struct ActiveGameplayEffect : IComponentData
{
    public ulong ActiveEffectId;
    public GameplayEffectSpecId SpecId;
    public Entity Source;
    public Entity Instigator;
    public Entity Target;
    public uint StartTick;
    public uint ExpireTick;
    public ActiveGameplayEffectState State;
}

public struct GameplayEffectRemoveRequest : IComponentData
{
    public Entity ActiveEffect;
}

public struct GameplayEffectRuntimeState : IComponentData
{
    public ulong NextActiveEffectId;
}

public struct GameplayEffectViewDirty : IComponentData
{
}

public struct ActiveGameplayEffectGrantedTag : IBufferElementData
{
    public GameplayTagId Tag;
}

public struct ActiveGameplayEffectModifier : IBufferElementData
{
    public GameplayModifierChannelId Channel;
    public GameplayModifierOp Op;
    public int Value;
    public int Priority;
}

public struct OwnedGameplayTag : IBufferElementData
{
    public GameplayTagId Tag;
    public int Count;
}

public struct GameplayModifierAggregate : IBufferElementData
{
    public GameplayModifierChannelId Channel;
    public int AddValue;
    public byte HasOverride;
    public int OverrideValue;
    public int OverridePriority;
    public GameplayEffectSpecId OverrideSpecId;
    public ulong OverrideActiveEffectId;
}

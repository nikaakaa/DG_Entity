using Unity.Entities;

public struct GameplayEffectSpecId
{
    public ulong Value;
}

public struct GameplayModifierChannelId
{
    public ulong Value;
}

public struct GameplayEffectTriggerBindingId
{
    public ulong Value;
}

public struct GameplayEffectTriggerEventId
{
    public ulong Value;
}

public struct GameplayEffectTriggerPolicyId
{
    public ulong Value;
}

public struct GameplayEffectEntityBindingId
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

public struct GameplayEffectTriggerEmission : IComponentData
{
    public Entity Target;
    public GameplayEffectTriggerEventId TriggerEventId;
    public BehaviorDefinitionId DefinitionId;
    public GameplayEffectTriggerBindingId BindingId;
    public uint Tick;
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

public struct GameplayEffectTriggerBinding
{
    public GameplayEffectTriggerBindingId BindingId;
    public GameplayEffectSpecId EffectId;
    public GameplayEffectTriggerEventId TriggerEventId;
    public BehaviorDefinitionId DefinitionId;
    public GameplayEffectEntityBindingId OwnerBindingId;
    public GameplayEffectEntityBindingId AnchorBindingId;
    public GameplayEffectEntityBindingId TargetBindingId;
    public GameplayEffectTriggerPolicyId PolicyId;
    public uint DelayTicks;
    public uint PeriodTicks;
    public int MaxStartsPerTick;
}

public static class GameplayEffectTriggerEvents
{
    public static readonly GameplayEffectTriggerEventId OnApplied = new GameplayEffectTriggerEventId { Value = 1 };
    public static readonly GameplayEffectTriggerEventId OnActiveTick = new GameplayEffectTriggerEventId { Value = 2 };
}

public static class GameplayEffectEntityBindings
{
    public static readonly GameplayEffectEntityBindingId EffectTargetAsOwner = new GameplayEffectEntityBindingId { Value = 1 };
    public static readonly GameplayEffectEntityBindingId EffectInstigatorAsOwner = new GameplayEffectEntityBindingId { Value = 2 };
    public static readonly GameplayEffectEntityBindingId EffectTargetAsAnchor = new GameplayEffectEntityBindingId { Value = 3 };
    public static readonly GameplayEffectEntityBindingId EffectInstigatorAsAnchor = new GameplayEffectEntityBindingId { Value = 4 };
    public static readonly GameplayEffectEntityBindingId EffectTargetAsTarget = new GameplayEffectEntityBindingId { Value = 5 };
}

public static class GameplayEffectTriggerPolicies
{
    public static readonly GameplayEffectTriggerPolicyId DedupeTargetEventDefinitionTick = new GameplayEffectTriggerPolicyId { Value = 1 };
}

using Unity.Entities;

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

public struct GameplayEffectTriggerEmission : IComponentData
{
    public Entity Target;
    public GameplayEffectTriggerEventId TriggerEventId;
    public BehaviorDefinitionId DefinitionId;
    public GameplayEffectTriggerBindingId BindingId;
    public uint Tick;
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

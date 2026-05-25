using Unity.Entities;

public struct BehaviorTagId
{
    public ulong Value;
}

public enum BehaviorTagPolicySourceKind : byte
{
    None = 0,
    DefinitionDefault = 1,
    RequestOverride = 2
}

public struct BehaviorTagPolicy : IComponentData
{
    public BehaviorTagPolicySourceKind Source;
    public Entity SourceEntity;
}

public struct BehaviorGrantedTag : IBufferElementData
{
    public BehaviorTagId Tag;
}

public struct BehaviorBlockedByTag : IBufferElementData
{
    public BehaviorTagId Tag;
}

public struct BehaviorInterruptByTag : IBufferElementData
{
    public BehaviorTagId Tag;
}

public struct BehaviorRemovedTag : IBufferElementData
{
    public BehaviorTagId Tag;
}

public struct BehaviorTagPolicyObservedTag : IBufferElementData
{
    public BehaviorTagId Tag;
}

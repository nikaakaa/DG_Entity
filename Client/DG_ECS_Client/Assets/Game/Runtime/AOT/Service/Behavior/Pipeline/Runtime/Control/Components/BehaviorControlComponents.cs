using Unity.Entities;

public enum BehaviorControlKind : byte
{
    Interrupt = 0
}

public struct BehaviorStartRequest : IComponentData
{
    public Entity Owner;
    public Entity Anchor;
    public BehaviorRuntimeId RuntimeId;
    public Entity Definition;
}

public struct BehaviorControlRequest : IComponentData
{
    public Entity Runtime;
    public BehaviorControlKind Kind;
}

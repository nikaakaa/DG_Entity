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
    public BehaviorDefinitionId DefinitionId;
}

public struct BehaviorControlRequest : IComponentData
{
    public Entity Runtime;
    public BehaviorControlKind Kind;
}

public struct BehaviorRuntimeRequestInputTarget : IComponentData
{
    public BehaviorRequestTypeId RequestTypeId;
    public Entity Target;
}

public struct BehaviorRuntimeInputCarrier : IComponentData
{
    public Entity Runtime;
}

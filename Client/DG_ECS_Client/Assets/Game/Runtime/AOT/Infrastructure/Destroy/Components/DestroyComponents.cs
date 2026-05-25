using Unity.Collections;
using Unity.Entities;

public struct DestroyRequest : IComponentData
{
    public Entity Target;
    public FixedString64Bytes Reason;
}

public struct PendingDestroy : IComponentData
{
    public FixedString64Bytes Reason;
    public uint RequestedTick;
}

public struct DestroyOnTick : IComponentData
{
    public uint Value;
}

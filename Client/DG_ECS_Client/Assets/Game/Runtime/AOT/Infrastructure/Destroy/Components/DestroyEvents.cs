using Unity.Collections;
using Unity.Entities;

public struct EntityDestroyingEvent : IComponentData
{
    public Entity Target;
    public FixedString64Bytes Reason;
    public uint Tick;
}

public struct EntityDestroyedEvent : IComponentData
{
    public Entity Target;
    public FixedString64Bytes Reason;
    public uint Tick;
}

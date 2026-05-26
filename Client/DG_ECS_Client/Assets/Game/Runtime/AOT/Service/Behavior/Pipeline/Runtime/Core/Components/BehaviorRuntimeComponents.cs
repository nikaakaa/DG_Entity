using Unity.Entities;

public enum BehaviorRuntimeState : byte
{
    Running = 0,
    WaitingForRequest = 1,
    Finished = 2,
    Failed = 3,
    Interrupted = 4,
    WaitingForTick = 5
}

public struct BehaviorRuntimeId : IComponentData
{
    public ulong Value;
}

public struct BehaviorRuntime : IComponentData
{
    public Entity Owner;
    public Entity Anchor;
    public BehaviorRuntimeState State;
}

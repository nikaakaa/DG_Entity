using Unity.Collections;
using Unity.Entities;

public enum BehaviorResultKind : byte
{
    Succeeded = 0,
    Failed = 1,
    Rejected = 2,
    Blocked = 3
}

public struct BehaviorResult : IComponentData
{
    public BehaviorRequestId RequestId;
    public BehaviorResultKind Kind;
    public uint ReasonId;
    public FixedString64Bytes Reason;
    public uint CreatedTick;
    public uint ReadyTick;
}

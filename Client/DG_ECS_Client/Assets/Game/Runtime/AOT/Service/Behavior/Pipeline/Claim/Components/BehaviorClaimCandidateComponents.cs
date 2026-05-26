using Unity.Entities;
using Unity.Mathematics;

public enum BehaviorClaimResourceKind : byte
{
    ActionSlot = 0,
    MotionSlot = 1,
    CurrentGridCell = 2,
    RotationSlot = 3,
    TagWrite = 4
}

public struct BehaviorClaimCandidate : IBufferElementData
{
    public BehaviorRequestId RequestId;
    public BehaviorClaimResourceKind ResourceKind;
    public Entity ResourceEntity;
    public int2 ResourceCell;
    public int Priority;
    public uint CreatedTick;
    public ulong StableSortKey;
}

public struct BehaviorClaimCandidateGenerated : IComponentData
{
    public uint Tick;
}

public struct BehaviorAcceptedClaimIntent : IBufferElementData
{
    public BehaviorRequestId RequestId;
    public BehaviorClaimResourceKind ResourceKind;
    public Entity ResourceEntity;
    public int2 ResourceCell;
    public int Priority;
    public uint CreatedTick;
    public ulong StableSortKey;
    public uint ArbitrationTick;
}

public struct BehaviorClaimArbitrated : IComponentData
{
    public uint Tick;
    public byte Accepted;
}

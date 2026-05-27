using Unity.Entities;
using Unity.Mathematics;

public enum BehaviorMovementContributionSourceKind : byte
{
    None = 0,
    Request = 1,
    Test = 255
}

public enum BehaviorMovementReductionStatus : byte
{
    None = 0,
    Resolved = 1,
    Neutralized = 2,
    Unresolved = 3,
    Invalid = 4
}

public enum BehaviorMovementSolveOutcomeStatus : byte
{
    None = 0,
    CanMove = 1,
    BlockedByObstacle = 2,
    BlockedByPushable = 3,
    Neutralized = 4,
    Unresolved = 5,
    Invalid = 6
}

public struct BehaviorMovementContribution : IBufferElementData
{
    public BehaviorRequestId RequestId;
    public Entity SourceRequestEntity;
    public Entity SubjectBody;
    public int2 Direction;
    public int Strength;
    public BehaviorMovementContributionSourceKind SourceKind;
    public uint Tick;
    public int Priority;
    public ulong StableSortKey;
}

public struct BehaviorMovementContributionGenerated : IComponentData
{
    public uint Tick;
}

public struct BehaviorMovementReduction : IBufferElementData
{
    public Entity SubjectBody;
    public int2 Direction;
    public int Strength;
    public BehaviorMovementReductionStatus Status;
    public uint Tick;
    public BehaviorRequestId RepresentativeRequestId;
    public Entity RepresentativeRequestEntity;
    public int Priority;
    public ulong StableSortKey;
}

public struct BehaviorMovementReductionSource : IBufferElementData
{
    public BehaviorRequestId RequestId;
    public Entity RequestEntity;
    public Entity SubjectBody;
    public uint Tick;
}

public struct BehaviorMovementReductionGenerated : IComponentData
{
    public uint Tick;
}

public struct BehaviorMovementSolveOutcome : IComponentData
{
    public Entity SubjectBody;
    public BehaviorMovementSolveOutcomeStatus Status;
    public int2 Direction;
    public uint Tick;
    public BehaviorRequestId RepresentativeRequestId;
    public Entity RepresentativeRequestEntity;
    public int Priority;
    public ulong StableSortKey;
}

public struct BehaviorMovementSolveBlocker : IBufferElementData
{
    public Entity Blocker;
    public Entity BlockerBody;
    public int2 Cell;
    public uint Tick;
}

public struct BehaviorMovementSolveOutcomeGenerated : IComponentData
{
    public uint Tick;
}

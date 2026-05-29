using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public enum BehaviorTraceStage : byte
{
    RuntimeRequest = 1,
    RequestGate = 2,
    Resolver = 3,
    ClaimCandidate = 4,
    ClaimArbitration = 5,
    MovementReducer = 6,
    MovementSolve = 7,
    PlanBuild = 8,
    PlanArbitration = 9,
    Commit = 10,
    RequestLifecycle = 11,
    Module = 12
}

public enum BehaviorTraceKind : byte
{
    RequestCreated = 1,
    Blocked = 2,
    WaitingForReadyTick = 3,
    Resolved = 4,
    Failed = 5,
    CandidateDeclared = 6,
    ClaimSkipped = 7,
    Winner = 8,
    Loser = 9,
    Declared = 10,
    ContributionAdded = 11,
    Reduced = 12,
    Neutralized = 13,
    Unresolved = 14,
    PlanProposed = 15,
    SourceAssociated = 16,
    PlanAccepted = 17,
    PlanRejected = 18,
    Applied = 19,
    ResultEmitted = 20,
    ModuleDiagnostic = 21
}

public static class BehaviorTraceCapacity
{
    public const int MaxRecords = 64;
}

public struct BehaviorTraceStageId
{
    public ulong Value;
}

public struct BehaviorTraceKindId
{
    public ulong Value;
}

public struct BehaviorTraceSettings : IComponentData
{
    public byte Enabled;
}

public struct BehaviorTraceRecord : IBufferElementData
{
    public uint Tick;
    public BehaviorTraceStage Stage;
    public BehaviorTraceKind Kind;
    public BehaviorModuleId ModuleId;
    public BehaviorTraceStageId StageId;
    public BehaviorTraceKindId KindId;
    public BehaviorRequestId RequestId;
    public Entity RequestEntity;
    public BehaviorRequestId RelatedRequestId;
    public Entity RelatedRequestEntity;
    public BehaviorConsequencePlanId PlanId;
    public Entity TargetEntity;
    public int2 Cell;
    public BehaviorResultReasonId ReasonId;
    public FixedString64Bytes Detail;
    public FixedString64Bytes Label;
}

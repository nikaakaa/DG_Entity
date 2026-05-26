using Unity.Collections;
using Unity.Entities;

public enum BehaviorRequestTerminalReason : byte
{
    None = 0,
    ResolverFailed = 1,
    ClaimFailed = 2,
    ArbitrationFailed = 3,
    CommitFailed = 4,
    TagBlocked = 5,
    ConsequenceFailed = 6,
    ConsequenceBlocked = 7,
    PlanRejected = 8,
    PushRequestCreated = 9
}

public enum BehaviorResultCloseReason : byte
{
    None = 0,
    RuntimeMissing = 1,
    RuntimeNotWaiting = 2,
    RuntimeTerminal = 3,
    RequestMismatch = 4,
    LifecycleConflict = 5
}

public struct BehaviorRequestTerminal : IComponentData
{
    public BehaviorResultKind ResultKind;
    public BehaviorRequestTerminalReason Reason;
    public FixedString64Bytes Detail;
    public byte ResultEmitted;
    public uint TerminalTick;
}

public struct BehaviorResultConsumed : IComponentData
{
    public uint Tick;
}

public struct BehaviorResultClosed : IComponentData
{
    public BehaviorResultCloseReason Reason;
    public uint Tick;
}

public struct BehaviorRequestLifecycleConflict : IComponentData
{
    public BehaviorResultKind ExpectedKind;
    public BehaviorResultKind ExistingKind;
    public BehaviorRequestTerminalReason ExpectedReason;
    public FixedString64Bytes ExpectedDetail;
    public FixedString64Bytes ExistingReason;
    public uint Tick;
}

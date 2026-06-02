using Unity.Entities;
using Unity.Mathematics;

public enum BehaviorMovementContributionSourceKind : byte
{
    None = 0,
    Request = 1,
    RopeConstraint = 2,
    ForcedAdjacencyConstraint = 3,
    Test = 255
}

public enum BehaviorMovementContributionLinkMode : byte
{
    None = 0,
    DrivesLinkedMovement = 1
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
    public BehaviorMovementContributionLinkMode LinkMode;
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
    public BehaviorMovementContributionSourceKind SourceKind;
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

public struct BehaviorMovementPlanBuildGenerated : IComponentData
{
    public uint Tick;
}

public struct BehaviorMovementReductionInput
{
    public BehaviorRequestId RequestId;
    public Entity RequestEntity;
    public int2 Direction;
    public int Strength;
    public BehaviorMovementContributionSourceKind SourceKind;
    public uint Tick;
    public int Priority;
    public ulong StableSortKey;
}

public enum BehaviorMovementSolveTerminalDetail : byte
{
    None = 0,
    InvalidMovementReduction = 1,
    MissingResolvedBody = 2,
    TranslationLocked = 3,
    MissingMemberGridPosition = 4,
    MissingGridSpatialIndex = 5,
    ExternalGridBlocker = 6
}

public struct BehaviorMovementSolveInput
{
    public Entity SubjectBody;
    public BehaviorMovementReduction Reduction;
    public byte HasResolvedBody;
    public byte CanTranslate;
    public byte HasGridSpatialIndex;
}

public struct BehaviorMovementSolveMemberSnapshot
{
    public Entity Member;
    public int2 FromCell;
    public int2 ToCell;
    public byte IsAvailable;
    public byte HasGridPosition;
}

public struct BehaviorMovementSolveBlockerSnapshot
{
    public Entity Blocker;
    public Entity BlockerBody;
    public int2 Cell;
    public byte CanBePushed;
}

public struct BehaviorMovementSolveDecision
{
    public BehaviorMovementSolveOutcomeStatus Status;
    public Entity TraceTargetBlocker;
    public BehaviorMovementSolveTerminalDetail TerminalDetail;
}

public enum BehaviorMovementPlanDraftStatus : byte
{
    None = 0,
    Created = 1,
    MissingMemberGridPosition = 2
}

public struct BehaviorMovementPlanDraftInput
{
    public BehaviorMovementSolveOutcome Outcome;
    public BehaviorRequestId PlanRequestId;
    public Entity PlanRequestEntity;
    public uint Tick;
}

public struct BehaviorMovementPlanDraftMemberInput
{
    public Entity Member;
    public int2 FromCell;
    public int2 ToCell;
    public byte IsAvailable;
    public byte HasGridPosition;
}

public struct BehaviorMovementPlanDraftEffect
{
    public Entity Target;
    public int2 FromCell;
    public int2 ToCell;
}

public struct BehaviorMovementPlanDraftSource
{
    public BehaviorRequestId SourceRequestId;
    public Entity SourceRequestEntity;
    public BehaviorConsequencePlanSourceRole SourceRole;
}

public struct BehaviorMovementPlanDraftResult
{
    public BehaviorMovementPlanDraftStatus Status;
}

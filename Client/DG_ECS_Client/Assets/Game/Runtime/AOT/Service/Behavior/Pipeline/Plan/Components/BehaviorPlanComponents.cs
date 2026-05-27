using Unity.Entities;
using Unity.Mathematics;

public enum BehaviorConsequencePlanKind : byte
{
    GridDisplacement = 1
}

public enum BehaviorConsequencePlanStatus : byte
{
    Proposed = 0,
    Accepted = 1,
    Rejected = 2,
    Applied = 3
}

public enum BehaviorPlanConflictKind : byte
{
    None = 0,
    MultiplePlansForRequest = 1,
    WriteGridPosition = 2,
    OccupyGridCell = 3,
    MoveTarget = 4
}

public enum BehaviorPlanConflictKeyKind : byte
{
    WriteGridPosition = 1,
    OccupyGridCell = 2,
    MoveTarget = 3
}

public enum BehaviorConsequencePlanSourceRole : byte
{
    Representative = 1,
    Associated = 2
}

public struct BehaviorConsequencePlanId
{
    public BehaviorRequestId RequestId;
    public uint LocalSequence;
}

public struct BehaviorConsequencePlan : IBufferElementData
{
    public BehaviorConsequencePlanId PlanId;
    public BehaviorRequestId RequestId;
    public BehaviorConsequencePlanKind PlanKind;
    public BehaviorConsequencePlanStatus Status;
    public int Priority;
    public uint CreatedTick;
    public ulong StableSortKey;
}

public struct BehaviorGridDisplacementEffect : IBufferElementData
{
    public BehaviorConsequencePlanId PlanId;
    public BehaviorRequestId RequestId;
    public Entity Target;
    public int2 FromCell;
    public int2 ToCell;
}

public struct BehaviorPlanConflictKey : IBufferElementData
{
    public BehaviorConsequencePlanId PlanId;
    public BehaviorRequestId RequestId;
    public BehaviorPlanConflictKeyKind KeyKind;
    public Entity TargetEntity;
    public int2 TargetCell;
}

public struct BehaviorConsequencePlanSource : IBufferElementData
{
    public BehaviorConsequencePlanId PlanId;
    public BehaviorRequestId PlanRequestId;
    public BehaviorRequestId SourceRequestId;
    public Entity SourceRequestEntity;
    public uint Tick;
    public BehaviorConsequencePlanSourceRole SourceRole;
}

public struct BehaviorConsequencePlanGenerated : IComponentData
{
    public uint Tick;
}

public struct BehaviorConsequencePlanArbitrated : IComponentData
{
    public uint Tick;
}

public struct BehaviorPlanArbitrationLoserDetail
{
    public BehaviorConsequencePlanId PlanId;
    public BehaviorPlanConflictKind ConflictKind;
    public Entity ConflictingTarget;
    public int2 ConflictingCell;
}

public struct BehaviorPlanArbitrationInput
{
    public Entity RequestEntity;
    public BehaviorRequestId RequestId;
    public BehaviorConsequencePlanId PlanId;
    public int PlanIndex;
    public int Priority;
    public ulong StableSortKey;
}

public struct BehaviorPlanArbitrationConflictKey
{
    public int InputIndex;
    public BehaviorConsequencePlanId PlanId;
    public BehaviorPlanConflictKeyKind KeyKind;
    public Entity TargetEntity;
    public int2 TargetCell;
}

public struct BehaviorPlanArbitrationDecision
{
    public int InputIndex;
    public BehaviorConsequencePlanStatus Status;
    public BehaviorPlanArbitrationLoserDetail Detail;
}

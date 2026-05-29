using Unity.Entities;
using Unity.Mathematics;

public static class BehaviorMovementGridPlanStaticIds
{
    public static BehaviorPlanKindId GridDisplacementPlan => new BehaviorPlanKindId { Value = 1 };
    public static BehaviorPlanConflictKeyKindId WriteGridPositionKey => new BehaviorPlanConflictKeyKindId { Value = 1 };
    public static BehaviorPlanConflictKeyKindId OccupyGridCellKey => new BehaviorPlanConflictKeyKindId { Value = 2 };
    public static BehaviorPlanConflictKeyKindId MoveTargetKey => new BehaviorPlanConflictKeyKindId { Value = 3 };
    public static BehaviorAuthorityFactKindId GridPositionFact => new BehaviorAuthorityFactKindId { Value = 1 };
    public static BehaviorFinalEffectKindId WriteGridPositionEffect => new BehaviorFinalEffectKindId { Value = 1 };
    public static BehaviorFinalEffectKindId OccupyGridCellEffect => new BehaviorFinalEffectKindId { Value = 2 };
    public static BehaviorFinalEffectKindId MoveTargetEffect => new BehaviorFinalEffectKindId { Value = 3 };
}

public struct BehaviorGridDisplacementEffect : IBufferElementData
{
    public BehaviorConsequencePlanId PlanId;
    public BehaviorRequestId RequestId;
    public Entity Target;
    public int2 FromCell;
    public int2 ToCell;
}

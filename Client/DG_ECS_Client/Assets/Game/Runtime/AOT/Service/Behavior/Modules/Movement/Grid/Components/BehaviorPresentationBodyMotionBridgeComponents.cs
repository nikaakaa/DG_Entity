using Unity.Entities;

public struct BehaviorPresentationBodyMotionBridgeEmitted : IComponentData
{
    public uint Tick;
    public BehaviorConsequencePlanId PlanId;
    public Entity SourceBody;
    public PresentationBodyMotionKind MotionKind;
}

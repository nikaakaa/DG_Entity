using Unity.Entities;

public struct BehaviorCommitApplied : IComponentData
{
    public BehaviorConsequencePlanId PlanId;
    public uint Tick;
    public int EffectCount;
}

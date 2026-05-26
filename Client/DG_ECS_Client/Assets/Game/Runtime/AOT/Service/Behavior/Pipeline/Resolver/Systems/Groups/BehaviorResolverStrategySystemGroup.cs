using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorPropagationResolverSystem))]
[UpdateBefore(typeof(BehaviorClaimCandidateBuildSystemGroup))]
public partial class BehaviorResolverStrategySystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

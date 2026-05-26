using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorProgramRuntimeAdvanceSystem))]
[UpdateAfter(typeof(BehaviorRequestGateSystemGroup))]
[UpdateBefore(typeof(BehaviorResolverDeclarationCountResetSystem))]
public partial class BehaviorRequestDeclarationSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorProgramRuntimeAdvanceSystem))]
[UpdateBefore(typeof(BehaviorRequestDeclarationSystemGroup))]
public partial class BehaviorRequestGateSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorResolverStrategySystemGroup))]
[UpdateBefore(typeof(BehaviorClaimArbitrationSystem))]
public partial class BehaviorClaimCandidateBuildSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorClaimArbitrationSystem))]
public partial class BehaviorConsequenceResolveSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorConsequenceResolveSystemGroup))]
public partial class BehaviorPlanArbitrationSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorPlanArbitrationSystemGroup))]
[UpdateBefore(typeof(BehaviorRequestResultLifecycleSystem))]
public partial class BehaviorCommitSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

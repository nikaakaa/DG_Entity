using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorStartRequestSystem))]
[UpdateBefore(typeof(BehaviorProgramRuntimeAdvanceSystem))]
public partial class BehaviorRuntimeStartInputTransferSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorProgramRuntimeAdvanceSystem))]
[UpdateBefore(typeof(BehaviorRequestGateSystemGroup))]
public partial class BehaviorRuntimeRequestInputTransferSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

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

[UpdateInGroup(typeof(BehaviorConsequenceResolveSystemGroup))]
public partial class BehaviorConsequenceInputSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(BehaviorConsequenceResolveSystemGroup))]
[UpdateAfter(typeof(BehaviorConsequenceInputSystemGroup))]
public partial class BehaviorConsequenceReduceSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(BehaviorConsequenceResolveSystemGroup))][UpdateAfter(typeof(BehaviorConsequenceReduceSystemGroup))]
[UpdateAfter(typeof(BehaviorConsequenceInputSystemGroup))]
public partial class BehaviorConsequenceRuleSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(BehaviorConsequenceResolveSystemGroup))]
[UpdateAfter(typeof(BehaviorConsequenceRuleSystemGroup))]
[UpdateAfter(typeof(BehaviorConsequenceReduceSystemGroup))]
[UpdateAfter(typeof(BehaviorConsequenceInputSystemGroup))]
public partial class BehaviorConsequencePlanBuildSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(BehaviorConsequenceResolveSystemGroup))]
[UpdateAfter(typeof(BehaviorConsequencePlanBuildSystemGroup))]
[UpdateAfter(typeof(BehaviorConsequenceRuleSystemGroup))]
[UpdateAfter(typeof(BehaviorConsequenceReduceSystemGroup))]
[UpdateAfter(typeof(BehaviorConsequenceInputSystemGroup))]
public partial class BehaviorConsequenceDownstreamRequestSystemGroup : ComponentSystemGroup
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

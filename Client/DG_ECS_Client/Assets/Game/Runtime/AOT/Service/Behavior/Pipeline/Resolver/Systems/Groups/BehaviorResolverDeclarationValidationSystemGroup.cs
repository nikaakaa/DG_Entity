using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorResolverDeclarationCountResetSystem))]
[UpdateBefore(typeof(BehaviorPropagationResolverSystem))]
public partial class BehaviorResolverDeclarationValidationSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

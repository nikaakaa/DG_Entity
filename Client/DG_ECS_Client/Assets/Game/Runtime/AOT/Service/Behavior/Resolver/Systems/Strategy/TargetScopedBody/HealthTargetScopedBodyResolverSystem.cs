using Unity.Entities;

[UpdateInGroup(typeof(BehaviorResolverStrategySystemGroup))]
public partial class HealthTargetScopedBodyResolverSystem : TargetScopedBodyResolverSystem<HealthBodyScopeTag>
{
}

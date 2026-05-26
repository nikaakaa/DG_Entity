using Unity.Entities;

[UpdateInGroup(typeof(BehaviorResolverStrategySystemGroup))]
public partial class HealthHealthIncidentEdgeScopedBodyResolverSystem
    : IncidentEdgeScopedBodyResolverSystem<HealthBodyScopeTag, HealthEdgeTag>
{
}

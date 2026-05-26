using Unity.Entities;

[UpdateInGroup(typeof(BehaviorResolverStrategySystemGroup))]
public partial class RigidHardIncidentEdgeScopedBodyResolverSystem
    : IncidentEdgeScopedBodyResolverSystem<RigidBodyScopeTag, HardEdgeTag>
{
}

using Unity.Entities;

[UpdateInGroup(typeof(TickDomainSystemGroup))]
public partial class RigidBodySourceCommandSystem : ScopedBodySourceCommandSystem<RigidBodyScopeTag>
{
}

[UpdateInGroup(typeof(TickDomainSystemGroup))]
public partial class HealthBodySourceCommandSystem : ScopedBodySourceCommandSystem<HealthBodyScopeTag>
{
}

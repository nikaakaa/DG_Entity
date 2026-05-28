using Unity.Entities;

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(RigidBodySourceGrantResolutionSystem))]
public partial class RigidBodySourceCommandSystem : ScopedBodySourceCommandSystem<RigidBodyScopeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(HealthBodySourceGrantResolutionSystem))]
public partial class HealthBodySourceCommandSystem : ScopedBodySourceCommandSystem<HealthBodyScopeTag>
{
}

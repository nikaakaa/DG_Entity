using Unity.Entities;

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(GraphLifecycleSystem))]
[UpdateBefore(typeof(HealthBodyDirtyFromDestroySystem))]
public partial class HealthBodySourceDirtySystem : ScopedBodySourceDirtySystem<HealthBodyScopeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(HealthBodySourceCommandSystem))]
[UpdateBefore(typeof(GraphLifecycleSystem))]
[UpdateBefore(typeof(HealthBodyDirtyFromDestroySystem))]
public partial class HealthBodyGraphDirtySystem : ScopedBodyGraphDirtySystem<HealthBodyScopeTag, HealthEdgeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(HealthBodyGraphDirtySystem))]
[UpdateBefore(typeof(HealthBodyLifecycleSystem))]
public partial class HealthBodyDirtyFromDestroySystem : ScopedBodyDirtyFromDestroySystem<HealthBodyScopeTag, HealthEdgeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(HealthBodyDirtyFromDestroySystem))]
[UpdateAfter(typeof(HealthBodyGraphDirtySystem))]
[UpdateBefore(typeof(HealthBodyMemberOwnerIndexSystem))]
public partial class HealthBodyLifecycleSystem : ScopedBodyLifecycleSystem<HealthBodyScopeTag, HealthEdgeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(HealthBodyLifecycleSystem))]
public partial class HealthBodyMemberOwnerIndexSystem : ScopedBodyMemberOwnerIndexSystem<HealthBodyScopeTag>
{
}

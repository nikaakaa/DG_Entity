using Unity.Entities;

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(GraphLifecycleSystem))]
public partial class HealthBodySourceDirtySystem : ScopedBodySourceDirtySystem<HealthBodyScopeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(HealthBodySourceCommandSystem))]
[UpdateBefore(typeof(GraphLifecycleSystem))]
public partial class HealthBodyGraphDirtySystem : ScopedBodyGraphDirtySystem<HealthBodyScopeTag, HealthEdgeTag>
{
}

[UpdateInGroup(typeof(TickCommitSystemGroup))]
[UpdateAfter(typeof(DeferredDestroySystem))]
public partial class HealthBodyDirtyFromDestroySystem : ScopedBodyDirtyFromDestroySystem<HealthBodyScopeTag, HealthEdgeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(HealthBodyGraphDirtySystem))]
[UpdateAfter(typeof(GraphIncidentIndexBuildSystem))]
[UpdateBefore(typeof(HealthBodyMemberOwnerIndexSystem))]
public partial class HealthBodyLifecycleSystem : ScopedBodyLifecycleSystem<HealthBodyScopeTag, HealthEdgeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(HealthBodyLifecycleSystem))]
public partial class HealthBodyMemberOwnerIndexSystem : ScopedBodyMemberOwnerIndexSystem<HealthBodyScopeTag>
{
}

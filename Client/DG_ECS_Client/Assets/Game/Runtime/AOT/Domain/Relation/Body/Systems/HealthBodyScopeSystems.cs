using Unity.Entities;

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateBefore(typeof(HealthBodyGraphDirtySystem))]
public partial class HealthBodySourceDirtySystem : ScopedBodySourceDirtySystem<HealthBodyScopeTag>
{
}

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(HealthBodySourceDirtySystem))]
[UpdateBefore(typeof(HealthBodyDirtyFromDestroySystem))]
public partial class HealthBodyGraphDirtySystem : ScopedBodyGraphDirtySystem<HealthBodyScopeTag, HealthEdgeTag>
{
}

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(HealthBodyGraphDirtySystem))]
[UpdateBefore(typeof(HealthBodyLifecycleSystem))]
public partial class HealthBodyDirtyFromDestroySystem : ScopedBodyDirtyFromDestroySystem<HealthBodyScopeTag, HealthEdgeTag>
{
}

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(HealthBodyDirtyFromDestroySystem))]
[UpdateAfter(typeof(HealthBodyGraphDirtySystem))]
[UpdateBefore(typeof(HealthBodyMemberOwnerIndexSystem))]
public partial class HealthBodyLifecycleSystem : ScopedBodyLifecycleSystem<HealthBodyScopeTag, HealthEdgeTag>
{
}

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(HealthBodyLifecycleSystem))]
public partial class HealthBodyMemberOwnerIndexSystem : ScopedBodyMemberOwnerIndexSystem<HealthBodyScopeTag>
{
}

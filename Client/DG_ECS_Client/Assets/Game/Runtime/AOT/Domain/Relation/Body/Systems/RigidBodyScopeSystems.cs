using Unity.Entities;

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateBefore(typeof(RigidBodyGraphDirtySystem))]
public partial class RigidBodySourceDirtySystem : ScopedBodySourceDirtySystem<RigidBodyScopeTag>
{
}

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(RigidBodySourceDirtySystem))]
[UpdateBefore(typeof(RigidBodyDirtyFromDestroySystem))]
public partial class RigidBodyGraphDirtySystem : ScopedBodyGraphDirtySystem<RigidBodyScopeTag, HardEdgeTag>
{
}

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(RigidBodyGraphDirtySystem))]
[UpdateBefore(typeof(RigidBodyLifecycleSystem))]
public partial class RigidBodyDirtyFromDestroySystem : ScopedBodyDirtyFromDestroySystem<RigidBodyScopeTag, HardEdgeTag>
{
}

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(RigidBodyDirtyFromDestroySystem))]
[UpdateAfter(typeof(RigidBodyGraphDirtySystem))]
[UpdateBefore(typeof(RigidBodyMemberOwnerIndexSystem))]
public partial class RigidBodyLifecycleSystem : ScopedBodyLifecycleSystem<RigidBodyScopeTag, HardEdgeTag>
{
}

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(RigidBodyLifecycleSystem))]
public partial class RigidBodyMemberOwnerIndexSystem : ScopedBodyMemberOwnerIndexSystem<RigidBodyScopeTag>
{
}

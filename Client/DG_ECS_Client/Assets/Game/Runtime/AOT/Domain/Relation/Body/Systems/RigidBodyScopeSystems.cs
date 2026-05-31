using Unity.Entities;

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(GraphLifecycleSystem))]
public partial class RigidBodySourceDirtySystem : ScopedBodySourceDirtySystem<RigidBodyScopeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(RigidBodySourceCommandSystem))]
[UpdateBefore(typeof(GraphLifecycleSystem))]
public partial class RigidBodyGraphDirtySystem : ScopedBodyGraphDirtySystem<RigidBodyScopeTag, HardEdgeTag>
{
}

[UpdateInGroup(typeof(TickCommitSystemGroup))]
[UpdateAfter(typeof(DeferredDestroySystem))]
public partial class RigidBodyDirtyFromDestroySystem : ScopedBodyDirtyFromDestroySystem<RigidBodyScopeTag, HardEdgeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(RigidBodyGraphDirtySystem))]
[UpdateAfter(typeof(GraphIncidentIndexBuildSystem))]
[UpdateBefore(typeof(RigidBodyMemberOwnerIndexSystem))]
public partial class RigidBodyLifecycleSystem : ScopedBodyLifecycleSystem<RigidBodyScopeTag, HardEdgeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(RigidBodyLifecycleSystem))]
public partial class RigidBodyMemberOwnerIndexSystem : ScopedBodyMemberOwnerIndexSystem<RigidBodyScopeTag>
{
}

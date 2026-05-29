using Unity.Entities;

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(GraphLifecycleSystem))]
[UpdateBefore(typeof(RigidBodyDirtyFromDestroySystem))]
public partial class RigidBodySourceDirtySystem : ScopedBodySourceDirtySystem<RigidBodyScopeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(RigidBodySourceCommandSystem))]
[UpdateBefore(typeof(GraphLifecycleSystem))]
[UpdateBefore(typeof(RigidBodyDirtyFromDestroySystem))]
public partial class RigidBodyGraphDirtySystem : ScopedBodyGraphDirtySystem<RigidBodyScopeTag, HardEdgeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(RigidBodyGraphDirtySystem))]
[UpdateBefore(typeof(RigidBodyLifecycleSystem))]
public partial class RigidBodyDirtyFromDestroySystem : ScopedBodyDirtyFromDestroySystem<RigidBodyScopeTag, HardEdgeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(RigidBodyDirtyFromDestroySystem))]
[UpdateAfter(typeof(RigidBodyGraphDirtySystem))]
[UpdateBefore(typeof(RigidBodyMemberOwnerIndexSystem))]
public partial class RigidBodyLifecycleSystem : ScopedBodyLifecycleSystem<RigidBodyScopeTag, HardEdgeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(RigidBodyLifecycleSystem))]
public partial class RigidBodyMemberOwnerIndexSystem : ScopedBodyMemberOwnerIndexSystem<RigidBodyScopeTag>
{
}

using Unity.Entities;

[assembly: RegisterGenericComponentType(typeof(BodyTag<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyTag<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceTag<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceTag<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyDirtyTag<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyDirtyTag<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyMemberOwnerIndexDirtyTag<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyMemberOwnerIndexDirtyTag<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyMemberOwner<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyMemberOwner<HealthBodyScopeTag>))]

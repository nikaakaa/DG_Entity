using Unity.Entities;

[assembly: RegisterGenericComponentType(typeof(BodySourceDeclareRequest<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceDeclareRequest<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceRevokeRequest<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceRevokeRequest<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceGrant<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceGrant<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceGrantRequest<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceGrantRequest<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceReleaseRequest<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceReleaseRequest<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceManagedByGrants<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceManagedByGrants<HealthBodyScopeTag>))]

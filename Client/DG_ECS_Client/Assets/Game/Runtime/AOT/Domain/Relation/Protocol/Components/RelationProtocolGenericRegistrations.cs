using Unity.Entities;

[assembly: RegisterGenericComponentType(typeof(BodySourceDeclareRequest<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceDeclareRequest<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceRevokeRequest<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySourceRevokeRequest<HealthBodyScopeTag>))]

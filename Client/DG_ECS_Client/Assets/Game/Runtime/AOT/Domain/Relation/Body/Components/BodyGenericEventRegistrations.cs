using Unity.Entities;

[assembly: RegisterGenericComponentType(typeof(BodyCreatedEvent<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyCreatedEvent<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyChangedEvent<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyChangedEvent<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyMergedEvent<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyMergedEvent<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySplitEvent<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodySplitEvent<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyDestroyedEvent<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BodyDestroyedEvent<HealthBodyScopeTag>))]

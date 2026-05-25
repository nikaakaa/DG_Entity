using Unity.Entities;

[assembly: RegisterGenericComponentType(typeof(BehaviorResolveScope<RigidBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BehaviorResolveScope<HealthBodyScopeTag>))]
[assembly: RegisterGenericComponentType(typeof(BehaviorResolveEdgeFilter<HardEdgeTag>))]
[assembly: RegisterGenericComponentType(typeof(BehaviorResolveEdgeFilter<HealthEdgeTag>))]

using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorRuntimeRequestDeclarationSystemGroup))]
[UpdateBefore(typeof(BehaviorResolverDeclarationValidationSystemGroup))]
public partial class BehaviorResolverDeclarationCountResetSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        RemoveCount<BehaviorResolveStrategyDeclarationCount>();
        RemoveCount<BehaviorResolveScopeDeclarationCount>();
        RemoveCount<BehaviorResolveEdgeFilterDeclarationCount>();
        RemoveCount<BehaviorResolveRequiresEdgeFilter>();
    }

    private void RemoveCount<TCount>()
        where TCount : unmanaged, IComponentData
    {
        using var query = EntityManager.CreateEntityQuery(typeof(TCount));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var entity = entities[i];

            if (EntityManager.HasComponent<TCount>(entity))
            {
                EntityManager.RemoveComponent<TCount>(entity);
            }
        }
    }
}

using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorResolverDeclarationValidationSystemGroup))]
[UpdateBefore(typeof(BehaviorResolverStrategySystemGroup))]
public partial class BehaviorPropagationResolverSystem : SystemBase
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

        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorRequest));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (EntityManager.HasComponent<BehaviorResolveResult>(requestEntity)
                || EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
                || !BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
            {
                continue;
            }

            var strategyCount = GetStrategyCount(requestEntity);

            if (strategyCount == 0)
            {
                BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.MissingStrategy);
                continue;
            }

            if (strategyCount > 1)
            {
                BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.AmbiguousStrategy);
                continue;
            }

            var scopeCount = GetScopeCount(requestEntity);

            if (scopeCount == 0)
            {
                BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.MissingScope);
                continue;
            }

            if (scopeCount > 1)
            {
                BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.AmbiguousScope);
                continue;
            }

            var edgeFilterCount = GetEdgeFilterCount(requestEntity);

            if (edgeFilterCount > 1)
            {
                BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.AmbiguousEdgeFilter);
                continue;
            }

            if (EntityManager.HasComponent<BehaviorResolveRequiresEdgeFilter>(requestEntity)
                && edgeFilterCount == 0)
            {
                BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.NoCandidate);
            }
        }
    }

    private byte GetStrategyCount(Entity requestEntity)
    {
        return EntityManager.HasComponent<BehaviorResolveStrategyDeclarationCount>(requestEntity)
            ? EntityManager.GetComponentData<BehaviorResolveStrategyDeclarationCount>(requestEntity).Value
            : (byte)0;
    }

    private byte GetScopeCount(Entity requestEntity)
    {
        return EntityManager.HasComponent<BehaviorResolveScopeDeclarationCount>(requestEntity)
            ? EntityManager.GetComponentData<BehaviorResolveScopeDeclarationCount>(requestEntity).Value
            : (byte)0;
    }

    private byte GetEdgeFilterCount(Entity requestEntity)
    {
        return EntityManager.HasComponent<BehaviorResolveEdgeFilterDeclarationCount>(requestEntity)
            ? EntityManager.GetComponentData<BehaviorResolveEdgeFilterDeclarationCount>(requestEntity).Value
            : (byte)0;
    }
}

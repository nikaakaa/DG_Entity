using Unity.Collections;
using Unity.Entities;

public abstract partial class BehaviorResolveStrategyDeclarationSystem<TMarker> : SystemBase
    where TMarker : unmanaged, IComponentData
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        if (!CanRun())
        {
            return;
        }

        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(TMarker));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (!EntityManager.HasComponent<BehaviorResolveResult>(requestEntity)
                && !EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
                && BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
            {
                BehaviorResolverDeclarationCounter.IncrementStrategy(EntityManager, requestEntity);
            }
        }
    }

    private bool CanRun()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();
        return (tickEvent.Flags & TickPipelineFlags.BehaviorVm) != 0;
    }
}

[UpdateInGroup(typeof(BehaviorResolverDeclarationValidationSystemGroup))]
public partial class TargetScopedBodyStrategyDeclarationSystem
    : BehaviorResolveStrategyDeclarationSystem<BehaviorResolveWithTargetScopedBody>
{
}

[UpdateInGroup(typeof(BehaviorResolverDeclarationValidationSystemGroup))]
public partial class IncidentEdgeScopedBodyStrategyDeclarationSystem
    : BehaviorResolveStrategyDeclarationSystem<BehaviorResolveWithIncidentEdgeScopedBody>
{
    protected override void OnUpdate()
    {
        base.OnUpdate();

        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorResolveWithIncidentEdgeScopedBody));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (EntityManager.HasComponent<BehaviorResolveResult>(requestEntity)
                || EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
                || !BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity)
                || EntityManager.HasComponent<BehaviorResolveRequiresEdgeFilter>(requestEntity))
            {
                continue;
            }

            EntityManager.AddComponentData(requestEntity, new BehaviorResolveRequiresEdgeFilter());
        }
    }
}

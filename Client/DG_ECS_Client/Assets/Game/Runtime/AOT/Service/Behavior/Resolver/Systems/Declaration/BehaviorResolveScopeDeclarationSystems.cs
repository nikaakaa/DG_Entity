using Unity.Collections;
using Unity.Entities;

public abstract partial class BehaviorResolveScopeDeclarationSystem<TScope> : SystemBase
    where TScope : unmanaged, IComponentData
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

        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorResolveScope<TScope>));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (!EntityManager.HasComponent<BehaviorResolveResult>(requestEntity)
                && !EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
                && BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
            {
                BehaviorResolverDeclarationCounter.IncrementScope(EntityManager, requestEntity);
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
public partial class RigidBodyScopeDeclarationSystem
    : BehaviorResolveScopeDeclarationSystem<RigidBodyScopeTag>
{
}

[UpdateInGroup(typeof(BehaviorResolverDeclarationValidationSystemGroup))]
public partial class HealthBodyScopeDeclarationSystem
    : BehaviorResolveScopeDeclarationSystem<HealthBodyScopeTag>
{
}

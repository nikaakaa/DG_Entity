using Unity.Collections;
using Unity.Entities;

public abstract partial class TargetScopedBodyResolverSystem<TScope> : SystemBase
    where TScope : unmanaged, IComponentData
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

        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorResolveWithTargetScopedBody),
            typeof(BehaviorResolveScope<TScope>));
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

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (!EntityLifecycle.CanUse(EntityManager, request.Target))
            {
                BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.MissingTarget);
                continue;
            }

            var bodyLookup = BehaviorResolverBodyLookup.FindScopedBody<TScope>(EntityManager, request.Target);

            if (bodyLookup.IsAmbiguous != 0)
            {
                BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.AmbiguousScopeBody);
                continue;
            }

            if (bodyLookup.Body == Entity.Null)
            {
                BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.MissingScopeBody);
                continue;
            }

            BehaviorResolverOutput.AddBody(EntityManager, requestEntity, bodyLookup.Body);
            BehaviorResolverOutput.AddMembers(EntityManager, requestEntity, bodyLookup.Body);
            BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.Succeeded);
        }
    }
}

using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorRequestDeclarationSystemGroup))]
[UpdateBefore(typeof(BehaviorResolverDeclarationCountResetSystem))]
public partial class BehaviorGeneratedRequestDeclarationSystem : SystemBase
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

            if (!CanFailMissingDeclaration(requestEntity))
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (!BehaviorGeneratedStaticRequestCatalog.TryGetRequestDeclaration(request.RequestTypeId, out var declaration))
            {
                BehaviorRequestTerminalWriter.TrySet(
                    EntityManager,
                    requestEntity,
                    ReadSimulationTick(),
                    BehaviorTraceStage.RequestGate,
                    BehaviorTraceKind.Failed,
                    BehaviorResultClasses.Failed,
                    BehaviorResultReasons.ConsequenceFailed,
                    new FixedString64Bytes("MissingRequestDeclarationCatalog"));
                continue;
            }

            BehaviorRequestTerminalWriter.TrySet(
                EntityManager,
                requestEntity,
                ReadSimulationTick(),
                BehaviorTraceStage.RequestGate,
                BehaviorTraceKind.Failed,
                BehaviorResultClasses.Failed,
                declaration.MissingInputReasonId,
                new FixedString64Bytes("MissingModuleDeclaration"));
        }
    }

    private bool CanFailMissingDeclaration(Entity requestEntity)
    {
        return BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity)
            && !EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
            && !EntityManager.HasComponent<BehaviorRequestDeclaration>(requestEntity);
    }

    private uint ReadSimulationTick()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }
}

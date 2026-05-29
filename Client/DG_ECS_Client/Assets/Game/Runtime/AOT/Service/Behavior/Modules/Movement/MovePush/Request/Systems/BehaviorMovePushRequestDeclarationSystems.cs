using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorRuntimeStartInputTransferSystemGroup))]
public partial class BehaviorMovePushStartInputTransferSystem : SystemBase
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

        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorRuntimeInputCarrier), typeof(MoveDirection));
        using var carrierEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < carrierEntities.Length; i++)
        {
            var carrierEntity = carrierEntities[i];
            var carrier = EntityManager.GetComponentData<BehaviorRuntimeInputCarrier>(carrierEntity);

            if (carrier.Runtime == Entity.Null
                || !EntityManager.Exists(carrier.Runtime)
                || EntityManager.HasComponent<MoveDirection>(carrier.Runtime))
            {
                continue;
            }

            EntityManager.AddComponentData(carrier.Runtime, EntityManager.GetComponentData<MoveDirection>(carrierEntity));
        }
    }
}

[UpdateInGroup(typeof(BehaviorRuntimeRequestInputTransferSystemGroup))]
public partial class BehaviorMovePushRequestInputTransferSystem : SystemBase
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

            if (EntityManager.HasComponent<MoveDirection>(requestEntity))
            {
                continue;
            }

            if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
                || EntityManager.HasComponent<BehaviorRequestDeclaration>(requestEntity))
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (!BehaviorMovePushRequestTypes.IsMove(request.RequestTypeId)
                || request.Runtime == Entity.Null
                || !EntityManager.Exists(request.Runtime)
                || !CanTransferToRequest(request.Runtime, request.RequestTypeId)
                || !EntityManager.HasComponent<MoveDirection>(request.Runtime))
            {
                continue;
            }

            EntityManager.AddComponentData(requestEntity, EntityManager.GetComponentData<MoveDirection>(request.Runtime));
        }
    }

    private bool CanTransferToRequest(Entity runtime, BehaviorRequestTypeId requestTypeId)
    {
        if (!EntityManager.HasComponent<BehaviorRuntimeRequestInputTarget>(runtime))
        {
            return false;
        }

        var target = EntityManager.GetComponentData<BehaviorRuntimeRequestInputTarget>(runtime);
        return target.RequestTypeId.Value == requestTypeId.Value;
    }
}

[UpdateInGroup(typeof(BehaviorRequestDeclarationSystemGroup))]
public partial class BehaviorMoveRequestDeclarationSystem : SystemBase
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

            if (!CanDeclare(requestEntity))
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (!BehaviorGeneratedStaticRequestCatalog.TryGetRequestDeclaration(request.RequestTypeId, out var declaration)
                || !BehaviorMovePushRequestTypes.IsMove(request.RequestTypeId))
            {
                continue;
            }

            if (!TryEnsureDirection(requestEntity, declaration))
            {
                continue;
            }

            ApplyDeclaration(requestEntity, request, declaration, tickEvent.SourceId);
            BehaviorTraceWriter.Append(
                EntityManager,
                requestEntity,
                ReadSimulationTick(),
                BehaviorTraceStage.Module,
                BehaviorTraceKind.Declared,
                detail: declaration.TraceLabel,
                targetEntity: request.Target,
                cell: ReadDirection(requestEntity),
                moduleId: BehaviorMovePushStaticIds.Module,
                stageId: BehaviorMovePushStaticIds.TraceStage,
                kindId: BehaviorMovePushStaticIds.DeclaredTraceKind,
                label: declaration.TraceLabel);
        }
    }

    private bool CanDeclare(Entity requestEntity)
    {
        return BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity)
            && !EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
            && !EntityManager.HasComponent<BehaviorRequestDeclaration>(requestEntity);
    }

    private void ApplyDeclaration(
        Entity requestEntity,
        BehaviorRequest request,
        BehaviorStaticRequestDeclaration declaration,
        uint sourceId)
    {
        EntityManager.AddComponentData(requestEntity, new BehaviorRequestDeclaration
        {
            RequestTypeId = declaration.RequestTypeId,
            SourceId = sourceId
        });

        if (declaration.ResolverContractId.Value == BehaviorMovePushStaticIds.TargetScopedRigidBodyResolver.Value)
        {
            BehaviorResolverContractWriter.RequireTargetScopedBody<RigidBodyScopeTag>(EntityManager, requestEntity);
        }
    }

    private bool TryEnsureDirection(
        Entity requestEntity,
        BehaviorStaticRequestDeclaration declaration)
    {
        if (EntityManager.HasComponent<BehaviorGridDisplacementInput>(requestEntity))
        {
            return true;
        }

        if (!EntityManager.HasComponent<MoveDirection>(requestEntity))
        {
            BehaviorRequestTerminalWriter.TrySet(
                EntityManager,
                requestEntity,
                ReadSimulationTick(),
                BehaviorTraceStage.Module,
                BehaviorTraceKind.Failed,
                BehaviorResultClasses.Failed,
                declaration.MissingInputReasonId,
                new FixedString64Bytes("MissingInput:GridDisplacement"),
                moduleId: BehaviorMovePushStaticIds.Module,
                stageId: BehaviorMovePushStaticIds.TraceStage,
                kindId: BehaviorMovePushStaticIds.DeclaredTraceKind,
                label: new FixedString64Bytes("MissingInput"));
            return false;
        }

        EntityManager.AddComponentData(requestEntity, new BehaviorGridDisplacementInput
        {
            Direction = MoveDirectionToInt2(EntityManager.GetComponentData<MoveDirection>(requestEntity).Value)
        });
        return true;
    }

    private static int2 MoveDirectionToInt2(GridDirection direction)
    {
        switch (direction)
        {
            case GridDirection.Right:
                return new int2(1, 0);
            case GridDirection.Left:
                return new int2(-1, 0);
            case GridDirection.Up:
                return new int2(0, 1);
            case GridDirection.Down:
                return new int2(0, -1);
            case GridDirection.UpRight:
                return new int2(1, 1);
            case GridDirection.UpLeft:
                return new int2(-1, 1);
            case GridDirection.DownRight:
                return new int2(1, -1);
            case GridDirection.DownLeft:
                return new int2(-1, -1);
            default:
                return default;
        }
    }

    private int2 ReadDirection(Entity requestEntity)
    {
        return EntityManager.HasComponent<BehaviorGridDisplacementInput>(requestEntity)
            ? EntityManager.GetComponentData<BehaviorGridDisplacementInput>(requestEntity).Direction
            : default;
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

[UpdateInGroup(typeof(BehaviorRequestDeclarationSystemGroup))]
public partial class BehaviorPushRequestDeclarationSystem : SystemBase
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

        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestInput));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (!CanDeclare(requestEntity))
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (!BehaviorGeneratedStaticRequestCatalog.TryGetRequestDeclaration(request.RequestTypeId, out var declaration)
                || !BehaviorMovePushRequestTypes.IsPush(request.RequestTypeId))
            {
                continue;
            }

            var input = EntityManager.GetComponentData<BehaviorPushRequestInput>(requestEntity);
            ApplyDeclaration(requestEntity, request, declaration, tickEvent.SourceId);
            EnsureDirection(requestEntity, input.Direction);
            BehaviorTraceWriter.Append(
                EntityManager,
                requestEntity,
                ReadSimulationTick(),
                BehaviorTraceStage.Module,
                BehaviorTraceKind.Declared,
                detail: declaration.TraceLabel,
                targetEntity: request.Target,
                cell: input.Direction,
                relatedRequestEntity: input.SourceEntity,
                relatedRequestId: input.SourceRequestId,
                moduleId: BehaviorMovePushStaticIds.Module,
                stageId: BehaviorMovePushStaticIds.TraceStage,
                kindId: BehaviorMovePushStaticIds.DeclaredTraceKind,
                label: declaration.TraceLabel);
        }
    }

    private bool CanDeclare(Entity requestEntity)
    {
        return BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity)
            && !EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
            && !EntityManager.HasComponent<BehaviorRequestDeclaration>(requestEntity);
    }

    private void ApplyDeclaration(
        Entity requestEntity,
        BehaviorRequest request,
        BehaviorStaticRequestDeclaration declaration,
        uint sourceId)
    {
        EntityManager.AddComponentData(requestEntity, new BehaviorRequestDeclaration
        {
            RequestTypeId = declaration.RequestTypeId,
            SourceId = sourceId
        });

        if (declaration.ResolverContractId.Value == BehaviorMovePushStaticIds.TargetScopedRigidBodyResolver.Value)
        {
            BehaviorResolverContractWriter.RequireTargetScopedBody<RigidBodyScopeTag>(EntityManager, requestEntity);
        }
    }

    private void EnsureDirection(Entity requestEntity, int2 direction)
    {
        if (EntityManager.HasComponent<BehaviorGridDisplacementInput>(requestEntity))
        {
            return;
        }

        EntityManager.AddComponentData(requestEntity, new BehaviorGridDisplacementInput
        {
            Direction = direction
        });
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

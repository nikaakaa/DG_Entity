using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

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

            if (!BehaviorMovePushRequestTypes.IsMove(request.RequestTypeId))
            {
                continue;
            }

            EnsureDeclaration(requestEntity, request, tickEvent.SourceId);
            EnsureDirection(requestEntity);
            EnsureResolverContract(requestEntity);
            BehaviorTraceWriter.Append(
                EntityManager,
                requestEntity,
                ReadSimulationTick(),
                BehaviorTraceStage.MovePush,
                BehaviorTraceKind.Declared,
                detail: new FixedString64Bytes("Move"),
                targetEntity: request.Target,
                cell: ReadDirection(requestEntity));
        }
    }

    private bool CanDeclare(Entity requestEntity)
    {
        return BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity)
            && !EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
            && !EntityManager.HasComponent<BehaviorRequestDeclaration>(requestEntity);
    }

    private void EnsureDeclaration(Entity requestEntity, BehaviorRequest request, uint sourceId)
    {
        EntityManager.AddComponentData(requestEntity, new BehaviorRequestDeclaration
        {
            RequestTypeId = request.RequestTypeId,
            SourceId = sourceId
        });
    }

    private void EnsureDirection(Entity requestEntity)
    {
        if (EntityManager.HasComponent<BehaviorGridDisplacementInput>(requestEntity)
            || !EntityManager.HasComponent<MoveDirection>(requestEntity))
        {
            return;
        }

        EntityManager.AddComponentData(requestEntity, new BehaviorGridDisplacementInput
        {
            Direction = MoveDirectionToInt2(EntityManager.GetComponentData<MoveDirection>(requestEntity).Value)
        });
    }

    private void EnsureResolverContract(Entity requestEntity)
    {
        if (!EntityManager.HasComponent<BehaviorResolveWithTargetScopedBody>(requestEntity))
        {
            EntityManager.AddComponentData(requestEntity, new BehaviorResolveWithTargetScopedBody());
        }

        if (!EntityManager.HasComponent<BehaviorResolveScope<RigidBodyScopeTag>>(requestEntity))
        {
            EntityManager.AddComponentData(requestEntity, new BehaviorResolveScope<RigidBodyScopeTag>());
        }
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

            if (!BehaviorMovePushRequestTypes.IsPush(request.RequestTypeId))
            {
                continue;
            }

            var input = EntityManager.GetComponentData<BehaviorPushRequestInput>(requestEntity);
            EnsureDeclaration(requestEntity, request, tickEvent.SourceId);
            EnsureDirection(requestEntity, input.Direction);
            EnsureResolverContract(requestEntity);
            BehaviorTraceWriter.Append(
                EntityManager,
                requestEntity,
                ReadSimulationTick(),
                BehaviorTraceStage.MovePush,
                BehaviorTraceKind.Declared,
                detail: new FixedString64Bytes("Push"),
                targetEntity: request.Target,
                cell: input.Direction,
                relatedRequestEntity: input.SourceEntity,
                relatedRequestId: input.SourceRequestId);
        }
    }

    private bool CanDeclare(Entity requestEntity)
    {
        return BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity)
            && !EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
            && !EntityManager.HasComponent<BehaviorRequestDeclaration>(requestEntity);
    }

    private void EnsureDeclaration(Entity requestEntity, BehaviorRequest request, uint sourceId)
    {
        EntityManager.AddComponentData(requestEntity, new BehaviorRequestDeclaration
        {
            RequestTypeId = request.RequestTypeId,
            SourceId = sourceId
        });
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

    private void EnsureResolverContract(Entity requestEntity)
    {
        if (!EntityManager.HasComponent<BehaviorResolveWithTargetScopedBody>(requestEntity))
        {
            EntityManager.AddComponentData(requestEntity, new BehaviorResolveWithTargetScopedBody());
        }

        if (!EntityManager.HasComponent<BehaviorResolveScope<RigidBodyScopeTag>>(requestEntity))
        {
            EntityManager.AddComponentData(requestEntity, new BehaviorResolveScope<RigidBodyScopeTag>());
        }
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

#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Unity.Entities;
using Unity.Mathematics;

public static class MovePushDebugScenario
{
    public const ulong StableIdBase = 2000000UL;
    public const ulong RuntimeId = 404UL;
    public const uint DebugSourceId = 9101;

    public static void SetupEmptyMove(EntityManager entityManager)
    {
        ClearDebugEntities(entityManager);
        var actor = CreateDebugGridEntity(entityManager, new int2(0, 0), 1, MovePushDebugEntityKind.Actor, false);
        CreateRigidBody(entityManager, actor);
    }

    public static void SetupPushBox(EntityManager entityManager)
    {
        ClearDebugEntities(entityManager);
        var actor = CreateDebugGridEntity(entityManager, new int2(0, 0), 1, MovePushDebugEntityKind.Actor, false);
        var box = CreateDebugGridEntity(entityManager, new int2(1, 0), 2, MovePushDebugEntityKind.Box, true);
        CreateRigidBody(entityManager, actor);
        CreateRigidBody(entityManager, box);
    }

    public static void SetupBlocked(EntityManager entityManager)
    {
        ClearDebugEntities(entityManager);
        var actor = CreateDebugGridEntity(entityManager, new int2(0, 0), 1, MovePushDebugEntityKind.Actor, false);
        CreateDebugGridEntity(entityManager, new int2(1, 0), 3, MovePushDebugEntityKind.Blocker, false);
        CreateRigidBody(entityManager, actor);
    }

    public static Entity CreateMoveRightRequest(EntityManager entityManager)
    {
        var actor = FindActor(entityManager);

        if (actor == Entity.Null)
        {
            return Entity.Null;
        }

        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = CreateRequestId(NextRequestSequence(entityManager)),
            Runtime = Entity.Null,
            Owner = Entity.Null,
            Anchor = Entity.Null,
            Actor = actor,
            Target = actor,
            RequestTypeId = BehaviorMovePushRequestTypes.MoveRequest,
            CreatedTick = ReadSimulationTick(entityManager),
            Priority = 1,
            Payload = 0
        });
        entityManager.AddComponentData(request, new MoveDirection { Value = GridDirection.Right });
        return request;
    }

    public static void QueueFullTick(EntityManager entityManager)
    {
        CreateTickDriverRequest(entityManager, TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm | TickPipelineFlags.Commit | TickPipelineFlags.AdvanceSimulation);
    }

    public static void QueuePresentationTick(EntityManager entityManager)
    {
        CreateTickDriverRequest(entityManager, TickPipelineFlags.ActiveGameplay | TickPipelineFlags.AdvanceSimulation);
    }

    public static void QueueCleanup(EntityManager entityManager)
    {
        CreateTickDriverRequest(entityManager, TickPipelineFlags.Cleanup);
    }

    public static Entity FindActor(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(MovePushDebugActorTag));
        return query.IsEmptyIgnoreFilter ? Entity.Null : query.GetSingletonEntity();
    }

    public static Entity FindBox(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(MovePushDebugBoxTag));
        return query.IsEmptyIgnoreFilter ? Entity.Null : query.GetSingletonEntity();
    }

    public static Entity FindBlocker(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(MovePushDebugBlockerTag));
        return query.IsEmptyIgnoreFilter ? Entity.Null : query.GetSingletonEntity();
    }

    public static Entity CreateDebugGridEntity(
        EntityManager entityManager,
        int2 cell,
        ulong localStableId,
        MovePushDebugEntityKind kind,
        bool pushable)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new GridPresenceTag());
        entityManager.AddComponentData(entity, new GridBlockerTag());
        entityManager.AddComponentData(entity, new StableEntityId { Value = StableIdBase + localStableId });
        entityManager.AddComponentData(entity, new BodySourceTag<RigidBodyScopeTag>());
        entityManager.AddComponentData(entity, new BodyDirtyTag<RigidBodyScopeTag>());

        if (pushable)
        {
            entityManager.AddComponentData(entity, new PushableTag());
        }

        switch (kind)
        {
            case MovePushDebugEntityKind.Actor:
                entityManager.AddComponentData(entity, new MovePushDebugActorTag());
                break;
            case MovePushDebugEntityKind.Box:
                entityManager.AddComponentData(entity, new MovePushDebugBoxTag());
                break;
            case MovePushDebugEntityKind.Blocker:
                entityManager.AddComponentData(entity, new MovePushDebugBlockerTag());
                break;
        }

        return entity;
    }

    public static Entity CreateRigidBody(EntityManager entityManager, Entity member)
    {
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(body, new BodyTag());
        entityManager.AddComponentData(body, new BodyTag<RigidBodyScopeTag>());
        var members = entityManager.AddBuffer<BodyMember>(body);
        members.Add(new BodyMember { Member = member });
        entityManager.AddComponentData(member, new BodyMemberOwner<RigidBodyScopeTag>
        {
            Body = body,
            IsAmbiguous = 0
        });
        return body;
    }

    private static void ClearDebugEntities(EntityManager entityManager)
    {
        DestroyDebugBodies(entityManager);
        DestroyQuery(entityManager, typeof(MovePushDebugActorTag));
        DestroyQuery(entityManager, typeof(MovePushDebugBoxTag));
        DestroyQuery(entityManager, typeof(MovePushDebugBlockerTag));
        DestroyDebugRequests(entityManager);
    }

    private static void DestroyDebugBodies(EntityManager entityManager)
    {
        DestroyDebugBodyFor(entityManager, FindActor(entityManager));
        DestroyDebugBodyFor(entityManager, FindBox(entityManager));
        DestroyDebugBodyFor(entityManager, FindBlocker(entityManager));
    }

    private static void DestroyDebugBodyFor(EntityManager entityManager, Entity member)
    {
        if (member == Entity.Null
            || !entityManager.Exists(member)
            || !entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(member))
        {
            return;
        }

        var body = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(member).Body;

        if (body != Entity.Null && entityManager.Exists(body))
        {
            entityManager.DestroyEntity(body);
        }
    }

    private static void DestroyDebugRequests(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest));
        using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var request = entityManager.GetComponentData<BehaviorRequest>(entities[i]);

            if (request.RequestId.RuntimeId.Value == RuntimeId)
            {
                entityManager.DestroyEntity(entities[i]);
            }
        }
    }

    private static void DestroyQuery(EntityManager entityManager, params ComponentType[] componentTypes)
    {
        using var query = entityManager.CreateEntityQuery(componentTypes);
        entityManager.DestroyEntity(query);
    }

    private static uint NextRequestSequence(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest));
        using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
        uint sequence = 1;

        for (int i = 0; i < entities.Length; i++)
        {
            var request = entityManager.GetComponentData<BehaviorRequest>(entities[i]);

            if (request.RequestId.RuntimeId.Value == RuntimeId
                && request.RequestId.LocalSequence >= sequence)
            {
                sequence = request.RequestId.LocalSequence + 1;
            }
        }

        return sequence;
    }

    private static BehaviorRequestId CreateRequestId(uint sequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = RuntimeId },
            LocalSequence = sequence
        };
    }

    private static void CreateTickDriverRequest(EntityManager entityManager, TickPipelineFlags flags)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TickDriverRequest
        {
            Flags = flags,
            SourceId = DebugSourceId
        });
    }

    private static uint ReadSimulationTick(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(SimulationTick));
        return query.IsEmptyIgnoreFilter ? 0 : entityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }
}
#endif

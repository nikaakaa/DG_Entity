using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BehaviorSnakeTendonFollowTests
{
    private World world;
    private EntityManager entityManager;
    private BehaviorSnakeTendonFollowSystem snakeTendonSystem;
    private BehaviorMovementContributionReducerSystem reducerSystem;
    private BehaviorMovementSolveSystem solveSystem;
    private BehaviorMovementPlanBuildSystem planBuildSystem;
    private BehaviorPlanArbitrationSystem arbitrationSystem;
    private BehaviorGridPositionCommitSystem commitSystem;
    private GridSpatialIndexBuildSystem spatialIndexSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorSnakeTendonFollowTests");
        entityManager = world.EntityManager;
        snakeTendonSystem = world.CreateSystemManaged<BehaviorSnakeTendonFollowSystem>();
        reducerSystem = world.CreateSystemManaged<BehaviorMovementContributionReducerSystem>();
        solveSystem = world.CreateSystemManaged<BehaviorMovementSolveSystem>();
        planBuildSystem = world.CreateSystemManaged<BehaviorMovementPlanBuildSystem>();
        arbitrationSystem = world.CreateSystemManaged<BehaviorPlanArbitrationSystem>();
        commitSystem = world.CreateSystemManaged<BehaviorGridPositionCommitSystem>();
        spatialIndexSystem = world.CreateSystemManaged<GridSpatialIndexBuildSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void SnakeTendonFollow_LeaderMoveCreatesFollowerCorrectionToLeaderOldCell()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(-1, 0), 2);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(1);
        CreateSnakeTendonEdge(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        var contribution = entityManager.GetBuffer<BehaviorMovementContribution>(bBody)[0];
        Assert.That(contribution.Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(contribution.SourceKind, Is.EqualTo(BehaviorMovementContributionSourceKind.SnakeTendonFollow));
        Assert.That(contribution.SourceRequestEntity, Is.EqualTo(request));
    }

    [Test]
    public void SnakeTendonFollow_ChainCreatesFollowerCorrections()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(-1, 0), 2);
        var c = CreateGridEntity(new int2(-2, 0), 3);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var cBody = CreateRigidBody(c);
        var request = CreateRequest(2);
        CreateSnakeTendonEdge(a, b);
        CreateSnakeTendonEdge(b, c);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(bBody)[0].Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(cBody)[0].Direction, Is.EqualTo(new int2(1, 0)));
    }

    [Test]
    public void SnakeTendonFollow_FollowerAlreadyAtLeaderOldCellCreatesNoCorrection()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(0, 0), 2);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(3);
        CreateSnakeTendonEdge(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(bBody), Is.False);
    }

    [Test]
    public void SnakeTendonFollow_SeparatedHeadMoveShiftsWholeComponentWithoutInvalidCorrection()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(-2, 0), 2);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(4);
        CreateSnakeTendonEdge(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(aBody)[0].Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(bBody)[0].Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
    }

    [Test]
    public void SnakeTendonFollow_CycleConflictMarksRequestFailed()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(-1, 0), 2);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        var request = CreateRequest(5);
        CreateSnakeTendonEdge(a, b);
        CreateSnakeTendonEdge(b, a);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("SnakeTendonConflictingCorrection"));
    }

    [Test]
    public void SnakeTendonFollow_BudgetExceededMarksRequestFailed()
    {
        var previous = Entity.Null;
        var previousBody = Entity.Null;
        var request = CreateRequest(10);

        for (var i = 0; i < 18; i++)
        {
            var segment = CreateGridEntity(new int2(-i, 0), (ulong)(100 + i));
            var body = CreateRigidBody(segment);

            if (i == 0)
            {
                AddContribution(body, request, new int2(1, 0), 10);
            }
            else
            {
                CreateSnakeTendonEdge(previous, segment);
            }

            previous = segment;
            previousBody = body;
        }

        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("SnakeTendonUnstableWithinBudget"));
        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(previousBody), Is.False);
    }

    [Test]
    public void SnakeTendonFollow_CorrectionEntersMovementReducer()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(-1, 0), 2);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(6);
        CreateSnakeTendonEdge(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();
        reducerSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorMovementReduction>(bBody), Is.True);
        var reduction = entityManager.GetBuffer<BehaviorMovementReduction>(bBody)[0];
        Assert.That(reduction.Status, Is.EqualTo(BehaviorMovementReductionStatus.Resolved));
        Assert.That(reduction.Direction, Is.EqualTo(new int2(1, 0)));
    }

    [Test]
    public void SnakeTendonFollow_ExternalMoveOnMiddleShiftsWholeComponent()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(0, -1), 2);
        var c = CreateGridEntity(new int2(0, -2), 3);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var cBody = CreateRigidBody(c);
        var request = CreateRequest(12);
        CreateSnakeTendonEdge(a, b);
        CreateSnakeTendonEdge(b, c);
        AddContribution(bBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(aBody)[0].Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(bBody)[0].Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(cBody)[0].Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
    }

    [Test]
    public void SnakeTendonFollow_CohesiveMoveDoesNotDuplicateExistingSameDirectionInputs()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(0, -1), 2);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(16);
        CreateSnakeTendonEdge(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);
        AddContribution(bBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(aBody).Length, Is.EqualTo(1));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(bBody).Length, Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
    }

    [Test]
    public void SnakeTendonFollow_SeparatedComponentMovesCohesivelyWithoutInvalidCorrection()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(3, 0), 2);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(13);
        CreateSnakeTendonEdge(a, b);
        AddContribution(bBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(aBody)[0].Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(bBody)[0].Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
    }

    [Test]
    public void SnakeTendonFollow_ExternalMoveCommitShiftsWholeComponentTogether()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(0, -1), 2);
        var c = CreateGridEntity(new int2(0, -2), 3);
        CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        CreateRigidBody(c);
        var request = CreateRequest(14);
        CreateSnakeTendonEdge(a, b);
        CreateSnakeTendonEdge(b, c);
        AddContribution(bBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        snakeTendonSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        planBuildSystem.Update();
        arbitrationSystem.Update();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(1, -1)));
        Assert.That(entityManager.GetComponentData<GridPosition>(c).Value, Is.EqualTo(new int2(1, -2)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
    }

    [Test]
    public void SnakeTendonFollow_ExternalMoveBlockedPreventsPartialCommit()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(0, -1), 2);
        var c = CreateGridEntity(new int2(0, -2), 3);
        CreateGridEntity(new int2(1, -2), 4);
        CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        CreateRigidBody(c);
        var request = CreateRequest(15);
        CreateSnakeTendonEdge(a, b);
        CreateSnakeTendonEdge(b, c);
        AddContribution(bBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        snakeTendonSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        planBuildSystem.Update();
        arbitrationSystem.Update();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(0, -1)));
        Assert.That(entityManager.GetComponentData<GridPosition>(c).Value, Is.EqualTo(new int2(0, -2)));
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceBlocked));
    }

    [Test]
    public void SnakeTendonFollow_DoesNotWriteGridGraphPlanResultOrPresentationFacts()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(-1, 0), 2);
        var aBody = CreateRigidBody(a);
        var request = CreateRequest(7);
        var edge = CreateSnakeTendonEdge(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        var beforeGraphEdges = Count<GraphEdge>();

        snakeTendonSystem.Update();

        Assert.That(Count<GraphEdge>(), Is.EqualTo(beforeGraphEdges));
        Assert.That(entityManager.HasComponent<GraphEdge>(edge), Is.True);
        Assert.That(entityManager.HasComponent<SnakeTendonEdgeTag>(edge), Is.True);
        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(-1, 0)));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
    }

    [Test]
    public void SnakeTendonFollow_CommitMovesChainTogether()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(-1, 0), 2);
        var c = CreateGridEntity(new int2(-2, 0), 3);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        var request = CreateRequest(8);
        CreateSnakeTendonEdge(a, b);
        CreateSnakeTendonEdge(b, c);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        snakeTendonSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        planBuildSystem.Update();
        arbitrationSystem.Update();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(c).Value, Is.EqualTo(new int2(-1, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
    }

    [Test]
    public void SnakeTendonFollow_AdjacentHeadTurnUsesTrailFollowNotCohesiveTranslation()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(-1, 0), 2);
        var c = CreateGridEntity(new int2(-2, 0), 3);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        var request = CreateRequest(18);
        CreateSnakeTendonEdge(a, b);
        CreateSnakeTendonEdge(b, c);
        AddContribution(aBody, request, new int2(0, 1), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        snakeTendonSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        planBuildSystem.Update();
        arbitrationSystem.Update();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(0, 1)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(c).Value, Is.EqualTo(new int2(-1, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
    }

    [Test]
    public void SnakeTendonFollow_CommitAllowsFollowerToTurnIntoLeaderOldCell()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(1, 0), 2);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        var request = CreateRequest(11);
        CreateSnakeTendonEdge(a, b);
        AddContribution(aBody, request, new int2(0, -1), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        snakeTendonSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        planBuildSystem.Update();
        arbitrationSystem.Update();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(0, -1)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
    }

    [Test]
    public void SnakeTendonFollow_BlockedLeaderPreventsFollowerPartialCommit()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(-1, 0), 2);
        CreateGridEntity(new int2(1, 0), 3);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        var request = CreateRequest(9);
        CreateSnakeTendonEdge(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        snakeTendonSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        planBuildSystem.Update();
        arbitrationSystem.Update();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(-1, 0)));
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceBlocked));
    }

    private Entity CreateGridEntity(int2 cell, ulong stableId)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new GridPresenceTag());
        entityManager.AddComponentData(entity, new GridBlockerTag());
        entityManager.AddComponentData(entity, new StableEntityId { Value = stableId });
        return entity;
    }

    private Entity CreateRigidBody(params Entity[] members)
    {
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(body, new BodyTag());
        entityManager.AddComponentData(body, new BodyTag<RigidBodyScopeTag>());
        var buffer = entityManager.AddBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            buffer.Add(new BodyMember { Member = members[i] });
            entityManager.AddComponentData(members[i], new BodyMemberOwner<RigidBodyScopeTag> { Body = body });
        }

        return body;
    }

    private Entity CreateSnakeTendonEdge(Entity leader, Entity follower)
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = leader, B = follower });
        entityManager.AddComponentData(edge, new SnakeTendonEdgeTag());
        return edge;
    }

    private Entity CreateRequest(uint sequence)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = CreateRequestId(sequence),
            Runtime = Entity.Null,
            Owner = Entity.Null,
            Anchor = Entity.Null,
            Actor = Entity.Null,
            Target = Entity.Null,
            RequestTypeId = BehaviorMovePushRequestTypes.MoveRequest,
            CreatedTick = 1,
            Priority = 1
        });
        return request;
    }

    private void AddContribution(Entity body, Entity request, int2 direction, uint tick)
    {
        var behaviorRequest = entityManager.GetComponentData<BehaviorRequest>(request);
        var contributions = entityManager.HasBuffer<BehaviorMovementContribution>(body)
            ? entityManager.GetBuffer<BehaviorMovementContribution>(body)
            : entityManager.AddBuffer<BehaviorMovementContribution>(body);
        contributions.Add(new BehaviorMovementContribution
        {
            RequestId = behaviorRequest.RequestId,
            SourceRequestEntity = request,
            SubjectBody = body,
            Direction = direction,
            Strength = 1,
            SourceKind = BehaviorMovementContributionSourceKind.Request,
            Tick = tick,
            Priority = behaviorRequest.Priority,
            StableSortKey = behaviorRequest.RequestId.Value
        });
    }

    private void BuildGridIndex()
    {
        SetTick(10, TickPipelineFlags.BehaviorVm | TickPipelineFlags.ActiveGameplay);
        spatialIndexSystem.Update();
        SetTick(10, TickPipelineFlags.BehaviorVm);
    }

    private int Count<T>()
        where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private void SetTick(uint value, TickPipelineFlags flags)
    {
        SetSingleton(new SimulationTick { Value = value });
        SetSingleton(new TickPipelineEvent { Flags = flags, SourceId = 1 });
    }

    private void SetSingleton<T>(T value)
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));

        if (query.IsEmptyIgnoreFilter)
        {
            var entity = entityManager.CreateEntity();
            entityManager.AddComponentData(entity, value);
            return;
        }

        entityManager.SetComponentData(query.GetSingletonEntity(), value);
    }

    private static BehaviorRequestId CreateRequestId(uint sequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 405 },
            LocalSequence = sequence
        };
    }
}

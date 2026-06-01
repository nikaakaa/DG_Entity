using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BehaviorSnakeTendonFollowTests
{
    private World world;
    private EntityManager entityManager;
    private BehaviorSnakeTendonFollowSystem snakeTendonSystem;
    private BehaviorSnakeTendonDistanceValidationSystem snakeTendonDistanceSystem;
    private BehaviorMovementContributionReducerSystem reducerSystem;
    private BehaviorMovementSolveSystem solveSystem;
    private BehaviorMovementPlanBuildSystem planBuildSystem;
    private BehaviorPlanArbitrationSystem arbitrationSystem;
    private BehaviorGridPositionCommitSystem commitSystem;
    private GridSpatialIndexBuildSystem spatialIndexSystem;
    private BehaviorMovePushBlockedByPushableSystem blockedByPushableSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorSnakeTendonFollowTests");
        entityManager = world.EntityManager;
        snakeTendonSystem = world.CreateSystemManaged<BehaviorSnakeTendonFollowSystem>();
        snakeTendonDistanceSystem = world.CreateSystemManaged<BehaviorSnakeTendonDistanceValidationSystem>();
        reducerSystem = world.CreateSystemManaged<BehaviorMovementContributionReducerSystem>();
        solveSystem = world.CreateSystemManaged<BehaviorMovementSolveSystem>();
        planBuildSystem = world.CreateSystemManaged<BehaviorMovementPlanBuildSystem>();
        arbitrationSystem = world.CreateSystemManaged<BehaviorPlanArbitrationSystem>();
        commitSystem = world.CreateSystemManaged<BehaviorGridPositionCommitSystem>();
        spatialIndexSystem = world.CreateSystemManaged<GridSpatialIndexBuildSystem>();
        blockedByPushableSystem = world.CreateSystemManaged<BehaviorMovePushBlockedByPushableSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void SnakeLink_ChainMoveAddsTrailContributions()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(-1, 0), 2);
        var c = CreateGridEntity(new int2(-2, 0), 3);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var cBody = CreateRigidBody(c);
        var request = CreateRequest(1);
        CreateSnakeLink(a, b);
        CreateSnakeLink(b, c);
        AddContribution(aBody, request, new int2(0, 1), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        Assert.That(GetContribution(bBody, 0).Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(GetContribution(cBody, 0).Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(GetContribution(bBody, 0).SourceKind, Is.EqualTo(BehaviorMovementContributionSourceKind.SnakeTendonFollow));
        Assert.That(GetContribution(cBody, 0).SourceRequestEntity, Is.EqualTo(request));
    }

    [Test]
    public void SnakeLink_ChainTurnCommitsTrailFollow()
    {
        var a = CreateGridEntity(new int2(0, 0), 11);
        var b = CreateGridEntity(new int2(-1, 0), 12);
        var c = CreateGridEntity(new int2(-2, 0), 13);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        var request = CreateRequest(11);
        CreateSnakeLink(a, b);
        CreateSnakeLink(b, c);
        AddContribution(aBody, request, new int2(0, 1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 1));
        AssertCell(b, new int2(0, 0));
        AssertCell(c, new int2(-1, 0));
        AssertSucceeded(request);
    }

    [Test]
    public void SnakeLink_MiddleSidePushMovesChainAsOneBar()
    {
        var a = CreateGridEntity(new int2(0, 0), 21);
        var b = CreateGridEntity(new int2(0, -1), 22);
        var c = CreateGridEntity(new int2(0, -2), 23);
        CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        CreateRigidBody(c);
        var request = CreateRequest(21, BehaviorMovePushRequestTypes.PushRequest);
        CreateSnakeLink(a, b);
        CreateSnakeLink(b, c);
        AddContribution(bBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(1, 0));
        AssertCell(b, new int2(1, -1));
        AssertCell(c, new int2(1, -2));
        AssertSucceeded(request);
    }

    [Test]
    public void SnakeLink_EndPushUsesTrailFollow()
    {
        var a = CreateGridEntity(new int2(0, 0), 131);
        var b = CreateGridEntity(new int2(-1, 0), 132);
        var c = CreateGridEntity(new int2(-2, 0), 133);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        var request = CreateRequest(131, BehaviorMovePushRequestTypes.PushRequest);
        CreateSnakeLink(a, b);
        CreateSnakeLink(b, c);
        AddContribution(aBody, request, new int2(0, 1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 1));
        AssertCell(b, new int2(0, 0));
        AssertCell(c, new int2(-1, 0));
        AssertSucceeded(request);
    }

    [Test]
    public void SnakeLink_BranchMovesOneTrailPathAndCarriesSideBranch()
    {
        var a = CreateGridEntity(new int2(-1, 0), 31);
        var b = CreateGridEntity(new int2(0, 0), 32);
        var c = CreateGridEntity(new int2(1, 0), 33);
        var d = CreateGridEntity(new int2(0, -1), 34);
        var e = CreateGridEntity(new int2(1, -1), 35);
        var f = CreateGridEntity(new int2(1, -2), 36);
        CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        CreateRigidBody(e);
        CreateRigidBody(f);
        var request = CreateRequest(31);
        CreateSnakeLink(a, b);
        CreateSnakeLink(b, c);
        CreateSnakeLink(b, d);
        CreateSnakeLink(d, e);
        CreateSnakeLink(e, f);
        AddContribution(bBody, request, new int2(-1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(-2, 0));
        AssertCell(b, new int2(-1, 0));
        AssertCell(c, new int2(0, 0));
        AssertCell(d, new int2(-1, -1));
        AssertCell(e, new int2(0, -1));
        AssertCell(f, new int2(1, -1));
        AssertSucceeded(request);
    }

    [Test]
    public void SnakeLink_BentTrailFallsBackToCarryWhenTargetCellReserved()
    {
        var a = CreateGridEntity(new int2(4, 4), 141);
        var b = CreateGridEntity(new int2(4, 3), 142);
        var c = CreateGridEntity(new int2(3, 3), 143);
        var d = CreateGridEntity(new int2(3, 2), 144);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        var request = CreateRequest(141);
        CreateSnakeLink(a, b);
        CreateSnakeLink(c, b);
        CreateSnakeLink(c, d);
        AddContribution(aBody, request, new int2(0, -1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(4, 3));
        AssertCell(b, new int2(4, 2));
        AssertCell(c, new int2(3, 2));
        AssertCell(d, new int2(3, 1));
        AssertNoDuplicateCells(a, b, c, d);
        AssertSucceeded(request);
    }

    [Test]
    public void SnakeLink_CycleFailsInsteadOfRigidTranslation()
    {
        var a = CreateGridEntity(new int2(0, 1), 41);
        var b = CreateGridEntity(new int2(1, 1), 42);
        var c = CreateGridEntity(new int2(1, 0), 43);
        var d = CreateGridEntity(new int2(0, 0), 44);
        CreateRigidBody(a);
        CreateRigidBody(b);
        var cBody = CreateRigidBody(c);
        CreateRigidBody(d);
        var request = CreateRequest(41);
        CreateSnakeLink(a, b);
        CreateSnakeLink(b, c);
        CreateSnakeLink(c, d);
        CreateSnakeLink(d, a);
        AddContribution(cBody, request, new int2(0, 1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 1));
        AssertCell(b, new int2(1, 1));
        AssertCell(c, new int2(1, 0));
        AssertCell(d, new int2(0, 0));
        AssertTerminal(request, BehaviorResultClasses.Failed, "SnakeTendonInvalidCorrection");
    }

    [Test]
    public void SnakeLink_RigidBodyEndpointMovesWholeBodyAndLinkedBody()
    {
        var a = CreateGridEntity(new int2(0, 0), 51);
        var carrier = CreateGridEntity(new int2(0, 1), 52);
        var b = CreateGridEntity(new int2(-1, 0), 53);
        var compositeBody = CreateRigidBody(a, carrier);
        CreateRigidBody(b);
        var request = CreateRequest(51);
        CreateSnakeLink(a, b);
        AddContribution(compositeBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(1, 0));
        AssertCell(carrier, new int2(1, 1));
        AssertCell(b, new int2(0, 0));
        AssertSucceeded(request);
    }

    [Test]
    public void SnakeLink_SameBodyEdgeIgnored()
    {
        var a = CreateGridEntity(new int2(0, 0), 61);
        var b = CreateGridEntity(new int2(0, 1), 62);
        var body = CreateRigidBody(a, b);
        var request = CreateRequest(61);
        CreateSnakeLink(a, b);
        AddContribution(body, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(body).Length, Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
    }

    [Test]
    public void SnakeLink_MultipleRootsDifferentDirectionsConflict()
    {
        var a = CreateGridEntity(new int2(0, 0), 71);
        var b = CreateGridEntity(new int2(-1, 0), 72);
        var c = CreateGridEntity(new int2(-2, 0), 73);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        var cBody = CreateRigidBody(c);
        var requestA = CreateRequest(71);
        var requestC = CreateRequest(72);
        CreateSnakeLink(a, b);
        CreateSnakeLink(b, c);
        AddContribution(aBody, requestA, new int2(1, 0), 10);
        AddContribution(cBody, requestC, new int2(0, 1), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        AssertTerminal(requestA, BehaviorResultClasses.Failed, "SnakeTendonConflictingCorrection");
        AssertTerminal(requestC, BehaviorResultClasses.Failed, "SnakeTendonConflictingCorrection");
    }

    [Test]
    public void SnakeLink_SameRequestSameDirectionDoesNotDuplicateContribution()
    {
        var a = CreateGridEntity(new int2(0, 0), 81);
        var b = CreateGridEntity(new int2(-1, 0), 82);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(81);
        CreateSnakeLink(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);
        AddContribution(bBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        snakeTendonSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(aBody).Length, Is.EqualTo(1));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(bBody).Length, Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
    }

    [Test]
    public void SnakeLink_SeparatedEdgeTouchedByMoveFails()
    {
        var a = CreateGridEntity(new int2(0, 0), 91);
        var b = CreateGridEntity(new int2(3, 0), 92);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        var request = CreateRequest(91);
        CreateSnakeLink(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 0));
        AssertCell(b, new int2(3, 0));
        AssertTerminal(request, BehaviorResultClasses.Failed, "SnakeTendonInvalidCorrection");
    }

    [Test]
    public void SnakeLink_WallBlockerPreventsPartialCommit()
    {
        var a = CreateGridEntity(new int2(0, 0), 101);
        var b = CreateGridEntity(new int2(-1, 0), 102);
        CreateGridEntity(new int2(1, 0), 103);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        var request = CreateRequest(101);
        CreateSnakeLink(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 0));
        AssertCell(b, new int2(-1, 0));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
    }

    [Test]
    public void SnakeLink_PushableBlockerCreatesPushRequestWithoutPartialCommit()
    {
        var a = CreateGridEntity(new int2(0, 0), 111);
        var b = CreateGridEntity(new int2(-1, 0), 112);
        var box = CreateGridEntity(new int2(1, 0), 113);
        entityManager.AddComponentData(box, new PushableTag());
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(box);
        var request = CreateRequest(111, BehaviorMovePushRequestTypes.PushRequest);
        CreateSnakeLink(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10, runDownstream: true, commit: false);

        AssertCell(a, new int2(0, 0));
        AssertCell(b, new int2(-1, 0));
        AssertCell(box, new int2(1, 0));
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(Count<BehaviorPushRequestInput>(), Is.EqualTo(1));
    }

    [Test]
    public void SnakeLink_DoesNotWriteGridGraphPlanResultOrPresentationFacts()
    {
        var a = CreateGridEntity(new int2(0, 0), 121);
        var b = CreateGridEntity(new int2(-1, 0), 122);
        var aBody = CreateRigidBody(a);
        var request = CreateRequest(121);
        var edge = CreateSnakeLink(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        var beforeGraphEdges = Count<GraphEdge>();

        snakeTendonSystem.Update();

        Assert.That(Count<GraphEdge>(), Is.EqualTo(beforeGraphEdges));
        Assert.That(entityManager.HasComponent<GraphEdge>(edge), Is.True);
        Assert.That(entityManager.HasComponent<SnakeTendonEdgeTag>(edge), Is.True);
        AssertCell(a, new int2(0, 0));
        AssertCell(b, new int2(-1, 0));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
    }

    private void RunMovementPipeline(uint tick, bool runDownstream = false, bool commit = true)
    {
        SetTick(tick, TickPipelineFlags.BehaviorVm);
        BuildGridIndex(tick);
        snakeTendonSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        snakeTendonDistanceSystem.Update();
        planBuildSystem.Update();

        if (runDownstream)
        {
            blockedByPushableSystem.Update();
        }

        arbitrationSystem.Update();

        if (commit)
        {
            SetTick(tick, TickPipelineFlags.Commit);
            commitSystem.Update();
        }
    }

    private BehaviorMovementContribution GetContribution(Entity body, int index)
    {
        return entityManager.GetBuffer<BehaviorMovementContribution>(body)[index];
    }

    private void AssertCell(Entity entity, int2 expected)
    {
        Assert.That(entityManager.GetComponentData<GridPosition>(entity).Value, Is.EqualTo(expected));
    }

    private void AssertSucceeded(Entity request)
    {
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
    }

    private void AssertNoDuplicateCells(params Entity[] entities)
    {
        for (int i = 0; i < entities.Length; i++)
        {
            var left = entityManager.GetComponentData<GridPosition>(entities[i]).Value;

            for (int j = i + 1; j < entities.Length; j++)
            {
                var right = entityManager.GetComponentData<GridPosition>(entities[j]).Value;
                Assert.That(right, Is.Not.EqualTo(left));
            }
        }
    }

    private void AssertTerminal(Entity request, BehaviorResultClassId resultClass, string detail)
    {
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(resultClass));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo(detail));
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
        }

        for (int i = 0; i < members.Length; i++)
        {
            entityManager.AddComponentData(members[i], new BodyMemberOwner<RigidBodyScopeTag> { Body = body });
        }

        return body;
    }

    private Entity CreateSnakeLink(Entity endpointA, Entity endpointB)
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = endpointA, B = endpointB });
        entityManager.AddComponentData(edge, new SnakeTendonEdgeTag());
        return edge;
    }

    private Entity CreateRequest(uint sequence)
    {
        return CreateRequest(sequence, new BehaviorRequestTypeId { Value = 1001 });
    }

    private Entity CreateRequest(uint sequence, BehaviorRequestTypeId requestTypeId)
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
            RequestTypeId = requestTypeId,
            CreatedTick = 1,
            Priority = 1
        });
        return request;
    }

    private void AddContribution(Entity body, Entity request, int2 direction, uint tick)
    {
        AddContribution(body, request, direction, tick, BehaviorMovementContributionLinkMode.DrivesLinkedMovement);
    }

    private void AddContribution(
        Entity body,
        Entity request,
        int2 direction,
        uint tick,
        BehaviorMovementContributionLinkMode linkMode)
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
            LinkMode = linkMode,
            Tick = tick,
            Priority = behaviorRequest.Priority,
            StableSortKey = behaviorRequest.RequestId.Value
        });
    }

    private void BuildGridIndex(uint tick)
    {
        SetTick(tick, TickPipelineFlags.BehaviorVm | TickPipelineFlags.ActiveGameplay);
        spatialIndexSystem.Update();
        SetTick(tick, TickPipelineFlags.BehaviorVm);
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

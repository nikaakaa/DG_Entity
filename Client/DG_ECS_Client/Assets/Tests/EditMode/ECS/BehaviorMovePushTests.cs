using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BehaviorMovePushTests
{
    private World world;
    private EntityManager entityManager;
    private GridSpatialIndexBuildSystem gridSpatialIndexSystem;
    private RigidBodyMemberOwnerIndexSystem rigidBodyOwnerIndexSystem;
    private BehaviorRequestReadyTickGateSystem readyTickGateSystem;
    private BehaviorMoveRequestDeclarationSystem moveDeclarationSystem;
    private BehaviorPushRequestDeclarationSystem pushDeclarationSystem;
    private BehaviorResolverDeclarationCountResetSystem declarationCountResetSystem;
    private TargetScopedBodyStrategyDeclarationSystem targetStrategyDeclarationSystem;
    private RigidBodyScopeDeclarationSystem rigidScopeDeclarationSystem;
    private BehaviorPropagationResolverSystem resolverValidationSystem;
    private RigidTargetScopedBodyResolverSystem rigidResolverSystem;
    private BehaviorClaimCandidateSystem claimCandidateSystem;
    private BehaviorClaimArbitrationSystem claimArbitrationSystem;
    private BehaviorRigidBodyGridDisplacementResolveSystem consequenceSystem;
    private BehaviorPlanArbitrationSystem planArbitrationSystem;
    private BehaviorGridPositionCommitSystem commitSystem;
    private BehaviorRequestResultLifecycleSystem lifecycleSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorMovePushTests");
        entityManager = world.EntityManager;
        gridSpatialIndexSystem = world.CreateSystemManaged<GridSpatialIndexBuildSystem>();
        rigidBodyOwnerIndexSystem = world.CreateSystemManaged<RigidBodyMemberOwnerIndexSystem>();
        readyTickGateSystem = world.CreateSystemManaged<BehaviorRequestReadyTickGateSystem>();
        moveDeclarationSystem = world.CreateSystemManaged<BehaviorMoveRequestDeclarationSystem>();
        pushDeclarationSystem = world.CreateSystemManaged<BehaviorPushRequestDeclarationSystem>();
        declarationCountResetSystem = world.CreateSystemManaged<BehaviorResolverDeclarationCountResetSystem>();
        targetStrategyDeclarationSystem = world.CreateSystemManaged<TargetScopedBodyStrategyDeclarationSystem>();
        rigidScopeDeclarationSystem = world.CreateSystemManaged<RigidBodyScopeDeclarationSystem>();
        resolverValidationSystem = world.CreateSystemManaged<BehaviorPropagationResolverSystem>();
        rigidResolverSystem = world.CreateSystemManaged<RigidTargetScopedBodyResolverSystem>();
        claimCandidateSystem = world.CreateSystemManaged<BehaviorClaimCandidateSystem>();
        claimArbitrationSystem = world.CreateSystemManaged<BehaviorClaimArbitrationSystem>();
        consequenceSystem = world.CreateSystemManaged<BehaviorRigidBodyGridDisplacementResolveSystem>();
        planArbitrationSystem = world.CreateSystemManaged<BehaviorPlanArbitrationSystem>();
        commitSystem = world.CreateSystemManaged<BehaviorGridPositionCommitSystem>();
        lifecycleSystem = world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void MovePushRequestDataUsesStableTypesAndExplicitPushMetadata()
    {
        var box = CreateGridEntity(new int2(2, 2), 9, pushable: true);
        var push = CreatePushRequest(14, box, new int2(0, 1), readyTick: 80);

        var request = entityManager.GetComponentData<BehaviorRequest>(push);
        var input = entityManager.GetComponentData<BehaviorPushRequestInput>(push);

        Assert.That(BehaviorMovePushRequestTypes.IsMove(BehaviorMovePushRequestTypes.MoveRequest), Is.True);
        Assert.That(BehaviorMovePushRequestTypes.IsPush(BehaviorMovePushRequestTypes.PushRequest), Is.True);
        Assert.That(BehaviorMovePushRequestTypes.IsMoveOrPush(request.RequestTypeId), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorRequestReadyTick>(push).ReadyTick, Is.EqualTo(80));
        Assert.That(input.Direction, Is.EqualTo(new int2(0, 1)));
        Assert.That(input.SourceRequestId.LocalSequence, Is.EqualTo(914));
        Assert.That(input.SourceEntity, Is.EqualTo(Entity.Null));
        Assert.That(input.CausalityTick, Is.EqualTo(79));
        Assert.That(input.CausalityId, Is.EqualTo(14));
    }

    [Test]
    public void ReadyTickGateRequiresBehaviorVmAndDoesNotReopenTerminalRequest()
    {
        var box = CreateGridEntity(new int2(1, 0), 29, pushable: true);
        CreateRigidBody(box);
        var push = CreatePushRequest(15, box, new int2(1, 0), readyTick: 91);

        SetTick(90, TickPipelineFlags.ActiveGameplay);
        readyTickGateSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(push), Is.False);

        SetTick(90, TickPipelineFlags.BehaviorVm);
        readyTickGateSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(push), Is.True);

        entityManager.AddComponentData(push, new BehaviorRequestTerminal
        {
            ResultKind = BehaviorResultKind.Blocked,
            Reason = BehaviorRequestTerminalReason.ConsequenceBlocked,
            Detail = new FixedString64Bytes("AlreadyTerminal"),
            ResultEmitted = 0,
            TerminalTick = 90
        });
        SetTick(91, TickPipelineFlags.BehaviorVm);
        readyTickGateSystem.Update();
        pushDeclarationSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorRequestDeclaration>(push), Is.False);
    }

    [Test]
    public void CommitDoesNotConsumeReadyTickCausalityOrDedupeData()
    {
        var actor = CreateGridEntity(new int2(0, 0), 30);
        var box = CreateGridEntity(new int2(1, 0), 31, pushable: true);
        CreateRigidBody(actor);
        CreateRigidBody(box);
        CreateMoveRequest(16, actor, GridDirection.Right);
        SetTick(100, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        RunBehaviorVmThroughPlan();
        var push = FindPushRequestByTarget(box);

        SetTick(101, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        RunBehaviorVmThroughPlan();
        SetTick(101, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(2, 0)));
        Assert.That(entityManager.HasComponent<BehaviorRequestReadyTick>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorPushRequestInput>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorPushRequestDedupeKey>(push), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorPushCausalitySample>(push), Is.True);
        Assert.That(entityManager.GetBuffer<BehaviorPushCausalitySample>(push).Length, Is.EqualTo(1));
    }

    [Test]
    public void MoveIntoEmptyCellCreatesPlanAndCommitMovesActor()
    {
        var actor = CreateGridEntity(new int2(0, 0), 10);
        CreateRigidBody(actor);
        var request = CreateMoveRequest(1, actor, GridDirection.Right);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();

        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.True);
        Assert.That(entityManager.GetBuffer<BehaviorGridDisplacementEffect>(request)[0].ToCell, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetBuffer<BehaviorPlanConflictKey>(request).Length, Is.EqualTo(3));

        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultKind, Is.EqualTo(BehaviorResultKind.Succeeded));
    }

    [Test]
    public void MoveIntoNonPushableBlockerIsBlocked()
    {
        var actor = CreateGridEntity(new int2(0, 0), 11);
        var blocker = CreateGridEntity(new int2(1, 0), 12);
        CreateRigidBody(actor);
        var request = CreateMoveRequest(2, actor, GridDirection.Right);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultKind, Is.EqualTo(BehaviorResultKind.Blocked));
        Assert.That(terminal.Reason, Is.EqualTo(BehaviorRequestTerminalReason.ConsequenceBlocked));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.GetComponentData<GridPosition>(blocker).Value, Is.EqualTo(new int2(1, 0)));
    }

    [Test]
    public void MoveIntoPushableBlockerCreatesReadyPushWithoutDownstreamPlan()
    {
        var actor = CreateGridEntity(new int2(0, 0), 13);
        var box = CreateGridEntity(new int2(1, 0), 14, pushable: true);
        CreateRigidBody(actor);
        CreateRigidBody(box);
        var request = CreateMoveRequest(3, actor, GridDirection.Right);
        SetTick(20, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        var push = GetSinglePushRequestEntity();
        Assert.That(terminal.ResultKind, Is.EqualTo(BehaviorResultKind.Succeeded));
        Assert.That(terminal.Reason, Is.EqualTo(BehaviorRequestTerminalReason.PushRequestCreated));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.GetComponentData<BehaviorRequest>(push).Target, Is.EqualTo(box));
        Assert.That(entityManager.GetComponentData<BehaviorRequestReadyTick>(push).ReadyTick, Is.EqualTo(21));
        Assert.That(entityManager.GetComponentData<BehaviorPushRequestInput>(push).Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorPushRequestInput>(push).SourceEntity, Is.EqualTo(request));
        Assert.That(entityManager.HasComponent<BehaviorPushRequestDedupeKey>(push), Is.True);
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));
    }

    [Test]
    public void FuturePushWaitsUntilReadyTickAndThenPassesGate()
    {
        var box = CreateGridEntity(new int2(1, 0), 15, pushable: true);
        CreateRigidBody(box);
        var push = CreatePushRequest(4, box, new int2(1, 0), readyTick: 6);
        SetTick(5, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        readyTickGateSystem.Update();
        moveDeclarationSystem.Update();
        pushDeclarationSystem.Update();
        declarationCountResetSystem.Update();
        targetStrategyDeclarationSystem.Update();
        rigidScopeDeclarationSystem.Update();
        resolverValidationSystem.Update();
        rigidResolverSystem.Update();
        claimCandidateSystem.Update();
        claimArbitrationSystem.Update();
        consequenceSystem.Update();
        planArbitrationSystem.Update();
        SetTick(5, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorRequestDeclaration>(push), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorResolveResult>(push), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorClaimCandidate>(push), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(push), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(push), Is.False);
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));

        SetTick(6, TickPipelineFlags.BehaviorVm);
        readyTickGateSystem.Update();
        pushDeclarationSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(push), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestDeclaration>(push), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorGridDisplacementInput>(push).Direction, Is.EqualTo(new int2(1, 0)));
    }

    [Test]
    public void ReadyPushRunsThroughPipelineAndCommitsItsOwnMove()
    {
        var box = CreateGridEntity(new int2(1, 0), 16, pushable: true);
        CreateRigidBody(box);
        var push = CreatePushRequest(5, box, new int2(1, 0), readyTick: 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorResolveResult>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorClaimArbitrated>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorConsequencePlanArbitrated>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(push), Is.True);
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(2, 0)));
    }

    [Test]
    public void PushIntoNonPushableBlockerIsBlocked()
    {
        var box = CreateGridEntity(new int2(1, 0), 17, pushable: true);
        var blocker = CreateGridEntity(new int2(2, 0), 18);
        CreateRigidBody(box);
        var push = CreatePushRequest(6, box, new int2(1, 0), readyTick: 12);
        SetTick(12, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(push);
        Assert.That(terminal.ResultKind, Is.EqualTo(BehaviorResultKind.Blocked));
        Assert.That(terminal.Reason, Is.EqualTo(BehaviorRequestTerminalReason.ConsequenceBlocked));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(blocker).Value, Is.EqualTo(new int2(2, 0)));
    }

    [Test]
    public void PushIntoPushableBlockerCreatesNextReadyPush()
    {
        var box = CreateGridEntity(new int2(1, 0), 19, pushable: true);
        var next = CreateGridEntity(new int2(2, 0), 20, pushable: true);
        CreateRigidBody(box);
        CreateRigidBody(next);
        var push = CreatePushRequest(7, box, new int2(1, 0), readyTick: 30);
        SetTick(30, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(push);
        var nextPush = FindPushRequestByTarget(next);
        Assert.That(terminal.ResultKind, Is.EqualTo(BehaviorResultKind.Succeeded));
        Assert.That(terminal.Reason, Is.EqualTo(BehaviorRequestTerminalReason.PushRequestCreated));
        Assert.That(nextPush, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<BehaviorRequestReadyTick>(nextPush).ReadyTick, Is.EqualTo(31));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(push), Is.False);
    }

    [Test]
    public void DownstreamPushUsesCurrentReadyTickFacts()
    {
        var box = CreateGridEntity(new int2(1, 0), 21, pushable: true);
        CreateRigidBody(box);
        var push = CreatePushRequest(8, box, new int2(1, 0), readyTick: 40);
        SetTick(39, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        readyTickGateSystem.Update();
        entityManager.SetComponentData(box, new GridPosition { Value = new int2(3, 0) });
        SetTick(40, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();
        SetTick(40, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(4, 0)));
        Assert.That(entityManager.GetBuffer<BehaviorGridDisplacementEffect>(push)[0].FromCell, Is.EqualTo(new int2(3, 0)));
    }

    [Test]
    public void DownstreamBlockedDoesNotRollbackUpstreamPushCreatedSuccess()
    {
        var actor = CreateGridEntity(new int2(0, 0), 22);
        var box = CreateGridEntity(new int2(1, 0), 23, pushable: true);
        var blocker = CreateGridEntity(new int2(2, 0), 24);
        CreateRigidBody(actor);
        CreateRigidBody(box);
        var move = CreateMoveRequest(9, actor, GridDirection.Right);
        SetTick(50, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        RunBehaviorVmThroughPlan();
        lifecycleSystem.Update();
        var push = FindPushRequestByTarget(box);

        SetTick(51, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        RunBehaviorVmThroughPlan();

        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(move).ResultKind, Is.EqualTo(BehaviorResultKind.Succeeded));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(move).Reason, Is.EqualTo(BehaviorRequestTerminalReason.PushRequestCreated));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(push).ResultKind, Is.EqualTo(BehaviorResultKind.Blocked));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(blocker).Value, Is.EqualTo(new int2(2, 0)));
    }

    [Test]
    public void EquivalentDownstreamPushRequestsAreDeduplicatedButOpposingDirectionsAreNotCancelled()
    {
        var box = CreateGridEntity(new int2(1, 0), 25, pushable: true);
        var leftActor = CreateGridEntity(new int2(0, 0), 26);
        var rightActor = CreateGridEntity(new int2(2, 0), 27);
        CreateRigidBody(box);
        CreateRigidBody(leftActor);
        CreateRigidBody(rightActor);
        var first = CreateMoveRequest(10, leftActor, GridDirection.Right);
        var duplicate = CreateMoveRequest(11, leftActor, GridDirection.Right);
        var opposing = CreateMoveRequest(12, rightActor, GridDirection.Left);
        SetTick(60, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        AddAcceptedIntent(first, leftActor);
        AddAcceptedIntent(duplicate, leftActor);
        AddAcceptedIntent(opposing, rightActor);
        AddResolvedBody(first, leftActor);
        AddResolvedBody(duplicate, leftActor);
        AddResolvedBody(opposing, rightActor);
        entityManager.AddComponentData(first, new BehaviorGridDisplacementInput { Direction = new int2(1, 0) });
        entityManager.AddComponentData(duplicate, new BehaviorGridDisplacementInput { Direction = new int2(1, 0) });
        entityManager.AddComponentData(opposing, new BehaviorGridDisplacementInput { Direction = new int2(-1, 0) });

        consequenceSystem.Update();

        Assert.That(CountPushRequestsForTarget(box, new int2(1, 0)), Is.EqualTo(1));
        Assert.That(CountPushRequestsForTarget(box, new int2(-1, 0)), Is.EqualTo(1));
        Assert.That(entityManager.GetBuffer<BehaviorPushCausalitySample>(FindPushRequestByTargetAndDirection(box, new int2(1, 0))).Length, Is.EqualTo(2));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(first).Reason, Is.EqualTo(BehaviorRequestTerminalReason.PushRequestCreated));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(duplicate).Reason, Is.EqualTo(BehaviorRequestTerminalReason.PushRequestCreated));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(opposing).Reason, Is.EqualTo(BehaviorRequestTerminalReason.PushRequestCreated));
    }

    [Test]
    public void GateAndConsequenceDoNotWriteAuthorityFacts()
    {
        var box = CreateGridEntity(new int2(1, 0), 28, pushable: true);
        var parent = entityManager.CreateEntity();
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(box, new TreeChild { Parent = parent, NextSibling = Entity.Null });
        entityManager.AddComponentData(edge, new GraphEdge { A = box, B = parent });
        CreateRigidBody(box);
        var push = CreatePushRequest(13, box, new int2(1, 0), readyTick: 70);
        SetTick(69, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        readyTickGateSystem.Update();
        SetTick(70, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        RunBehaviorVmThroughPlan();

        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<TreeChild>(box).Parent, Is.EqualTo(parent));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(box));
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(push), Is.False);

        SetTick(70, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(2, 0)));
    }

    private void RunBehaviorVmThroughPlan()
    {
        readyTickGateSystem.Update();
        moveDeclarationSystem.Update();
        pushDeclarationSystem.Update();
        declarationCountResetSystem.Update();
        targetStrategyDeclarationSystem.Update();
        rigidScopeDeclarationSystem.Update();
        resolverValidationSystem.Update();
        rigidResolverSystem.Update();
        claimCandidateSystem.Update();
        claimArbitrationSystem.Update();
        consequenceSystem.Update();
        planArbitrationSystem.Update();
    }

    private Entity CreateMoveRequest(uint sequence, Entity target, GridDirection direction)
    {
        var request = CreateRequest(sequence, target, BehaviorMovePushRequestTypes.MoveRequest);
        entityManager.AddComponentData(request, new MoveDirection { Value = direction });
        return request;
    }

    private Entity CreatePushRequest(uint sequence, Entity target, int2 direction, uint readyTick)
    {
        var request = CreateRequest(sequence, target, BehaviorMovePushRequestTypes.PushRequest);
        entityManager.AddComponentData(request, new BehaviorRequestReadyTick { ReadyTick = readyTick });
        entityManager.AddComponentData(request, new BehaviorPushRequestInput
        {
            Direction = direction,
            SourceRequestId = CreateRequestId(900 + sequence),
            SourceEntity = Entity.Null,
            CausalityTick = readyTick - 1,
            CausalityId = sequence
        });
        return request;
    }

    private Entity CreateRequest(uint sequence, Entity target, BehaviorRequestTypeId typeId)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = CreateRequestId(sequence),
            Runtime = Entity.Null,
            Owner = Entity.Null,
            Anchor = Entity.Null,
            Actor = target,
            Target = target,
            RequestTypeId = typeId,
            CreatedTick = 1,
            Priority = 1,
            Payload = 0
        });
        return request;
    }

    private Entity CreateGridEntity(int2 cell, ulong stableId, bool pushable = false)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new GridPresenceTag());
        entityManager.AddComponentData(entity, new GridBlockerTag());
        entityManager.AddComponentData(entity, new StableEntityId { Value = stableId });

        if (pushable)
        {
            entityManager.AddComponentData(entity, new PushableTag());
        }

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

        return body;
    }

    private void BuildSpatialAndBodyIndexes()
    {
        var tickEvent = entityManager.HasComponent<TickPipelineEvent>(GetSingletonEntity<TickPipelineEvent>())
            ? entityManager.GetComponentData<TickPipelineEvent>(GetSingletonEntity<TickPipelineEvent>())
            : new TickPipelineEvent { SourceId = 1 };
        tickEvent.Flags |= TickPipelineFlags.ActiveGameplay;
        SetSingleton(tickEvent);
        gridSpatialIndexSystem.Update();
        rigidBodyOwnerIndexSystem.Update();
    }

    private void AddResolvedBody(Entity request, Entity member)
    {
        var body = FindRigidBody(member);
        var bodies = entityManager.HasBuffer<BehaviorResolvedBody>(request)
            ? entityManager.GetBuffer<BehaviorResolvedBody>(request)
            : entityManager.AddBuffer<BehaviorResolvedBody>(request);
        bodies.Add(new BehaviorResolvedBody { Body = body });
        var members = entityManager.HasBuffer<BehaviorResolvedMember>(request)
            ? entityManager.GetBuffer<BehaviorResolvedMember>(request)
            : entityManager.AddBuffer<BehaviorResolvedMember>(request);
        members.Add(new BehaviorResolvedMember { Body = body, Member = member });
    }

    private void AddAcceptedIntent(Entity request, Entity bodyMember)
    {
        var body = FindRigidBody(bodyMember);
        var behaviorRequest = entityManager.GetComponentData<BehaviorRequest>(request);
        var accepted = entityManager.HasBuffer<BehaviorAcceptedClaimIntent>(request)
            ? entityManager.GetBuffer<BehaviorAcceptedClaimIntent>(request)
            : entityManager.AddBuffer<BehaviorAcceptedClaimIntent>(request);
        accepted.Add(new BehaviorAcceptedClaimIntent
        {
            RequestId = behaviorRequest.RequestId,
            ResourceKind = BehaviorClaimResourceKind.MotionSlot,
            ResourceEntity = body,
            ResourceCell = default,
            Priority = behaviorRequest.Priority,
            CreatedTick = behaviorRequest.CreatedTick,
            StableSortKey = entityManager.GetComponentData<StableEntityId>(bodyMember).Value,
            ArbitrationTick = 60
        });
    }

    private Entity FindRigidBody(Entity member)
    {
        if (entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(member))
        {
            return entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(member).Body;
        }

        using var query = entityManager.CreateEntityQuery(typeof(BodyTag<RigidBodyScopeTag>), typeof(BodyMember));
        using var bodies = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < bodies.Length; i++)
        {
            var members = entityManager.GetBuffer<BodyMember>(bodies[i]);

            for (int j = 0; j < members.Length; j++)
            {
                if (members[j].Member == member)
                {
                    return bodies[i];
                }
            }
        }

        return Entity.Null;
    }

    private Entity GetSinglePushRequestEntity()
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestInput));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private Entity FindPushRequestByTarget(Entity target)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestInput));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var request = entityManager.GetComponentData<BehaviorRequest>(entities[i]);

            if (request.Target == target)
            {
                return entities[i];
            }
        }

        return Entity.Null;
    }

    private Entity FindPushRequestByTargetAndDirection(Entity target, int2 direction)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestInput));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var request = entityManager.GetComponentData<BehaviorRequest>(entities[i]);
            var input = entityManager.GetComponentData<BehaviorPushRequestInput>(entities[i]);

            if (request.Target == target && math.all(input.Direction == direction))
            {
                return entities[i];
            }
        }

        return Entity.Null;
    }

    private int CountPushRequestsForTarget(Entity target, int2 direction)
    {
        var count = 0;
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestInput));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var request = entityManager.GetComponentData<BehaviorRequest>(entities[i]);
            var input = entityManager.GetComponentData<BehaviorPushRequestInput>(entities[i]);

            if (request.Target == target && math.all(input.Direction == direction))
            {
                count++;
            }
        }

        return count;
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

    private Entity GetSingletonEntity<T>()
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.GetSingletonEntity();
    }

    private static BehaviorRequestId CreateRequestId(uint sequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 303 },
            LocalSequence = sequence
        };
    }
}

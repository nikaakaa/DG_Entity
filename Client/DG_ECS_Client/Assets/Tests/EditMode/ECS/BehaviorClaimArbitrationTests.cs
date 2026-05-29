using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BehaviorClaimArbitrationTests
{
    private static readonly BehaviorRequestTypeId TestRequestType = new BehaviorRequestTypeId { Value = 53 };

    private World world;
    private EntityManager entityManager;
    private BehaviorClaimArbitrationSystem arbitrationSystem;
    private BehaviorRequestResultLifecycleSystem lifecycleSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorClaimArbitrationTests");
        entityManager = world.EntityManager;
        arbitrationSystem = world.CreateSystemManaged<BehaviorClaimArbitrationSystem>();
        lifecycleSystem = world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void BehaviorClaimArbitration_AllowsNonConflictingClaims()
    {
        var firstBody = CreateBody();
        var secondBody = CreateBody();
        var first = CreateClaimRequest(CreateRequestId(1), BehaviorClaimResourceKind.ActionSlot, firstBody);
        var second = CreateClaimRequest(CreateRequestId(2), BehaviorClaimResourceKind.ActionSlot, secondBody);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        AssertAccepted(first, BehaviorClaimResourceKind.ActionSlot, firstBody);
        AssertAccepted(second, BehaviorClaimResourceKind.ActionSlot, secondBody);
        Assert.That(Count<BehaviorRequestTerminal>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorClaimArbitration_ConflictingActionSlotSelectsWinnerAndRejectsLoser()
    {
        var body = CreateBody();
        var winner = CreateClaimRequest(CreateRequestId(1), BehaviorClaimResourceKind.ActionSlot, body, priority: 7);
        var loser = CreateClaimRequest(CreateRequestId(2), BehaviorClaimResourceKind.ActionSlot, body, priority: 1);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        AssertAccepted(winner, BehaviorClaimResourceKind.ActionSlot, body);
        AssertRejected(loser);
    }

    [Test]
    public void BehaviorClaimArbitration_ConflictingMotionSlotSelectsWinnerAndRejectsLoser()
    {
        var body = CreateBody();
        var loser = CreateClaimRequest(CreateRequestId(1), BehaviorClaimResourceKind.MotionSlot, body, priority: 1);
        var winner = CreateClaimRequest(CreateRequestId(2), BehaviorClaimResourceKind.MotionSlot, body, priority: 4);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        AssertAccepted(winner, BehaviorClaimResourceKind.MotionSlot, body);
        AssertRejected(loser);
    }

    [Test]
    public void BehaviorClaimArbitration_PriorityTieBreakPrefersHigherPriority()
    {
        var body = CreateBody();
        var lowPriority = CreateClaimRequest(CreateRequestId(1), BehaviorClaimResourceKind.ActionSlot, body, priority: 2);
        var highPriority = CreateClaimRequest(CreateRequestId(2), BehaviorClaimResourceKind.ActionSlot, body, priority: 9);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        AssertAccepted(highPriority, BehaviorClaimResourceKind.ActionSlot, body);
        AssertRejected(lowPriority);
    }

    [Test]
    public void BehaviorClaimArbitration_StableEntityIdTieBreakPrefersLowerActorId()
    {
        var body = CreateBody();
        var lowerStableId = CreateClaimRequest(
            CreateRequestId(2),
            BehaviorClaimResourceKind.ActionSlot,
            body,
            actorStableId: 10);
        var higherStableId = CreateClaimRequest(
            CreateRequestId(1),
            BehaviorClaimResourceKind.ActionSlot,
            body,
            actorStableId: 30);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        AssertAccepted(lowerStableId, BehaviorClaimResourceKind.ActionSlot, body, stableSortKey: 10);
        AssertRejected(higherStableId);
    }

    [Test]
    public void BehaviorClaimArbitration_RequestIdTieBreakPrefersLowerValue()
    {
        var body = CreateBody();
        var lowerRequestId = CreateClaimRequest(CreateRequestId(3), BehaviorClaimResourceKind.ActionSlot, body);
        var higherRequestId = CreateClaimRequest(CreateRequestId(4), BehaviorClaimResourceKind.ActionSlot, body);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        AssertAccepted(lowerRequestId, BehaviorClaimResourceKind.ActionSlot, body);
        AssertRejected(higherRequestId);
    }

    [Test]
    public void BehaviorClaimArbitration_LoserEntersRequestResultLifecycle()
    {
        var body = CreateBody();
        CreateClaimRequest(CreateRequestId(1), BehaviorClaimResourceKind.ActionSlot, body, priority: 9);
        var loser = CreateClaimRequest(CreateRequestId(2), BehaviorClaimResourceKind.ActionSlot, body, priority: 1);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();
        lifecycleSystem.Update();

        var result = GetSingleBehaviorResult();
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(loser);
        Assert.That(result.RequestId.LocalSequence, Is.EqualTo(2));
        Assert.That(result.ClassId, Is.EqualTo(BehaviorResultClasses.Rejected));
        Assert.That(result.Reason.ToString(), Does.StartWith("ResourceKey:"));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ArbitrationFailed));
        Assert.That(terminal.Detail.ToString(), Does.StartWith("ResourceKey:"));
        Assert.That(terminal.ResultEmitted, Is.EqualTo((byte)1));
    }

    [Test]
    public void BehaviorClaimArbitration_DoesNotWriteWorldFactsDirectly()
    {
        var member = entityManager.CreateEntity();
        var parent = entityManager.CreateEntity();
        var edge = entityManager.CreateEntity();
        var body = CreateBody(member);
        var gridPosition = new int2(8, -3);
        entityManager.AddComponentData(member, new GridPosition { Value = gridPosition });
        entityManager.AddComponentData(member, new TreeChild { Parent = parent, NextSibling = Entity.Null });
        entityManager.AddComponentData(edge, new GraphEdge { A = member, B = parent });
        CreateClaimRequest(CreateRequestId(1), BehaviorClaimResourceKind.MotionSlot, body, priority: 5);
        CreateClaimRequest(CreateRequestId(2), BehaviorClaimResourceKind.MotionSlot, body, priority: 1);
        var bodyMemberCount = Count<BodyMember>();
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(member).Value, Is.EqualTo(gridPosition));
        Assert.That(entityManager.GetComponentData<TreeChild>(member).Parent, Is.EqualTo(parent));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(member));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).B, Is.EqualTo(parent));
        Assert.That(Count<BodyMember>(), Is.EqualTo(bodyMemberCount));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorClaimArbitration_DoesNotReadPlanConflictKeys()
    {
        var firstTarget = CreateBody();
        var secondTarget = CreateBody();
        var conflictCell = new int2(3, 4);
        var first = CreateClaimRequest(CreateRequestId(10), BehaviorClaimResourceKind.ActionSlot, firstTarget);
        var second = CreateClaimRequest(CreateRequestId(11), BehaviorClaimResourceKind.ActionSlot, secondTarget);
        AddPlanConflictKey(first, CreateRequestId(10), conflictCell);
        AddPlanConflictKey(second, CreateRequestId(11), conflictCell);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        AssertAccepted(first, BehaviorClaimResourceKind.ActionSlot, firstTarget);
        AssertAccepted(second, BehaviorClaimResourceKind.ActionSlot, secondTarget);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(first), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(second), Is.False);
    }

    [Test]
    public void BehaviorClaimArbitration_RequestWithoutClaimCandidatesIsSkipped()
    {
        var request = CreateRequestWithoutClaims(CreateRequestId(12), generatedTick: 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorClaimArbitrated>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorAcceptedClaimIntent>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
    }

    private Entity CreateClaimRequest(
        BehaviorRequestId requestId,
        BehaviorClaimResourceKind resourceKind,
        Entity resourceEntity,
        int priority = 0,
        uint createdTick = 1,
        uint generatedTick = 10,
        ulong actorStableId = 0,
        int2 resourceCell = default)
    {
        var runtime = entityManager.CreateEntity();
        var actor = Entity.Null;

        if (actorStableId != 0)
        {
            actor = entityManager.CreateEntity();
            entityManager.AddComponentData(actor, new StableEntityId { Value = actorStableId });
        }

        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = requestId,
            Runtime = runtime,
            Owner = Entity.Null,
            Anchor = Entity.Null,
            Actor = actor,
            Target = Entity.Null,
            RequestTypeId = TestRequestType,
            CreatedTick = createdTick,
            Priority = priority
        });
        entityManager.AddBuffer<BehaviorClaimCandidate>(request).Add(new BehaviorClaimCandidate
        {
            RequestId = requestId,
            ResourceKind = resourceKind,
            ResourceEntity = resourceEntity,
            ResourceCell = resourceCell,
            Priority = priority,
            CreatedTick = createdTick,
            StableSortKey = resourceEntity == Entity.Null ? 0UL : 100UL
        });
        entityManager.AddComponentData(request, new BehaviorClaimCandidateGenerated
        {
            Tick = generatedTick
        });
        return request;
    }

    private Entity CreateRequestWithoutClaims(
        BehaviorRequestId requestId,
        uint generatedTick)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = requestId,
            Runtime = entityManager.CreateEntity(),
            Owner = Entity.Null,
            Anchor = Entity.Null,
            Actor = Entity.Null,
            Target = Entity.Null,
            RequestTypeId = TestRequestType,
            CreatedTick = 1,
            Priority = 0
        });
        entityManager.AddComponentData(request, new BehaviorClaimCandidateGenerated
        {
            Tick = generatedTick
        });
        return request;
    }

    private Entity CreateBody(params Entity[] members)
    {
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(body, new BodyTag());
        var buffer = entityManager.AddBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            buffer.Add(new BodyMember { Member = members[i] });
        }

        return body;
    }

    private void AddPlanConflictKey(Entity request, BehaviorRequestId requestId, int2 cell)
    {
        var planId = new BehaviorConsequencePlanId
        {
            RequestId = requestId,
            LocalSequence = 1
        };
        entityManager.AddBuffer<BehaviorPlanConflictKey>(request).Add(new BehaviorPlanConflictKey
        {
            PlanId = planId,
            RequestId = requestId,
            KeyKindId = BehaviorMovementGridPlanStaticIds.OccupyGridCellKey,
            FactKindId = BehaviorMovementGridPlanStaticIds.GridPositionFact,
            EffectKindId = BehaviorMovementGridPlanStaticIds.OccupyGridCellEffect,
            TargetEntity = Entity.Null,
            TargetCell = cell
        });
    }

    private void AssertAccepted(
        Entity request,
        BehaviorClaimResourceKind resourceKind,
        Entity resourceEntity,
        ulong stableSortKey = 100)
    {
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorClaimArbitrated>(request), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorClaimArbitrated>(request).Accepted, Is.EqualTo((byte)1));
        Assert.That(entityManager.HasBuffer<BehaviorAcceptedClaimIntent>(request), Is.True);
        var accepted = entityManager.GetBuffer<BehaviorAcceptedClaimIntent>(request);
        Assert.That(accepted.Length, Is.EqualTo(1));
        Assert.That(accepted[0].ResourceKind, Is.EqualTo(resourceKind));
        Assert.That(accepted[0].ResourceEntity, Is.EqualTo(resourceEntity));
        Assert.That(accepted[0].StableSortKey, Is.EqualTo(stableSortKey));
    }

    private void AssertRejected(Entity request)
    {
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ReasonId, Is.EqualTo(BehaviorResultReasons.ArbitrationFailed));
        Assert.That(entityManager.HasComponent<BehaviorClaimArbitrated>(request), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorClaimArbitrated>(request).Accepted, Is.EqualTo((byte)0));

        if (entityManager.HasBuffer<BehaviorAcceptedClaimIntent>(request))
        {
            Assert.That(entityManager.GetBuffer<BehaviorAcceptedClaimIntent>(request).Length, Is.EqualTo(0));
        }
    }

    private BehaviorResult GetSingleBehaviorResult()
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorResult));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entityManager.GetComponentData<BehaviorResult>(entities[0]);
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

    private int Count<T>()
        where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private static BehaviorRequestId CreateRequestId(uint localSequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 99 },
            LocalSequence = localSequence
        };
    }
}


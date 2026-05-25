using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BehaviorClaimCandidateTests
{
    private static readonly BehaviorRequestTypeId TestRequestType = new BehaviorRequestTypeId { Value = 41 };

    private World world;
    private EntityManager entityManager;
    private BehaviorClaimCandidateSystem claimCandidateSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorClaimCandidateTests");
        entityManager = world.EntityManager;
        claimCandidateSystem = world.CreateSystemManaged<BehaviorClaimCandidateSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void BehaviorClaimCandidate_ResolvedBodyCreatesActionAndMotionSlots()
    {
        var body = CreateBody();
        entityManager.AddComponentData(body, new StableEntityId { Value = 500 });
        var request = CreateResolvedRequest(CreateRequestId(1), priority: 7);
        entityManager.GetBuffer<BehaviorResolvedBody>(request).Add(new BehaviorResolvedBody { Body = body });
        SetTick(10, TickPipelineFlags.BehaviorVm);

        claimCandidateSystem.Update();

        Assert.That(HasCandidate(request, BehaviorClaimResourceKind.ActionSlot, body), Is.True);
        Assert.That(HasCandidate(request, BehaviorClaimResourceKind.MotionSlot, body), Is.True);
        Assert.That(CountCandidates(request), Is.EqualTo(2));
        AssertCandidateFields(request, BehaviorClaimResourceKind.ActionSlot, body, CreateRequestId(1), 7, 1, 500);
        Assert.That(entityManager.HasComponent<BehaviorClaimCandidateGenerated>(request), Is.True);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorClaimCandidate_ResolvedMemberCreatesCurrentGridCellAndRotationSlots()
    {
        var body = CreateBody();
        var member = entityManager.CreateEntity();
        entityManager.AddComponentData(member, new GridPosition { Value = new int2(4, -2) });
        entityManager.AddComponentData(member, new StableEntityId { Value = 600 });
        var request = CreateResolvedRequest(CreateRequestId(2), priority: 3);
        entityManager.GetBuffer<BehaviorResolvedMember>(request).Add(new BehaviorResolvedMember
        {
            Body = body,
            Member = member
        });
        SetTick(10, TickPipelineFlags.BehaviorVm);

        claimCandidateSystem.Update();

        Assert.That(HasCandidate(request, BehaviorClaimResourceKind.CurrentGridCell, Entity.Null, new int2(4, -2)), Is.True);
        Assert.That(HasCandidate(request, BehaviorClaimResourceKind.RotationSlot, member), Is.True);
        Assert.That(CountCandidates(request), Is.EqualTo(2));
        AssertCandidateFields(request, BehaviorClaimResourceKind.CurrentGridCell, Entity.Null, CreateRequestId(2), 3, 1, 0);
        Assert.That(entityManager.HasBuffer<BehaviorPlanConflictKey>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorGridDisplacementEffect>(request), Is.False);
    }

    [Test]
    public void BehaviorClaimCandidate_CurrentGridCellCandidateUsesCurrentCellOnlyNotPlanConflict()
    {
        var member = entityManager.CreateEntity();
        entityManager.AddComponentData(member, new GridPosition { Value = new int2(4, -2) });
        var request = CreateResolvedRequest(CreateRequestId(11), priority: 3);
        entityManager.AddComponentData(request, new BehaviorGridDisplacementInput
        {
            Direction = new int2(1, 0)
        });
        var body = CreateBody();
        entityManager.GetBuffer<BehaviorResolvedMember>(request).Add(new BehaviorResolvedMember
        {
            Body = body,
            Member = member
        });
        SetTick(10, TickPipelineFlags.BehaviorVm);

        claimCandidateSystem.Update();

        Assert.That(HasCandidate(request, BehaviorClaimResourceKind.CurrentGridCell, Entity.Null, new int2(4, -2)), Is.True);
        Assert.That(HasCandidate(request, BehaviorClaimResourceKind.CurrentGridCell, Entity.Null, new int2(5, -2)), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorPlanConflictKey>(request), Is.False);
    }

    [Test]
    public void BehaviorClaimCandidate_ResolvedEdgeCreatesTagWrite()
    {
        var origin = entityManager.CreateEntity();
        var candidate = entityManager.CreateEntity();
        var body = CreateBody(candidate);
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = origin, B = candidate });
        entityManager.AddComponentData(edge, new StableEntityId { Value = 700 });
        var request = CreateResolvedRequest(CreateRequestId(3));
        entityManager.GetBuffer<BehaviorResolvedEdge>(request).Add(new BehaviorResolvedEdge
        {
            Edge = edge,
            OriginMember = origin,
            CandidateMember = candidate,
            CandidateBody = body
        });
        SetTick(10, TickPipelineFlags.BehaviorVm);

        claimCandidateSystem.Update();

        Assert.That(HasCandidate(request, BehaviorClaimResourceKind.TagWrite, edge), Is.True);
        Assert.That(CountCandidates(request), Is.EqualTo(1));
        AssertCandidateFields(request, BehaviorClaimResourceKind.TagWrite, edge, CreateRequestId(3), 0, 1, 700);
    }

    [Test]
    public void BehaviorClaimCandidate_CandidatesCarryStableSortFields()
    {
        var firstBody = CreateBody();
        var secondBody = CreateBody();
        entityManager.AddComponentData(firstBody, new StableEntityId { Value = 30 });
        entityManager.AddComponentData(secondBody, new StableEntityId { Value = 10 });
        var request = CreateResolvedRequest(CreateRequestId(4), priority: 9, createdTick: 5);
        var bodies = entityManager.GetBuffer<BehaviorResolvedBody>(request);
        bodies.Add(new BehaviorResolvedBody { Body = firstBody });
        bodies.Add(new BehaviorResolvedBody { Body = secondBody });
        SetTick(20, TickPipelineFlags.BehaviorVm);

        claimCandidateSystem.Update();

        var candidates = entityManager.GetBuffer<BehaviorClaimCandidate>(request);
        Assert.That(candidates[0].RequestId.Value, Is.EqualTo(CreateRequestId(4).Value));
        Assert.That(candidates[0].Priority, Is.EqualTo(9));
        Assert.That(candidates[0].CreatedTick, Is.EqualTo(5));
        Assert.That(candidates[0].StableSortKey, Is.EqualTo(30));
        Assert.That(candidates[2].StableSortKey, Is.EqualTo(10));
    }

    [Test]
    public void BehaviorClaimCandidate_UsesPriorityNotLegacyPayload()
    {
        var body = CreateBody();
        var request = CreateResolvedRequest(CreateRequestId(10), priority: 4, payload: 99);
        entityManager.GetBuffer<BehaviorResolvedBody>(request).Add(new BehaviorResolvedBody { Body = body });
        SetTick(10, TickPipelineFlags.BehaviorVm);

        claimCandidateSystem.Update();

        AssertCandidateFields(request, BehaviorClaimResourceKind.ActionSlot, body, CreateRequestId(10), 4, 1, 0);
    }

    [Test]
    public void BehaviorClaimCandidate_UnmappableResolveMarksClaimFailed()
    {
        var request = CreateResolvedRequest(CreateRequestId(5));
        SetTick(12, TickPipelineFlags.BehaviorVm);

        claimCandidateSystem.Update();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultKind, Is.EqualTo(BehaviorResultKind.Rejected));
        Assert.That(terminal.Reason, Is.EqualTo(BehaviorRequestTerminalReason.ClaimFailed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("NoClaimCandidate"));
        Assert.That(terminal.TerminalTick, Is.EqualTo(12));
        Assert.That(entityManager.HasComponent<BehaviorClaimCandidateGenerated>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorClaimCandidate_DoesNotChooseArbitrationWinner()
    {
        var body = CreateBody();
        var first = CreateResolvedRequest(CreateRequestId(6), priority: 1);
        var second = CreateResolvedRequest(CreateRequestId(7), priority: 99);
        entityManager.GetBuffer<BehaviorResolvedBody>(first).Add(new BehaviorResolvedBody { Body = body });
        entityManager.GetBuffer<BehaviorResolvedBody>(second).Add(new BehaviorResolvedBody { Body = body });
        SetTick(10, TickPipelineFlags.BehaviorVm);

        claimCandidateSystem.Update();

        Assert.That(CountCandidates(first), Is.EqualTo(2));
        Assert.That(CountCandidates(second), Is.EqualTo(2));
        Assert.That(Count<BehaviorRequestTerminal>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorClaimCandidate_DoesNotWriteWorldFactsDirectly()
    {
        var member = entityManager.CreateEntity();
        var parent = entityManager.CreateEntity();
        var edge = entityManager.CreateEntity();
        var body = CreateBody(member);
        var gridPosition = new int2(8, -3);
        entityManager.AddComponentData(member, new GridPosition { Value = gridPosition });
        entityManager.AddComponentData(member, new TreeChild { Parent = parent, NextSibling = Entity.Null });
        entityManager.AddComponentData(edge, new GraphEdge { A = member, B = parent });
        var request = CreateResolvedRequest(CreateRequestId(8));
        entityManager.GetBuffer<BehaviorResolvedBody>(request).Add(new BehaviorResolvedBody { Body = body });
        entityManager.GetBuffer<BehaviorResolvedMember>(request).Add(new BehaviorResolvedMember
        {
            Body = body,
            Member = member
        });
        SetTick(10, TickPipelineFlags.BehaviorVm);
        var bodyMemberCount = Count<BodyMember>();

        claimCandidateSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(member).Value, Is.EqualTo(gridPosition));
        Assert.That(entityManager.GetComponentData<TreeChild>(member).Parent, Is.EqualTo(parent));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(member));
        Assert.That(entityManager.GetBuffer<BodyMember>(body).Length, Is.EqualTo(1));
        Assert.That(Count<BodyMember>(), Is.EqualTo(bodyMemberCount));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorClaimCandidate_WaitsWithoutBehaviorVmFlag()
    {
        var body = CreateBody();
        var request = CreateResolvedRequest(CreateRequestId(9));
        entityManager.GetBuffer<BehaviorResolvedBody>(request).Add(new BehaviorResolvedBody { Body = body });
        SetTick(10, TickPipelineFlags.Cleanup);

        claimCandidateSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorClaimCandidate>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorClaimCandidateGenerated>(request), Is.False);
    }

    private Entity CreateResolvedRequest(
        BehaviorRequestId requestId,
        int priority = 0,
        uint createdTick = 1,
        int payload = 0)
    {
        var runtime = entityManager.CreateEntity();
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = requestId,
            Runtime = runtime,
            Owner = Entity.Null,
            Anchor = Entity.Null,
            Actor = Entity.Null,
            Target = Entity.Null,
            RequestTypeId = TestRequestType,
            CreatedTick = createdTick,
            Priority = priority,
            Payload = payload
        });
        entityManager.AddComponentData(request, new BehaviorResolveResult
        {
            Status = BehaviorResolveStatus.Succeeded,
            IsTerminal = 0
        });
        entityManager.AddBuffer<BehaviorResolvedBody>(request);
        entityManager.AddBuffer<BehaviorResolvedMember>(request);
        entityManager.AddBuffer<BehaviorResolvedEdge>(request);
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

    private bool HasCandidate(
        Entity request,
        BehaviorClaimResourceKind kind,
        Entity resourceEntity,
        int2 resourceCell = default)
    {
        if (!entityManager.HasBuffer<BehaviorClaimCandidate>(request))
        {
            return false;
        }

        var candidates = entityManager.GetBuffer<BehaviorClaimCandidate>(request);

        for (int i = 0; i < candidates.Length; i++)
        {
            var candidate = candidates[i];

            if (candidate.ResourceKind == kind
                && candidate.ResourceEntity == resourceEntity
                && math.all(candidate.ResourceCell == resourceCell))
            {
                return true;
            }
        }

        return false;
    }

    private void AssertCandidateFields(
        Entity request,
        BehaviorClaimResourceKind kind,
        Entity resourceEntity,
        BehaviorRequestId requestId,
        int priority,
        uint createdTick,
        ulong stableSortKey)
    {
        var candidates = entityManager.GetBuffer<BehaviorClaimCandidate>(request);

        for (int i = 0; i < candidates.Length; i++)
        {
            var candidate = candidates[i];

            if (candidate.ResourceKind == kind && candidate.ResourceEntity == resourceEntity)
            {
                Assert.That(candidate.RequestId.Value, Is.EqualTo(requestId.Value));
                Assert.That(candidate.Priority, Is.EqualTo(priority));
                Assert.That(candidate.CreatedTick, Is.EqualTo(createdTick));
                Assert.That(candidate.StableSortKey, Is.EqualTo(stableSortKey));
                return;
            }
        }

        Assert.Fail("Expected candidate was not found.");
    }

    private int CountCandidates(Entity request)
    {
        return entityManager.HasBuffer<BehaviorClaimCandidate>(request)
            ? entityManager.GetBuffer<BehaviorClaimCandidate>(request).Length
            : 0;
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
            RuntimeId = new BehaviorRuntimeId { Value = 88 },
            LocalSequence = localSequence
        };
    }
}

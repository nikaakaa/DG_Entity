using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

public sealed class BehaviorPropagationResolverTests
{
    private static readonly BehaviorRequestTypeId TestRequestType = new BehaviorRequestTypeId { Value = 11 };

    private World world;
    private EntityManager entityManager;
    private BehaviorResolverDeclarationCountResetSystem declarationCountResetSystem;
    private TargetScopedBodyStrategyDeclarationSystem targetStrategyDeclarationSystem;
    private IncidentEdgeScopedBodyStrategyDeclarationSystem incidentStrategyDeclarationSystem;
    private RigidBodyScopeDeclarationSystem rigidScopeDeclarationSystem;
    private HealthBodyScopeDeclarationSystem healthScopeDeclarationSystem;
    private HardEdgeFilterDeclarationSystem hardEdgeFilterDeclarationSystem;
    private HealthEdgeFilterDeclarationSystem healthEdgeFilterDeclarationSystem;
    private BehaviorPropagationResolverSystem declarationSystem;
    private RigidBodyMemberOwnerIndexSystem rigidBodyOwnerIndexSystem;
    private HealthBodyMemberOwnerIndexSystem healthBodyOwnerIndexSystem;
    private RigidBodyLifecycleSystem rigidLifecycleSystem;
    private RigidTargetScopedBodyResolverSystem rigidTargetSystem;
    private HealthTargetScopedBodyResolverSystem healthTargetSystem;
    private RigidHardIncidentEdgeScopedBodyResolverSystem rigidHardIncidentSystem;
    private HealthHealthIncidentEdgeScopedBodyResolverSystem healthHealthIncidentSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorPropagationResolverTests");
        entityManager = world.EntityManager;
        declarationCountResetSystem = world.CreateSystemManaged<BehaviorResolverDeclarationCountResetSystem>();
        targetStrategyDeclarationSystem = world.CreateSystemManaged<TargetScopedBodyStrategyDeclarationSystem>();
        incidentStrategyDeclarationSystem = world.CreateSystemManaged<IncidentEdgeScopedBodyStrategyDeclarationSystem>();
        rigidScopeDeclarationSystem = world.CreateSystemManaged<RigidBodyScopeDeclarationSystem>();
        healthScopeDeclarationSystem = world.CreateSystemManaged<HealthBodyScopeDeclarationSystem>();
        hardEdgeFilterDeclarationSystem = world.CreateSystemManaged<HardEdgeFilterDeclarationSystem>();
        healthEdgeFilterDeclarationSystem = world.CreateSystemManaged<HealthEdgeFilterDeclarationSystem>();
        declarationSystem = world.CreateSystemManaged<BehaviorPropagationResolverSystem>();
        rigidBodyOwnerIndexSystem = world.CreateSystemManaged<RigidBodyMemberOwnerIndexSystem>();
        healthBodyOwnerIndexSystem = world.CreateSystemManaged<HealthBodyMemberOwnerIndexSystem>();
        rigidLifecycleSystem = world.CreateSystemManaged<RigidBodyLifecycleSystem>();
        rigidTargetSystem = world.CreateSystemManaged<RigidTargetScopedBodyResolverSystem>();
        healthTargetSystem = world.CreateSystemManaged<HealthTargetScopedBodyResolverSystem>();
        rigidHardIncidentSystem = world.CreateSystemManaged<RigidHardIncidentEdgeScopedBodyResolverSystem>();
        healthHealthIncidentSystem = world.CreateSystemManaged<HealthHealthIncidentEdgeScopedBodyResolverSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void BehaviorPropagationResolver_ConsumesBehaviorRequestDirectly()
    {
        var target = entityManager.CreateEntity();
        var sibling = entityManager.CreateEntity();
        var body = CreateBody<RigidBodyScopeTag>(target, sibling);
        var request = CreateRequest(CreateRequestId(1), target: target);
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        var result = entityManager.GetComponentData<BehaviorResolveResult>(request);
        Assert.That(result.Status, Is.EqualTo(BehaviorResolveStatus.Succeeded));
        Assert.That(result.IsTerminal, Is.EqualTo((byte)0));
        Assert.That(ResolvedBodyContains(request, body), Is.True);
        Assert.That(ResolvedMemberContains(request, body, target), Is.True);
        Assert.That(ResolvedMemberContains(request, body, sibling), Is.True);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorPropagationResolver_SeparateResolveRequestIsNotConsumed()
    {
        var legacy = entityManager.CreateEntity();
        entityManager.AddComponentData(legacy, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(legacy, new BehaviorResolveScope<RigidBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        Assert.That(entityManager.HasComponent<BehaviorResolveResult>(legacy), Is.False);
        Assert.That(Count<BehaviorResolveResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorPropagationResolver_TargetScopedBody_ResolvesRigidBody()
    {
        var target = entityManager.CreateEntity();
        var sibling = entityManager.CreateEntity();
        var body = CreateBody<RigidBodyScopeTag>(target, sibling);
        var requestId = CreateRequestId(2);
        var request = CreateRequest(requestId, target: target);
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        var result = entityManager.GetComponentData<BehaviorResolveResult>(request);
        var behaviorRequest = entityManager.GetComponentData<BehaviorRequest>(request);
        Assert.That(result.Status, Is.EqualTo(BehaviorResolveStatus.Succeeded));
        Assert.That(behaviorRequest.RequestId.LocalSequence, Is.EqualTo(requestId.LocalSequence));
        Assert.That(ResolvedBodyContains(request, body), Is.True);
        Assert.That(ResolvedMemberContains(request, body, target), Is.True);
        Assert.That(ResolvedMemberContains(request, body, sibling), Is.True);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void TargetScopedBodyResolverJob_IsBurstCompileMarked()
    {
        Assert.That(HasAttribute<TargetScopedBodyResolverJob>("BurstCompileAttribute"), Is.True);
    }

    [Test]
    public void TargetScopedBodyResolverJob_OutputsBodyAndAvailableMembers()
    {
        var request = new Entity { Index = 1, Version = 1 };
        var target = new Entity { Index = 2, Version = 1 };
        var body = new Entity { Index = 3, Version = 1 };
        var member = new Entity { Index = 4, Version = 1 };
        var skippedMember = new Entity { Index = 5, Version = 1 };
        var requests = new NativeArray<TargetScopedBodyResolverRequestSnapshot>(1, Allocator.TempJob);
        var members = new NativeArray<TargetScopedBodyResolverMemberSnapshot>(2, Allocator.TempJob);
        var results = new NativeArray<TargetScopedBodyResolverJobResult>(1, Allocator.TempJob);
        var resolvedMembers = new NativeList<TargetScopedBodyResolverResolvedMemberRecord>(2, Allocator.TempJob);

        try
        {
            requests[0] = new TargetScopedBodyResolverRequestSnapshot
            {
                RequestEntity = request,
                Target = target,
                TargetAvailable = 1,
                Body = body,
                IsAmbiguous = 0,
                MemberStart = 0,
                MemberCount = 2
            };
            members[0] = new TargetScopedBodyResolverMemberSnapshot
            {
                Body = body,
                Member = member,
                MemberAvailable = 1
            };
            members[1] = new TargetScopedBodyResolverMemberSnapshot
            {
                Body = body,
                Member = skippedMember,
                MemberAvailable = 0
            };

            var job = new TargetScopedBodyResolverJob
            {
                Requests = requests,
                Members = members,
                Results = results,
                ResolvedMembers = resolvedMembers
            };

            job.Schedule().Complete();

            Assert.That(results[0].RequestEntity, Is.EqualTo(request));
            Assert.That(results[0].Status, Is.EqualTo(BehaviorResolveStatus.Succeeded));
            Assert.That(results[0].Body, Is.EqualTo(body));
            Assert.That(results[0].MemberStart, Is.EqualTo(0));
            Assert.That(results[0].MemberCount, Is.EqualTo(1));
            Assert.That(resolvedMembers.Length, Is.EqualTo(1));
            Assert.That(resolvedMembers[0].Body, Is.EqualTo(body));
            Assert.That(resolvedMembers[0].Member, Is.EqualTo(member));
        }
        finally
        {
            resolvedMembers.Dispose();
            results.Dispose();
            members.Dispose();
            requests.Dispose();
        }
    }

    [Test]
    public void TargetScopedBodyResolverJob_OutputsFailureStatuses()
    {
        var request = new Entity { Index = 1, Version = 1 };
        var target = new Entity { Index = 2, Version = 1 };
        var body = new Entity { Index = 3, Version = 1 };
        var requests = new NativeArray<TargetScopedBodyResolverRequestSnapshot>(3, Allocator.TempJob);
        var members = new NativeArray<TargetScopedBodyResolverMemberSnapshot>(0, Allocator.TempJob);
        var results = new NativeArray<TargetScopedBodyResolverJobResult>(3, Allocator.TempJob);
        var resolvedMembers = new NativeList<TargetScopedBodyResolverResolvedMemberRecord>(0, Allocator.TempJob);

        try
        {
            requests[0] = new TargetScopedBodyResolverRequestSnapshot
            {
                RequestEntity = request,
                Target = Entity.Null,
                TargetAvailable = 0
            };
            requests[1] = new TargetScopedBodyResolverRequestSnapshot
            {
                RequestEntity = request,
                Target = target,
                TargetAvailable = 1,
                Body = body,
                IsAmbiguous = 1
            };
            requests[2] = new TargetScopedBodyResolverRequestSnapshot
            {
                RequestEntity = request,
                Target = target,
                TargetAvailable = 1,
                Body = Entity.Null,
                IsAmbiguous = 0
            };

            var job = new TargetScopedBodyResolverJob
            {
                Requests = requests,
                Members = members,
                Results = results,
                ResolvedMembers = resolvedMembers
            };

            job.Schedule().Complete();

            Assert.That(results[0].Status, Is.EqualTo(BehaviorResolveStatus.MissingTarget));
            Assert.That(results[1].Status, Is.EqualTo(BehaviorResolveStatus.AmbiguousScopeBody));
            Assert.That(results[2].Status, Is.EqualTo(BehaviorResolveStatus.MissingScopeBody));
            Assert.That(resolvedMembers.Length, Is.EqualTo(0));
        }
        finally
        {
            resolvedMembers.Dispose();
            results.Dispose();
            members.Dispose();
            requests.Dispose();
        }
    }

    [Test]
    public void BehaviorPropagationResolver_TargetScopedBody_ResolvesAfterLocalBodyReconcile()
    {
        var target = entityManager.CreateEntity();
        var sibling = entityManager.CreateEntity();
        AddRigidSource(target);
        AddRigidSource(sibling);
        var body = CreateBody<RigidBodyScopeTag>(sibling);
        CreateGraphEdge(target, sibling, hard: true);
        MarkRigidDirty();
        MarkAffectedSource<RigidBodyScopeTag>(target);
        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);

        rigidLifecycleSystem.Update();
        rigidBodyOwnerIndexSystem.Update();
        DestroyTickPipelineEvents();

        var request = CreateRequest(CreateRequestId(21), target: target);
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        Assert.That(entityManager.GetComponentData<BehaviorResolveResult>(request).Status, Is.EqualTo(BehaviorResolveStatus.Succeeded));
        Assert.That(ResolvedBodyContains(request, body), Is.True);
        Assert.That(ResolvedMemberContains(request, body, target), Is.True);
        Assert.That(ResolvedMemberContains(request, body, sibling), Is.True);
    }

    [Test]
    public void BehaviorPropagationResolver_TargetScopedBody_ResolvesHealthBody()
    {
        var target = entityManager.CreateEntity();
        var sibling = entityManager.CreateEntity();
        var body = CreateBody<HealthBodyScopeTag>(target, sibling);
        var request = CreateRequest(CreateRequestId(13), target: target);
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<HealthBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        var result = entityManager.GetComponentData<BehaviorResolveResult>(request);
        Assert.That(result.Status, Is.EqualTo(BehaviorResolveStatus.Succeeded));
        Assert.That(ResolvedBodyContains(request, body), Is.True);
        Assert.That(ResolvedMemberContains(request, body, target), Is.True);
        Assert.That(ResolvedMemberContains(request, body, sibling), Is.True);
    }

    [Test]
    public void BehaviorPropagationResolver_TargetScopedBody_RejectsMissingTarget()
    {
        var request = CreateRequest(CreateRequestId(3));
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        AssertResolveFailed(request, BehaviorResolveStatus.MissingTarget);
    }

    [Test]
    public void BehaviorPropagationResolver_TargetScopedBody_RejectsWrongScope()
    {
        var target = entityManager.CreateEntity();
        CreateBody<HealthBodyScopeTag>(target);
        var request = CreateRequest(CreateRequestId(4), target: target);
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        AssertResolveFailed(request, BehaviorResolveStatus.MissingScopeBody);
    }

    [Test]
    public void BehaviorPropagationResolver_IncidentEdgeScopedBody_UsesSelectedHardEdgeFilter()
    {
        var origin = entityManager.CreateEntity();
        var candidate = entityManager.CreateEntity();
        CreateBody<RigidBodyScopeTag>(origin);
        var candidateBody = CreateBody<RigidBodyScopeTag>(candidate);
        var edge = CreateGraphEdge(origin, candidate, hard: true);
        var request = CreateRequest(CreateRequestId(5), actor: origin);
        entityManager.AddComponentData(request, new BehaviorResolveWithIncidentEdgeScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        entityManager.AddComponentData(request, new BehaviorResolveEdgeFilter<HardEdgeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        Assert.That(entityManager.GetComponentData<BehaviorResolveResult>(request).Status, Is.EqualTo(BehaviorResolveStatus.Succeeded));
        Assert.That(ResolvedBodyContains(request, candidateBody), Is.True);
        Assert.That(ResolvedMemberContains(request, candidateBody, candidate), Is.True);
        Assert.That(ResolvedEdgeContains(request, edge, origin, candidate, candidateBody), Is.True);
    }

    [Test]
    public void BehaviorPropagationResolver_IncidentEdgeScopedBody_SkipsPendingEdgeAfterLocalSplit()
    {
        var origin = entityManager.CreateEntity();
        var candidate = entityManager.CreateEntity();
        AddRigidSource(origin);
        AddRigidSource(candidate);
        var edge = CreateGraphEdge(origin, candidate, hard: true);
        var oldBody = CreateBody<RigidBodyScopeTag>(origin, candidate);
        entityManager.AddComponentData(edge, new PendingDestroy());
        MarkRigidDirty();
        MarkAffectedBody<RigidBodyScopeTag>(oldBody);
        MarkAffectedEndpoint<RigidBodyScopeTag>(origin);
        MarkAffectedEndpoint<RigidBodyScopeTag>(candidate);
        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);

        rigidLifecycleSystem.Update();
        rigidBodyOwnerIndexSystem.Update();
        DestroyTickPipelineEvents();

        var request = CreateRequest(CreateRequestId(22), actor: origin);
        entityManager.AddComponentData(request, new BehaviorResolveWithIncidentEdgeScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        entityManager.AddComponentData(request, new BehaviorResolveEdgeFilter<HardEdgeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        AssertResolveFailed(request, BehaviorResolveStatus.NoCandidate);
    }

    [Test]
    public void BehaviorPropagationResolver_IncidentEdgeScopedBody_UsesSelectedHealthEdgeFilter()
    {
        var origin = entityManager.CreateEntity();
        var candidate = entityManager.CreateEntity();
        CreateBody<HealthBodyScopeTag>(origin);
        var candidateBody = CreateBody<HealthBodyScopeTag>(candidate);
        var edge = CreateGraphEdge(origin, candidate, health: true);
        var request = CreateRequest(CreateRequestId(14), actor: origin);
        entityManager.AddComponentData(request, new BehaviorResolveWithIncidentEdgeScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<HealthBodyScopeTag>());
        entityManager.AddComponentData(request, new BehaviorResolveEdgeFilter<HealthEdgeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        Assert.That(entityManager.GetComponentData<BehaviorResolveResult>(request).Status, Is.EqualTo(BehaviorResolveStatus.Succeeded));
        Assert.That(ResolvedBodyContains(request, candidateBody), Is.True);
        Assert.That(ResolvedMemberContains(request, candidateBody, candidate), Is.True);
        Assert.That(ResolvedEdgeContains(request, edge, origin, candidate, candidateBody), Is.True);
    }

    [Test]
    public void BehaviorPropagationResolver_IncidentEdgeScopedBody_IgnoresUnselectedEdgeFilter()
    {
        var origin = entityManager.CreateEntity();
        var candidate = entityManager.CreateEntity();
        CreateBody<RigidBodyScopeTag>(origin);
        CreateBody<RigidBodyScopeTag>(candidate);
        var edge = CreateGraphEdge(origin, candidate, health: true);
        var request = CreateRequest(CreateRequestId(6), actor: origin);
        entityManager.AddComponentData(request, new BehaviorResolveWithIncidentEdgeScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        entityManager.AddComponentData(request, new BehaviorResolveEdgeFilter<HardEdgeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        AssertResolveFailed(request, BehaviorResolveStatus.NoCandidate);
    }

    [Test]
    public void BehaviorPropagationResolver_IncidentEdgeScopedBody_OnlyResolvesOneHop()
    {
        var origin = entityManager.CreateEntity();
        var oneHop = entityManager.CreateEntity();
        var twoHop = entityManager.CreateEntity();
        CreateBody<RigidBodyScopeTag>(origin);
        var oneHopBody = CreateBody<RigidBodyScopeTag>(oneHop);
        var twoHopBody = CreateBody<RigidBodyScopeTag>(twoHop);
        var firstEdge = CreateGraphEdge(origin, oneHop, hard: true);
        var secondEdge = CreateGraphEdge(oneHop, twoHop, hard: true);
        var request = CreateRequest(CreateRequestId(7), actor: origin);
        entityManager.AddComponentData(request, new BehaviorResolveWithIncidentEdgeScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        entityManager.AddComponentData(request, new BehaviorResolveEdgeFilter<HardEdgeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        Assert.That(entityManager.GetComponentData<BehaviorResolveResult>(request).Status, Is.EqualTo(BehaviorResolveStatus.Succeeded));
        Assert.That(ResolvedBodyContains(request, oneHopBody), Is.True);
        Assert.That(ResolvedBodyContains(request, twoHopBody), Is.False);
    }

    [Test]
    public void BehaviorPropagationResolver_MissingStrategyFailsDeterministically()
    {
        var request = CreateRequest(CreateRequestId(8));
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        AssertResolveFailed(request, BehaviorResolveStatus.MissingStrategy);
    }

    [Test]
    public void BehaviorPropagationResolver_AmbiguousStrategyFailsDeterministically()
    {
        var request = CreateRequest(CreateRequestId(9));
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveWithIncidentEdgeScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        AssertResolveFailed(request, BehaviorResolveStatus.AmbiguousStrategy);
    }

    [Test]
    public void BehaviorPropagationResolver_MissingScopeFailsDeterministically()
    {
        var target = entityManager.CreateEntity();
        var request = CreateRequest(CreateRequestId(10), target: target);
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        AssertResolveFailed(request, BehaviorResolveStatus.MissingScope);
    }

    [Test]
    public void BehaviorPropagationResolver_AmbiguousScopeFailsDeterministically()
    {
        var target = entityManager.CreateEntity();
        var rigidBody = CreateBody<RigidBodyScopeTag>(target);
        var healthBody = CreateBody<HealthBodyScopeTag>(target);
        var request = CreateRequest(CreateRequestId(15), target: target);
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        entityManager.AddComponentData(request, new BehaviorResolveScope<HealthBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        AssertResolveFailed(request, BehaviorResolveStatus.AmbiguousScope);
        Assert.That(ResolvedBodyContains(request, rigidBody), Is.False);
        Assert.That(ResolvedBodyContains(request, healthBody), Is.False);
    }

    [Test]
    public void BehaviorPropagationResolver_ExistingResolveResultIsNotProcessedAgain()
    {
        var target = entityManager.CreateEntity();
        var body = CreateBody<RigidBodyScopeTag>(target);
        var request = CreateRequest(CreateRequestId(16), target: target);
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        entityManager.AddComponentData(request, new BehaviorResolveResult
        {
            Status = BehaviorResolveStatus.NoCandidate,
            IsTerminal = 1
        });
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        RunResolver();

        var result = entityManager.GetComponentData<BehaviorResolveResult>(request);
        Assert.That(result.Status, Is.EqualTo(BehaviorResolveStatus.NoCandidate));
        Assert.That(ResolvedBodyContains(request, body), Is.False);
    }

    [Test]
    public void BehaviorPropagationResolver_OutputHelperCanBeUsedByNewStrategyWithoutOldSystems()
    {
        var request = CreateRequest(CreateRequestId(17));

        BehaviorResolverOutput.SetResolveResult(entityManager, request, BehaviorResolveStatus.Succeeded);

        var result = entityManager.GetComponentData<BehaviorResolveResult>(request);
        Assert.That(result.Status, Is.EqualTo(BehaviorResolveStatus.Succeeded));
        Assert.That(result.IsTerminal, Is.EqualTo((byte)0));
        Assert.That(entityManager.HasBuffer<BehaviorResolvedBody>(request), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorResolvedMember>(request), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorResolvedEdge>(request), Is.True);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorPropagationResolver_WaitsWithoutBehaviorVmFlag()
    {
        var target = entityManager.CreateEntity();
        CreateBody<RigidBodyScopeTag>(target);
        var request = CreateRequest(CreateRequestId(11), target: target);
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);

        RunResolver();

        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(1));
        Assert.That(Count<BehaviorResolveResult>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorPropagationResolver_DoesNotWriteWorldFactsDirectly()
    {
        var target = entityManager.CreateEntity();
        var parent = entityManager.CreateEntity();
        var body = CreateBody<RigidBodyScopeTag>(target);
        var edge = CreateGraphEdge(target, parent, hard: true);
        var gridPosition = new int2(4, -2);
        entityManager.AddComponentData(target, new GridPosition { Value = gridPosition });
        entityManager.AddComponentData(target, new TreeChild { Parent = parent, NextSibling = Entity.Null });
        var request = CreateRequest(CreateRequestId(12), target: target);
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        var bodyMemberCount = Count<BodyMember>();
        RunResolver();

        var treeChild = entityManager.GetComponentData<TreeChild>(target);
        var graphEdge = entityManager.GetComponentData<GraphEdge>(edge);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(gridPosition));
        Assert.That(treeChild.Parent, Is.EqualTo(parent));
        Assert.That(treeChild.NextSibling, Is.EqualTo(Entity.Null));
        Assert.That(graphEdge.A, Is.EqualTo(target));
        Assert.That(graphEdge.B, Is.EqualTo(parent));
        Assert.That(entityManager.GetBuffer<BodyMember>(body).Length, Is.EqualTo(1));
        Assert.That(Count<BodyMember>(), Is.EqualTo(bodyMemberCount));
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorResolverContractWriter_TargetScopedBodyWritesDeclarationMarkersOnly()
    {
        var request = CreateRequest(CreateRequestId(20), target: entityManager.CreateEntity());

        BehaviorResolverContractWriter.RequireTargetScopedBody<RigidBodyScopeTag>(entityManager, request);
        BehaviorResolverContractWriter.RequireTargetScopedBody<RigidBodyScopeTag>(entityManager, request);

        Assert.That(entityManager.HasComponent<BehaviorResolveWithTargetScopedBody>(request), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorResolveScope<RigidBodyScopeTag>>(request), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorResolveResult>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorResolvedBody>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorResolvedMember>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorResolvedEdge>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorPlanConflictKey>(request), Is.False);
        Assert.That(Count<GridPosition>(), Is.EqualTo(0));
        Assert.That(Count<TreeChild>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<BodyMember>(), Is.EqualTo(0));
        Assert.That(Count<BodySourceTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorPropagationResolver_AmbiguousEdgeFilterFailsDeterministically()
    {
        var origin = entityManager.CreateEntity();
        var candidate = entityManager.CreateEntity();
        CreateBody<RigidBodyScopeTag>(origin);
        CreateBody<RigidBodyScopeTag>(candidate);
        var edge = CreateGraphEdge(origin, candidate, hard: true, health: true);
        var request = CreateRequest(CreateRequestId(18), actor: origin);
        entityManager.AddComponentData(request, new BehaviorResolveWithIncidentEdgeScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        entityManager.AddComponentData(request, new BehaviorResolveEdgeFilter<HardEdgeTag>());
        entityManager.AddComponentData(request, new BehaviorResolveEdgeFilter<HealthEdgeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm | TickPipelineFlags.ActiveGameplay);

        RunResolver();

        AssertResolveFailed(request, BehaviorResolveStatus.AmbiguousEdgeFilter);
    }

    [Test]
    public void BehaviorPropagationResolver_AmbiguousScopedBodyFailsDeterministically()
    {
        var target = entityManager.CreateEntity();
        var firstBody = CreateBody<RigidBodyScopeTag>(target);
        var secondBody = CreateBody<RigidBodyScopeTag>(target);
        var request = CreateRequest(CreateRequestId(19), target: target);
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm | TickPipelineFlags.ActiveGameplay);

        RunResolver();

        AssertResolveFailed(request, BehaviorResolveStatus.AmbiguousScopeBody);
        Assert.That(ResolvedBodyContains(request, firstBody), Is.False);
        Assert.That(ResolvedBodyContains(request, secondBody), Is.False);
    }

    private Entity CreateBody<TScope>(params Entity[] members)
        where TScope : unmanaged, IComponentData
    {
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(body, new BodyTag());
        entityManager.AddComponentData(body, new BodyTag<TScope>());
        var buffer = entityManager.AddBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            buffer.Add(new BodyMember { Member = members[i] });
        }

        MarkOwnerIndexDirty<TScope>();

        return body;
    }

    private Entity CreateGraphEdge(Entity a, Entity b, bool hard = false, bool health = false)
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = a, B = b });

        if (hard)
        {
            entityManager.AddComponentData(edge, new HardEdgeTag());
        }

        if (health)
        {
            entityManager.AddComponentData(edge, new HealthEdgeTag());
        }

        AddIncident(a, edge);
        AddIncident(b, edge);
        return edge;
    }

    private void AddRigidSource(Entity entity)
    {
        if (!entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(entity))
        {
            entityManager.AddComponentData(entity, new BodySourceTag<RigidBodyScopeTag>());
        }
    }

    private void MarkRigidDirty()
    {
        var dirty = entityManager.CreateEntity();
        entityManager.AddComponentData(dirty, new BodyDirtyTag<RigidBodyScopeTag>());
    }

    private void MarkAffectedSource<TScope>(Entity source)
        where TScope : unmanaged, IComponentData
    {
        var affectedSet = GetOrCreateAffectedSet<TScope>();
        BodyAffectedSet.AddSource<TScope>(entityManager, affectedSet, source);
    }

    private void MarkAffectedEndpoint<TScope>(Entity endpoint)
        where TScope : unmanaged, IComponentData
    {
        var affectedSet = GetOrCreateAffectedSet<TScope>();
        BodyAffectedSet.AddEndpoint<TScope>(entityManager, affectedSet, endpoint);
    }

    private void MarkAffectedBody<TScope>(Entity body)
        where TScope : unmanaged, IComponentData
    {
        var affectedSet = GetOrCreateAffectedSet<TScope>();
        BodyAffectedSet.AddBody<TScope>(entityManager, affectedSet, body);
    }

    private Entity GetOrCreateAffectedSet<TScope>()
        where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(
            typeof(BodyAffectedSource<TScope>),
            typeof(BodyAffectedEndpoint<TScope>),
            typeof(BodyAffectedEdge<TScope>),
            typeof(BodyAffectedBody<TScope>));
        return BodyAffectedSet.GetOrCreate<TScope>(entityManager, query);
    }

    private void DestroyTickPipelineEvents()
    {
        using var query = entityManager.CreateEntityQuery(typeof(TickPipelineEvent));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            entityManager.DestroyEntity(entities[i]);
        }
    }

    private void AddIncident(Entity endpoint, Entity edge)
    {
        DynamicBuffer<GraphIncidentEdge> buffer;

        if (entityManager.HasBuffer<GraphIncidentEdge>(endpoint))
        {
            buffer = entityManager.GetBuffer<GraphIncidentEdge>(endpoint);
        }
        else
        {
            buffer = entityManager.AddBuffer<GraphIncidentEdge>(endpoint);
        }

        buffer.Add(new GraphIncidentEdge { Edge = edge });
    }

    private Entity CreateRequest(BehaviorRequestId requestId, Entity actor = default, Entity target = default)
    {
        var runtime = entityManager.CreateEntity();
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = requestId,
            Runtime = runtime,
            Owner = actor,
            Anchor = actor,
            Actor = actor,
            Target = target,
            RequestTypeId = TestRequestType,
            CreatedTick = 1,
            Priority = 0
        });
        return request;
    }

    private void CreateTickPipelineEvent(TickPipelineFlags flags)
    {
        if ((flags & TickPipelineFlags.BehaviorVm) != 0)
        {
            flags |= TickPipelineFlags.ActiveGameplay;
        }

        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new TickPipelineEvent
        {
            Flags = flags,
            SourceId = 1
        });
    }

    private void RunResolver()
    {
        rigidBodyOwnerIndexSystem.Update();
        healthBodyOwnerIndexSystem.Update();
        declarationCountResetSystem.Update();
        targetStrategyDeclarationSystem.Update();
        incidentStrategyDeclarationSystem.Update();
        rigidScopeDeclarationSystem.Update();
        healthScopeDeclarationSystem.Update();
        hardEdgeFilterDeclarationSystem.Update();
        healthEdgeFilterDeclarationSystem.Update();
        declarationSystem.Update();
        rigidTargetSystem.Update();
        healthTargetSystem.Update();
        rigidHardIncidentSystem.Update();
        healthHealthIncidentSystem.Update();
    }

    private void MarkOwnerIndexDirty<TScope>()
        where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyMemberOwnerIndexDirtyTag<TScope>));

        if (query.IsEmptyIgnoreFilter)
        {
            var dirty = entityManager.CreateEntity();
            entityManager.AddComponentData(dirty, new BodyMemberOwnerIndexDirtyTag<TScope>());
        }
    }

    private void AssertResolveFailed(Entity request, BehaviorResolveStatus status)
    {
        var result = entityManager.GetComponentData<BehaviorResolveResult>(request);
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(result.Status, Is.EqualTo(status));
        Assert.That(result.IsTerminal, Is.EqualTo((byte)1));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.True);
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ResolverFailed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo(status.ToString()));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    private static BehaviorRequestId CreateRequestId(uint localSequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 99 },
            LocalSequence = localSequence
        };
    }

    private bool ResolvedBodyContains(Entity request, Entity body)
    {
        if (!entityManager.HasBuffer<BehaviorResolvedBody>(request))
        {
            return false;
        }

        var buffer = entityManager.GetBuffer<BehaviorResolvedBody>(request);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Body == body)
            {
                return true;
            }
        }

        return false;
    }

    private bool ResolvedMemberContains(Entity request, Entity body, Entity member)
    {
        if (!entityManager.HasBuffer<BehaviorResolvedMember>(request))
        {
            return false;
        }

        var buffer = entityManager.GetBuffer<BehaviorResolvedMember>(request);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Body == body && buffer[i].Member == member)
            {
                return true;
            }
        }

        return false;
    }

    private bool ResolvedEdgeContains(
        Entity request,
        Entity edge,
        Entity originMember,
        Entity candidateMember,
        Entity candidateBody)
    {
        if (!entityManager.HasBuffer<BehaviorResolvedEdge>(request))
        {
            return false;
        }

        var buffer = entityManager.GetBuffer<BehaviorResolvedEdge>(request);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Edge == edge
                && buffer[i].OriginMember == originMember
                && buffer[i].CandidateMember == candidateMember
                && buffer[i].CandidateBody == candidateBody)
            {
                return true;
            }
        }

        return false;
    }



    private static bool HasAttribute<T>(string attributeName)
    {
        var attributes = System.Attribute.GetCustomAttributes(typeof(T));

        for (int i = 0; i < attributes.Length; i++)
        {
            if (attributes[i].GetType().Name == attributeName)
            {
                return true;
            }
        }

        return false;
    }
    private int Count<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }
}

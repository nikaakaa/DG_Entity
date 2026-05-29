using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BodyLifecycleSystemTests
{
    private World world;
    private EntityManager entityManager;
    private RigidBodySourceDirtySystem rigidSourceDirtySystem;
    private RigidBodyGraphDirtySystem rigidGraphDirtySystem;
    private RigidBodyDirtyFromDestroySystem rigidDirtyFromDestroySystem;
    private RigidBodyLifecycleSystem rigidLifecycleSystem;
    private RigidBodyMemberOwnerIndexSystem rigidOwnerIndexSystem;
    private HealthBodySourceDirtySystem healthSourceDirtySystem;
    private HealthBodyGraphDirtySystem healthGraphDirtySystem;
    private HealthBodyDirtyFromDestroySystem healthDirtyFromDestroySystem;
    private HealthBodyLifecycleSystem healthLifecycleSystem;
    private HealthBodyMemberOwnerIndexSystem healthOwnerIndexSystem;
    private GraphLifecycleSystem graphLifecycleSystem;
    private DeferredDestroySystem destroySystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BodyLifecycleSystemTests");
        entityManager = world.EntityManager;
        rigidSourceDirtySystem = world.CreateSystemManaged<RigidBodySourceDirtySystem>();
        rigidGraphDirtySystem = world.CreateSystemManaged<RigidBodyGraphDirtySystem>();
        rigidDirtyFromDestroySystem = world.CreateSystemManaged<RigidBodyDirtyFromDestroySystem>();
        rigidLifecycleSystem = world.CreateSystemManaged<RigidBodyLifecycleSystem>();
        rigidOwnerIndexSystem = world.CreateSystemManaged<RigidBodyMemberOwnerIndexSystem>();
        healthSourceDirtySystem = world.CreateSystemManaged<HealthBodySourceDirtySystem>();
        healthGraphDirtySystem = world.CreateSystemManaged<HealthBodyGraphDirtySystem>();
        healthDirtyFromDestroySystem = world.CreateSystemManaged<HealthBodyDirtyFromDestroySystem>();
        healthLifecycleSystem = world.CreateSystemManaged<HealthBodyLifecycleSystem>();
        healthOwnerIndexSystem = world.CreateSystemManaged<HealthBodyMemberOwnerIndexSystem>();
        graphLifecycleSystem = world.CreateSystemManaged<GraphLifecycleSystem>();
        destroySystem = world.CreateSystemManaged<DeferredDestroySystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void GenericBodyScope_CreatesRigidSingleBodyForRigidSource()
    {
        var source = CreateRigidSource();

        UpdateRigidLifecycle();

        var body = GetSingleBody<RigidBodyScopeTag>();
        Assert.That(entityManager.HasComponent<BodyTag>(body), Is.True);
        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(body), Is.True);
        Assert.That(BodyContains(body, source), Is.True);
        Assert.That(BodyMemberCount(body), Is.EqualTo(1));
    }

    [Test]
    public void GenericBodyScope_CreatesHealthSingleBodyForHealthSource()
    {
        var source = CreateHealthSource();

        UpdateHealthLifecycle();

        var body = GetSingleBody<HealthBodyScopeTag>();
        Assert.That(entityManager.HasComponent<BodyTag>(body), Is.True);
        Assert.That(entityManager.HasComponent<BodyTag<HealthBodyScopeTag>>(body), Is.True);
        Assert.That(BodyContains(body, source), Is.True);
        Assert.That(BodyMemberCount(body), Is.EqualTo(1));
    }

    [Test]
    public void GenericBodyScope_AllowsSameEntityInRigidAndHealthBodies()
    {
        var source = CreateEntity();
        AddRigidSource(source);
        AddHealthSource(source);

        UpdateAllScopes();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(1));
        Assert.That(CountBodies<HealthBodyScopeTag>(), Is.EqualTo(1));
        Assert.That(FindBodyContaining<RigidBodyScopeTag>(source), Is.Not.EqualTo(Entity.Null));
        Assert.That(FindBodyContaining<HealthBodyScopeTag>(source), Is.Not.EqualTo(Entity.Null));
        Assert.That(FindBodyContaining<RigidBodyScopeTag>(source), Is.Not.EqualTo(FindBodyContaining<HealthBodyScopeTag>(source)));
    }

    [Test]
    public void GenericBodyScope_PreventsDuplicateMembershipWithinRigidScope()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var c = CreateRigidSource();
        CreateGraphEdge(a, b, hard: true);
        CreateGraphEdge(a, c, hard: true);
        CreateGraphEdge(b, c, hard: true);

        UpdateRigidLifecycle();

        var body = GetSingleBody<RigidBodyScopeTag>();
        Assert.That(BodyMemberCount(body), Is.EqualTo(3));
        Assert.That(CountMembership<RigidBodyScopeTag>(a), Is.EqualTo(1));
        Assert.That(CountMembership<RigidBodyScopeTag>(b), Is.EqualTo(1));
        Assert.That(CountMembership<RigidBodyScopeTag>(c), Is.EqualTo(1));
    }

    [Test]
    public void GenericBodyScope_PreventsDuplicateMembershipWithinHealthScope()
    {
        var a = CreateHealthSource();
        var b = CreateHealthSource();
        var c = CreateHealthSource();
        CreateGraphEdge(a, b, health: true);
        CreateGraphEdge(a, c, health: true);
        CreateGraphEdge(b, c, health: true);

        UpdateHealthLifecycle();

        var body = GetSingleBody<HealthBodyScopeTag>();
        Assert.That(BodyMemberCount(body), Is.EqualTo(3));
        Assert.That(CountMembership<HealthBodyScopeTag>(a), Is.EqualTo(1));
        Assert.That(CountMembership<HealthBodyScopeTag>(b), Is.EqualTo(1));
        Assert.That(CountMembership<HealthBodyScopeTag>(c), Is.EqualTo(1));
    }

    [Test]
    public void RigidBodyScope_HardEdgeMergesRigidSources()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        CreateGraphEdge(a, b, hard: true);

        UpdateRigidLifecycle();

        var body = GetSingleBody<RigidBodyScopeTag>();
        Assert.That(BodyContains(body, a), Is.True);
        Assert.That(BodyContains(body, b), Is.True);
        Assert.That(BodyMemberCount(body), Is.EqualTo(2));
    }

    [Test]
    public void HealthBodyScope_HealthEdgeMergesHealthSources()
    {
        var a = CreateHealthSource();
        var b = CreateHealthSource();
        CreateGraphEdge(a, b, health: true);

        UpdateHealthLifecycle();

        var body = GetSingleBody<HealthBodyScopeTag>();
        Assert.That(BodyContains(body, a), Is.True);
        Assert.That(BodyContains(body, b), Is.True);
        Assert.That(BodyMemberCount(body), Is.EqualTo(2));
    }

    [Test]
    public void RigidBodyScope_HealthEdgeDoesNotMergeRigidSources()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        CreateGraphEdge(a, b, health: true);

        UpdateRigidLifecycle();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(2));
        Assert.That(FindBodyContaining<RigidBodyScopeTag>(a), Is.Not.EqualTo(FindBodyContaining<RigidBodyScopeTag>(b)));
    }

    [Test]
    public void HealthBodyScope_HardEdgeDoesNotMergeHealthSources()
    {
        var a = CreateHealthSource();
        var b = CreateHealthSource();
        CreateGraphEdge(a, b, hard: true);

        UpdateHealthLifecycle();

        Assert.That(CountBodies<HealthBodyScopeTag>(), Is.EqualTo(2));
        Assert.That(FindBodyContaining<HealthBodyScopeTag>(a), Is.Not.EqualTo(FindBodyContaining<HealthBodyScopeTag>(b)));
    }

    [Test]
    public void GenericBodyScope_EdgeWithoutScopeSourceEndpointIsCut()
    {
        var a = CreateRigidSource();
        var b = CreateEntity();
        var c = CreateRigidSource();
        CreateGraphEdge(a, b, hard: true);
        CreateGraphEdge(b, c, hard: true);

        UpdateRigidLifecycle();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(2));
        Assert.That(CountMembership<RigidBodyScopeTag>(a), Is.EqualTo(1));
        Assert.That(CountMembership<RigidBodyScopeTag>(b), Is.EqualTo(0));
        Assert.That(CountMembership<RigidBodyScopeTag>(c), Is.EqualTo(1));
        Assert.That(FindBodyContaining<RigidBodyScopeTag>(a), Is.Not.EqualTo(FindBodyContaining<RigidBodyScopeTag>(c)));
    }

    [Test]
    public void GenericBodyScope_TreeMembershipDoesNotMergeScopeBodies()
    {
        var parent = CreateRigidSource();
        var child = CreateRigidSource();
        entityManager.AddComponentData(child, new TreeChild
        {
            Parent = parent,
            NextSibling = Entity.Null
        });

        UpdateRigidLifecycle();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(2));
        Assert.That(FindBodyContaining<RigidBodyScopeTag>(parent), Is.Not.EqualTo(FindBodyContaining<RigidBodyScopeTag>(child)));
    }

    [Test]
    public void GenericBodyScope_PendingDestroySourceIsExcluded()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        CreateGraphEdge(a, b, hard: true);
        AddPendingDestroy(a);
        MarkRigidDirty();

        UpdateRigidLifecycle(TickPipelineFlags.Cleanup);

        var body = GetSingleBody<RigidBodyScopeTag>();
        Assert.That(BodyContains(body, a), Is.False);
        Assert.That(BodyContains(body, b), Is.True);
        Assert.That(BodyMemberCount(body), Is.EqualTo(1));
    }

    [Test]
    public void GenericBodyScope_PendingDestroyEdgeIsExcluded()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var edge = CreateGraphEdge(a, b, hard: true);
        AddPendingDestroy(edge);
        MarkRigidDirty();

        UpdateRigidLifecycle(TickPipelineFlags.Cleanup);

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(2));
        Assert.That(FindBodyContaining<RigidBodyScopeTag>(a), Is.Not.EqualTo(FindBodyContaining<RigidBodyScopeTag>(b)));
    }

    [Test]
    public void GenericBodyScope_PendingDestroyEndpointIsExcluded()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        CreateGraphEdge(a, b, hard: true);
        AddPendingDestroy(b);
        MarkRigidDirty();

        UpdateRigidLifecycle(TickPipelineFlags.Cleanup);

        var body = GetSingleBody<RigidBodyScopeTag>();
        Assert.That(BodyContains(body, a), Is.True);
        Assert.That(BodyContains(body, b), Is.False);
        Assert.That(BodyMemberCount(body), Is.EqualTo(1));
    }

    [Test]
    public void RigidBodyScope_DirtyOnlyRebuildsRigidScope()
    {
        var a = CreateEntity();
        var b = CreateEntity();
        AddRigidSource(a);
        AddRigidSource(b);
        AddHealthSource(a);
        AddHealthSource(b);

        UpdateAllScopes();
        var healthA = FindBodyContaining<HealthBodyScopeTag>(a);
        var healthB = FindBodyContaining<HealthBodyScopeTag>(b);
        DestroyTransientEvents();
        CreateGraphCreateRequest(a, b, hard: true);

        UpdateRigidGraphAndLifecycle();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(1));
        Assert.That(CountBodies<HealthBodyScopeTag>(), Is.EqualTo(2));
        Assert.That(entityManager.HasComponent<BodyTag<HealthBodyScopeTag>>(healthA), Is.True);
        Assert.That(entityManager.HasComponent<BodyTag<HealthBodyScopeTag>>(healthB), Is.True);
        Assert.That(Count<BodyDirtyTag<HealthBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void HealthBodyScope_DirtyOnlyRebuildsHealthScope()
    {
        var a = CreateEntity();
        var b = CreateEntity();
        AddRigidSource(a);
        AddRigidSource(b);
        AddHealthSource(a);
        AddHealthSource(b);

        UpdateAllScopes();
        var rigidA = FindBodyContaining<RigidBodyScopeTag>(a);
        var rigidB = FindBodyContaining<RigidBodyScopeTag>(b);
        DestroyTransientEvents();
        CreateGraphCreateRequest(a, b, health: true);

        UpdateHealthGraphAndLifecycle();

        Assert.That(CountBodies<HealthBodyScopeTag>(), Is.EqualTo(1));
        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(2));
        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(rigidA), Is.True);
        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(rigidB), Is.True);
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void GenericBodyScope_WaitsWithoutAuthorizedTick()
    {
        CreateRigidSource();
        MarkRigidDirty();

        UpdateRigidLifecycleOnly(TickPipelineFlags.PassiveSimulation);

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(0));
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
    }

    [Test]
    public void GenericBodyScope_WaitsWithoutScopedDirty()
    {
        CreateRigidSource();

        UpdateRigidLifecycleOnly();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(0));
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void GenericBodyScope_EventsUseTransientEventWriter()
    {
        CreateRigidSource();

        UpdateRigidLifecycle();

        var createdEvent = GetSingleEntity<BodyCreatedEvent<RigidBodyScopeTag>>();
        Assert.That(entityManager.HasComponent<TransientEventTag>(createdEvent), Is.True);
    }

    [Test]
    public void GenericBodyScope_EventsIdentifyScope()
    {
        var a = CreateEntity();
        var b = CreateEntity();
        AddRigidSource(a);
        AddRigidSource(b);
        AddHealthSource(a);
        AddHealthSource(b);

        UpdateAllScopes();
        DestroyTransientEvents();
        CreateGraphCreateRequest(a, b, hard: true);

        UpdateRigidGraphAndLifecycle();

        Assert.That(Count<BodyMergedEvent<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(Count<BodyMergedEvent<HealthBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void GenericBodyScope_DoesNotWriteGridPositionTreeChildOrGraphEdge()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var edge = CreateGraphEdge(a, b, hard: true);
        var gridPosition = new int2(3, -1);
        entityManager.AddComponentData(a, new GridPosition
        {
            Value = gridPosition
        });
        entityManager.AddComponentData(b, new TreeChild
        {
            Parent = a,
            NextSibling = Entity.Null
        });

        UpdateRigidLifecycle();

        var body = GetSingleBody<RigidBodyScopeTag>();
        var treeChild = entityManager.GetComponentData<TreeChild>(b);
        var graphEdge = entityManager.GetComponentData<GraphEdge>(edge);
        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(gridPosition));
        Assert.That(treeChild.Parent, Is.EqualTo(a));
        Assert.That(treeChild.NextSibling, Is.EqualTo(Entity.Null));
        Assert.That(graphEdge.A, Is.EqualTo(a));
        Assert.That(graphEdge.B, Is.EqualTo(b));
        Assert.That(entityManager.HasComponent<GridPosition>(body), Is.False);
        Assert.That(entityManager.HasComponent<TreeChild>(body), Is.False);
        Assert.That(entityManager.HasComponent<GraphEdge>(body), Is.False);
    }

    [Test]
    public void GenericBodyScope_ObsoleteBodyUsesDeferredDestroy()
    {
        var source = CreateRigidSource();

        UpdateRigidLifecycle();
        var body = GetSingleBody<RigidBodyScopeTag>();
        DestroyTransientEvents();
        entityManager.RemoveComponent<BodySourceTag<RigidBodyScopeTag>>(source);

        UpdateRigidLifecycle();

        var destroyRequest = GetSingleEntity<DestroyRequest>();
        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(0));
        Assert.That(entityManager.GetComponentData<DestroyRequest>(destroyRequest).Target, Is.EqualTo(body));
        Assert.That(Count<BodyDestroyedEvent<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<TransientEventTag>(GetSingleEntity<BodyDestroyedEvent<RigidBodyScopeTag>>()), Is.True);
    }

    [Test]
    public void RigidBodyDirtyFromDestroy_MarksOnlyRigidDirtyForHardEdgeAndEndpoint()
    {
        EnsureSimulationTick(3);
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var edge = CreateGraphEdge(a, b, hard: true);
        EntityLifecycle.TryRequestDestroy(entityManager, edge, new FixedString64Bytes("TestEdge"), out _);

        UpdateDestroyAndScopedDirty();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(Count<BodyDirtyTag<HealthBodyScopeTag>>(), Is.EqualTo(0));

        ClearDirty<RigidBodyScopeTag>();
        DestroyTransientEvents();
        EntityLifecycle.TryRequestDestroy(entityManager, b, new FixedString64Bytes("TestEndpoint"), out _);

        UpdateDestroyAndScopedDirty();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(Count<BodyDirtyTag<HealthBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void HealthBodyDirtyFromDestroy_MarksOnlyHealthDirtyForHealthEdge()
    {
        EnsureSimulationTick(3);
        var a = CreateHealthSource();
        var b = CreateHealthSource();
        var edge = CreateGraphEdge(a, b, health: true);
        EntityLifecycle.TryRequestDestroy(entityManager, edge, new FixedString64Bytes("TestEdge"), out _);

        UpdateDestroyAndScopedDirty();

        Assert.That(Count<BodyDirtyTag<HealthBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void RigidBodyGraphDirty_HardCreateRequestMarksRigidDirtyBeforeGraphLifecycle()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        CreateGraphCreateRequest(a, b, hard: true);

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidGraphDirtySystem.Update();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(Count<BodyDirtyTag<HealthBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(1));

        DestroyTickPipelineEvents();
    }

    [Test]
    public void HealthBodyGraphDirty_HealthCreateRequestMarksOnlyHealthDirty()
    {
        var a = CreateHealthSource();
        var b = CreateHealthSource();
        CreateGraphCreateRequest(a, b, health: true);

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidGraphDirtySystem.Update();
        healthGraphDirtySystem.Update();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<BodyDirtyTag<HealthBodyScopeTag>>(), Is.EqualTo(1));

        DestroyTickPipelineEvents();
    }

    [Test]
    public void BodyGraphDirty_CreateRequestWithoutScopeTagDoesNotMarkDirty()
    {
        var a = CreateEntity();
        var b = CreateEntity();
        CreateGraphCreateRequest(a, b, deleteBoundary: true);

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidGraphDirtySystem.Update();
        healthGraphDirtySystem.Update();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<BodyDirtyTag<HealthBodyScopeTag>>(), Is.EqualTo(0));

        DestroyTickPipelineEvents();
    }

    [Test]
    public void RigidBodyGraphDirty_RetagAddingHardTagMarksRigidDirty()
    {
        var edge = CreateGraphEdge();
        CreateGraphRetagRequest(edge, hard: true);

        UpdateRigidGraphDirtyOnly();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
    }

    [Test]
    public void RigidBodyGraphDirty_RetagRemovingHardTagMarksRigidDirty()
    {
        var edge = CreateGraphEdge(hard: true);
        CreateGraphRetagRequest(edge);

        UpdateRigidGraphDirtyOnly();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
    }

    [Test]
    public void RigidBodyGraphDirty_RetagKeepingHardTagDoesNotMarkDirty()
    {
        var edge = CreateGraphEdge(hard: true);
        CreateGraphRetagRequest(edge, hard: true);

        UpdateRigidGraphDirtyOnly();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void RigidBodyGraphDirty_DestroyHardEdgeRequestMarksRigidDirty()
    {
        var edge = CreateGraphEdge(hard: true);
        CreateGraphDestroyRequest(edge);

        UpdateRigidGraphDirtyOnly();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
    }

    [Test]
    public void BodyGraphDirty_DestroyRequestWithoutScopeTagDoesNotMarkDirty()
    {
        var edge = CreateGraphEdge(deleteBoundary: true);
        CreateGraphDestroyRequest(edge);

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidGraphDirtySystem.Update();
        healthGraphDirtySystem.Update();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<BodyDirtyTag<HealthBodyScopeTag>>(), Is.EqualTo(0));

        DestroyTickPipelineEvents();
    }

    [Test]
    public void BodyGraphDirty_MissingRetagTargetDoesNotWriteGraphOrBodyFacts()
    {
        var missingEdge = CreateGraphEdge(hard: true);
        entityManager.DestroyEntity(missingEdge);
        CreateGraphRetagRequest(missingEdge, hard: true);

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidGraphDirtySystem.Update();
        graphLifecycleSystem.Update();
        rigidLifecycleSystem.Update();

        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<BodyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(CountBodyMemberBuffers(), Is.EqualTo(0));

        DestroyTickPipelineEvents();
    }

    [Test]
    public void BodyGraphDirty_InvalidCreateRequestDoesNotMarkDirty()
    {
        var a = CreateRigidSource();
        CreateGraphCreateRequest(a, a, hard: true);

        UpdateRigidGraphDirtyOnly();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void RigidBodyGraphDirty_EmptyCleanupDoesNotAuditGraphBodyMismatch()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        CreateManualBody<RigidBodyScopeTag>(a);
        CreateManualBody<RigidBodyScopeTag>(b);
        CreateGraphEdge(a, b, hard: true);

        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);
        rigidGraphDirtySystem.Update();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));

        DestroyTickPipelineEvents();
    }

    [Test]
    public void RigidBodyGraphDirty_StableActiveGameplayWithoutRequestDoesNotAuditGraphBodyMismatch()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        CreateManualBody<RigidBodyScopeTag>(a);
        CreateManualBody<RigidBodyScopeTag>(b);
        CreateGraphEdge(a, b, hard: true);

        UpdateRigidGraphDirtyOnly();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void RigidBodySourceDirty_EmptyCleanupDoesNotAuditSourceCoverage()
    {
        CreateRigidSource();

        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);
        rigidSourceDirtySystem.Update();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));

        DestroyTickPipelineEvents();
    }

    [Test]
    public void RigidBodyMemberOwnerIndex_WaitsWithoutOwnerIndexDirty()
    {
        var member = CreateRigidSource();
        var body = CreateManualBody<RigidBodyScopeTag>(member);
        var stale = CreateEntity();
        entityManager.AddComponentData(stale, new BodyMemberOwner<RigidBodyScopeTag>
        {
            Body = body,
            IsAmbiguous = 0
        });

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidOwnerIndexSystem.Update();

        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(stale), Is.True);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(member), Is.False);

        DestroyTickPipelineEvents();
    }

    [Test]
    public void RigidBodyLifecycle_ReconcileMarksOwnerIndexDirtyAndOwnerIndexRebuilds()
    {
        var source = CreateRigidSource();
        MarkRigidDirty();

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidLifecycleSystem.Update();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<BodyMemberOwnerIndexDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(source), Is.False);

        rigidOwnerIndexSystem.Update();

        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(source), Is.True);
        Assert.That(Count<BodyMemberOwnerIndexDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));

        DestroyTickPipelineEvents();
    }

    private Entity CreateEntity()
    {
        return entityManager.CreateEntity();
    }

    private Entity CreateRigidSource()
    {
        var entity = CreateEntity();
        AddRigidSource(entity);
        return entity;
    }

    private Entity CreateHealthSource()
    {
        var entity = CreateEntity();
        AddHealthSource(entity);
        return entity;
    }

    private void AddRigidSource(Entity entity)
    {
        if (!entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(entity))
        {
            entityManager.AddComponentData(entity, new BodySourceTag<RigidBodyScopeTag>());
        }
    }

    private void AddHealthSource(Entity entity)
    {
        if (!entityManager.HasComponent<BodySourceTag<HealthBodyScopeTag>>(entity))
        {
            entityManager.AddComponentData(entity, new BodySourceTag<HealthBodyScopeTag>());
        }
    }

    private Entity CreateGraphEdge(Entity a, Entity b, bool hard = false, bool health = false, bool deleteBoundary = false)
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge
        {
            A = a,
            B = b
        });

        if (hard)
        {
            entityManager.AddComponentData(edge, new HardEdgeTag());
        }

        if (health)
        {
            entityManager.AddComponentData(edge, new HealthEdgeTag());
        }

        if (deleteBoundary)
        {
            entityManager.AddComponentData(edge, new DeleteBoundaryEdgeTag());
        }

        return edge;
    }

    private Entity CreateGraphEdge(bool hard = false, bool health = false, bool deleteBoundary = false)
    {
        return CreateGraphEdge(CreateEntity(), CreateEntity(), hard, health, deleteBoundary);
    }

    private Entity CreateGraphCreateRequest(Entity a, Entity b, bool hard = false, bool health = false, bool deleteBoundary = false)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GraphCreateRequest
        {
            A = a,
            B = b
        });
        AddGraphRequestTags(request, hard, health, deleteBoundary);
        return request;
    }

    private Entity CreateGraphRetagRequest(Entity edge, bool hard = false, bool health = false, bool deleteBoundary = false)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GraphRetagRequest
        {
            Edge = edge
        });
        AddGraphRequestTags(request, hard, health, deleteBoundary);
        return request;
    }

    private Entity CreateGraphDestroyRequest(Entity edge)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GraphDestroyRequest
        {
            Edge = edge
        });
        return request;
    }

    private void AddGraphRequestTags(Entity request, bool hard, bool health, bool deleteBoundary)
    {
        if (hard)
        {
            entityManager.AddComponentData(request, new HardEdgeTag());
        }

        if (health)
        {
            entityManager.AddComponentData(request, new HealthEdgeTag());
        }

        if (deleteBoundary)
        {
            entityManager.AddComponentData(request, new DeleteBoundaryEdgeTag());
        }
    }

    private Entity CreateManualBody<TScope>(params Entity[] members)
        where TScope : unmanaged, IComponentData
    {
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(body, new BodyTag());
        entityManager.AddComponentData(body, new BodyTag<TScope>());
        var buffer = entityManager.AddBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            buffer.Add(new BodyMember
            {
                Member = members[i]
            });
        }

        return body;
    }

    private void AddPendingDestroy(Entity entity)
    {
        if (!entityManager.HasComponent<PendingDestroy>(entity))
        {
            entityManager.AddComponentData(entity, new PendingDestroy());
        }
    }

    private void MarkRigidDirty()
    {
        var dirty = entityManager.CreateEntity();
        entityManager.AddComponentData(dirty, new BodyDirtyTag<RigidBodyScopeTag>());
    }

    private void ClearDirty<TScope>() where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyDirtyTag<TScope>));
        using var dirty = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < dirty.Length; i++)
        {
            entityManager.DestroyEntity(dirty[i]);
        }
    }

    private void UpdateRigidLifecycle(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        CreateTickPipelineEvent(flags);
        rigidGraphDirtySystem.Update();
        graphLifecycleSystem.Update();
        rigidSourceDirtySystem.Update();
        rigidLifecycleSystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateHealthLifecycle(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        CreateTickPipelineEvent(flags);
        healthGraphDirtySystem.Update();
        graphLifecycleSystem.Update();
        healthSourceDirtySystem.Update();
        healthLifecycleSystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateAllScopes(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        CreateTickPipelineEvent(flags);
        rigidGraphDirtySystem.Update();
        healthGraphDirtySystem.Update();
        graphLifecycleSystem.Update();
        rigidSourceDirtySystem.Update();
        rigidLifecycleSystem.Update();
        healthSourceDirtySystem.Update();
        healthLifecycleSystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateRigidLifecycleOnly(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        CreateTickPipelineEvent(flags);
        rigidLifecycleSystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateRigidGraphAndLifecycle(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        CreateTickPipelineEvent(flags);
        rigidGraphDirtySystem.Update();
        graphLifecycleSystem.Update();
        rigidLifecycleSystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateHealthGraphAndLifecycle(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        CreateTickPipelineEvent(flags);
        healthGraphDirtySystem.Update();
        graphLifecycleSystem.Update();
        healthLifecycleSystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateRigidGraphDirtyOnly(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        CreateTickPipelineEvent(flags);
        rigidGraphDirtySystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateDestroyAndScopedDirty()
    {
        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);
        destroySystem.Update();
        rigidDirtyFromDestroySystem.Update();
        healthDirtyFromDestroySystem.Update();
        DestroyTickPipelineEvents();
    }

    private Entity CreateTickPipelineEvent(TickPipelineFlags flags)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new TransientEventTag());
        entityManager.AddComponentData(entity, new TickPipelineEvent
        {
            Flags = flags,
            SourceId = 0
        });
        return entity;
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

    private void DestroyTransientEvents()
    {
        using var query = entityManager.CreateEntityQuery(typeof(TransientEventTag));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            entityManager.DestroyEntity(entities[i]);
        }
    }

    private void EnsureSimulationTick(uint value)
    {
        using var query = entityManager.CreateEntityQuery(typeof(SimulationTick));
        using var entities = query.ToEntityArray(Allocator.Temp);

        if (entities.Length == 0)
        {
            var tick = entityManager.CreateEntity();
            entityManager.AddComponentData(tick, new SimulationTick
            {
                Value = value
            });
            return;
        }

        entityManager.SetComponentData(entities[0], new SimulationTick
        {
            Value = value
        });
    }

    private bool BodyContains(Entity body, Entity member)
    {
        if (!entityManager.Exists(body) || !entityManager.HasBuffer<BodyMember>(body))
        {
            return false;
        }

        var buffer = entityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Member == member)
            {
                return true;
            }
        }

        return false;
    }

    private int BodyMemberCount(Entity body)
    {
        if (!entityManager.Exists(body) || !entityManager.HasBuffer<BodyMember>(body))
        {
            return 0;
        }

        return entityManager.GetBuffer<BodyMember>(body).Length;
    }

    private int CountBodies<TScope>() where TScope : unmanaged, IComponentData
    {
        return Count<BodyTag<TScope>>();
    }

    private int CountMembership<TScope>(Entity member) where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyTag<TScope>), typeof(BodyMember));
        using var bodies = query.ToEntityArray(Allocator.Temp);
        var count = 0;

        for (int i = 0; i < bodies.Length; i++)
        {
            if (BodyContains(bodies[i], member))
            {
                count++;
            }
        }

        return count;
    }

    private Entity FindBodyContaining<TScope>(Entity member) where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyTag<TScope>), typeof(BodyMember));
        using var bodies = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < bodies.Length; i++)
        {
            if (BodyContains(bodies[i], member))
            {
                return bodies[i];
            }
        }

        return Entity.Null;
    }

    private Entity GetSingleBody<TScope>() where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyTag<TScope>), typeof(BodyMember));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private Entity GetSingleEntity<T>() where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private int Count<T>() where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private int CountBodyMemberBuffers()
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyMember));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }
}

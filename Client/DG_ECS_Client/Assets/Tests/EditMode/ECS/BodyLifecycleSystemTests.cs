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
    private GraphIncidentIndexBuildSystem graphIncidentIndexSystem;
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
        graphIncidentIndexSystem = world.CreateSystemManaged<GraphIncidentIndexBuildSystem>();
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
        Assert.That(CountAffectedEdges<RigidBodyScopeTag>(edge), Is.EqualTo(1));

        ClearDirty<RigidBodyScopeTag>();
        ClearAffected<RigidBodyScopeTag>();
        DestroyTransientEvents();
        var c = CreateRigidSource();
        var d = CreateRigidSource();
        CreateGraphEdge(c, d, hard: true);
        EntityLifecycle.TryRequestDestroy(entityManager, d, new FixedString64Bytes("TestEndpoint"), out _);

        UpdateDestroyAndScopedDirty();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(Count<BodyDirtyTag<HealthBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(CountAffectedEndpoints<RigidBodyScopeTag>(d), Is.EqualTo(1));
    }

    [Test]
    public void RigidBodyDirtyFromDestroy_RecordsAffectedSourceAndBody()
    {
        EnsureSimulationTick(3);
        var source = CreateRigidSource();
        var body = CreateManualBody<RigidBodyScopeTag>(source);
        entityManager.AddComponentData(source, new BodyMemberOwner<RigidBodyScopeTag>
        {
            Body = body,
            IsAmbiguous = 0
        });

        EntityLifecycle.TryRequestDestroy(entityManager, source, new FixedString64Bytes("TestSource"), out _);
        UpdateDestroyAndScopedDirty();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(CountAffectedSources<RigidBodyScopeTag>(source), Is.EqualTo(1));
        Assert.That(CountAffectedBodies<RigidBodyScopeTag>(body), Is.EqualTo(1));

        ClearDirty<RigidBodyScopeTag>();
        ClearAffected<RigidBodyScopeTag>();
        DestroyTransientEvents();
        EntityLifecycle.TryRequestDestroy(entityManager, body, new FixedString64Bytes("TestBody"), out _);
        UpdateDestroyAndScopedDirty();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(CountAffectedBodies<RigidBodyScopeTag>(body), Is.EqualTo(1));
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
        Assert.That(CountAffectedEndpoints<RigidBodyScopeTag>(a), Is.EqualTo(1));
        Assert.That(CountAffectedEndpoints<RigidBodyScopeTag>(b), Is.EqualTo(1));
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
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var edge = CreateGraphEdge(a, b, hard: true);
        var body = CreateManualBody<RigidBodyScopeTag>(a, b);
        entityManager.AddComponentData(a, new BodyMemberOwner<RigidBodyScopeTag> { Body = body });
        entityManager.AddComponentData(b, new BodyMemberOwner<RigidBodyScopeTag> { Body = body });
        CreateGraphRetagRequest(edge);

        UpdateRigidGraphDirtyOnly();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(CountAffectedEdges<RigidBodyScopeTag>(edge), Is.EqualTo(1));
        Assert.That(CountAffectedBodies<RigidBodyScopeTag>(body), Is.EqualTo(1));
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
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var edge = CreateGraphEdge(a, b, hard: true);
        CreateGraphDestroyRequest(edge);

        UpdateRigidGraphDirtyOnly();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(CountAffectedEdges<RigidBodyScopeTag>(edge), Is.EqualTo(1));
        Assert.That(CountAffectedEndpoints<RigidBodyScopeTag>(a), Is.EqualTo(1));
        Assert.That(CountAffectedEndpoints<RigidBodyScopeTag>(b), Is.EqualTo(1));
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
    public void RigidBodySourceDirty_StableActiveGameplayDoesNotAuditUncoveredSource()
    {
        CreateRigidSource();

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidSourceDirtySystem.Update();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));

        DestroyTickPipelineEvents();
    }

    [Test]
    public void RigidBodySourceDirty_StableActiveGameplayDoesNotAuditInvalidBodyMember()
    {
        var source = CreateRigidSource();
        var body = CreateManualBody<RigidBodyScopeTag>(source);
        entityManager.RemoveComponent<BodySourceTag<RigidBodyScopeTag>>(source);

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidSourceDirtySystem.Update();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(body), Is.True);
        Assert.That(BodyContains(body, source), Is.True);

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

    [Test]
    public void RigidBodyLifecycle_OwnerIndexAffectedPatchDoesNotClearUnrelatedOwner()
    {
        var source = CreateRigidSource();
        var unrelated = CreateRigidSource();
        var unrelatedBody = CreateManualBody<RigidBodyScopeTag>(unrelated);
        entityManager.AddComponentData(unrelated, new BodyMemberOwner<RigidBodyScopeTag>
        {
            Body = unrelatedBody,
            IsAmbiguous = 0
        });
        MarkRigidDirty();
        MarkAffectedSource<RigidBodyScopeTag>(source);

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidLifecycleSystem.Update();
        rigidOwnerIndexSystem.Update();

        var sourceOwner = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(source);
        var unrelatedOwner = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(unrelated);
        Assert.That(sourceOwner.Body, Is.Not.EqualTo(Entity.Null));
        Assert.That(unrelatedOwner.Body, Is.EqualTo(unrelatedBody));
        Assert.That(CountOwnerAffectedSetEntities<RigidBodyScopeTag>(), Is.EqualTo(0));

        DestroyTickPipelineEvents();
    }

    [Test]
    public void RigidBodyLifecycle_OwnerIndexPatchRemovesRevokedMemberOwner()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var body = CreateManualBody<RigidBodyScopeTag>(a, b);
        entityManager.AddComponentData(a, new BodyMemberOwner<RigidBodyScopeTag> { Body = body });
        entityManager.AddComponentData(b, new BodyMemberOwner<RigidBodyScopeTag> { Body = body });
        entityManager.RemoveComponent<BodySourceTag<RigidBodyScopeTag>>(a);
        MarkRigidDirty();
        MarkAffectedSource<RigidBodyScopeTag>(a);
        MarkAffectedBody<RigidBodyScopeTag>(body);

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidLifecycleSystem.Update();
        rigidOwnerIndexSystem.Update();

        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(a), Is.False);
        Assert.That(entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(b).Body, Is.EqualTo(body));

        DestroyTickPipelineEvents();
    }

    [Test]
    public void RigidBodyLifecycle_OwnerIndexPatchUpdatesSplitMembers()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var c = CreateRigidSource();
        var oldBody = CreateManualBody<RigidBodyScopeTag>(a, b, c);
        entityManager.AddComponentData(a, new BodyMemberOwner<RigidBodyScopeTag> { Body = oldBody });
        entityManager.AddComponentData(b, new BodyMemberOwner<RigidBodyScopeTag> { Body = oldBody });
        entityManager.AddComponentData(c, new BodyMemberOwner<RigidBodyScopeTag> { Body = oldBody });
        CreateGraphEdge(b, c, hard: true);
        MarkRigidDirty();
        MarkAffectedBody<RigidBodyScopeTag>(oldBody);
        MarkAffectedEndpoint<RigidBodyScopeTag>(a);
        MarkAffectedEndpoint<RigidBodyScopeTag>(b);

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidLifecycleSystem.Update();
        rigidOwnerIndexSystem.Update();

        var aBody = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(a).Body;
        var bBody = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(b).Body;
        var cBody = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(c).Body;
        Assert.That(aBody, Is.Not.EqualTo(Entity.Null));
        Assert.That(aBody, Is.Not.EqualTo(oldBody));
        Assert.That(bBody, Is.EqualTo(oldBody));
        Assert.That(cBody, Is.EqualTo(oldBody));

        DestroyTickPipelineEvents();
    }

    [Test]
    public void RigidBodyLifecycle_OwnerIndexPatchRemovesRetiredBodyMemberOwner()
    {
        var source = CreateRigidSource();
        var body = CreateManualBody<RigidBodyScopeTag>(source);
        entityManager.AddComponentData(source, new BodyMemberOwner<RigidBodyScopeTag> { Body = body });
        entityManager.RemoveComponent<BodySourceTag<RigidBodyScopeTag>>(source);
        MarkRigidDirty();
        MarkAffectedSource<RigidBodyScopeTag>(source);
        MarkAffectedBody<RigidBodyScopeTag>(body);

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidLifecycleSystem.Update();
        rigidOwnerIndexSystem.Update();

        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(source), Is.False);
        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(body), Is.False);

        DestroyTickPipelineEvents();
    }

    [Test]
    public void RigidBodyLifecycle_LocalAffectedSourceCreatesBodyAndClearsAffectedSet()
    {
        var source = CreateRigidSource();
        var unrelated = CreateRigidSource();
        var unrelatedBody = CreateManualBody<RigidBodyScopeTag>(unrelated);
        MarkRigidDirty();
        MarkAffectedSource<RigidBodyScopeTag>(source);

        UpdateRigidLifecycleOnly();

        Assert.That(FindBodyContaining<RigidBodyScopeTag>(source), Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(unrelatedBody), Is.True);
        Assert.That(BodyContains(unrelatedBody, unrelated), Is.True);
        Assert.That(CountAffectedSetEntities<RigidBodyScopeTag>(), Is.EqualTo(0));
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void RigidBodyLifecycle_LocalAffectedSourceDeclareCanJoinNeighborOldBody()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var oldBody = CreateManualBody<RigidBodyScopeTag>(b);
        CreateGraphEdge(a, b, hard: true);
        MarkRigidDirty();
        MarkAffectedSource<RigidBodyScopeTag>(a);

        UpdateRigidLifecycleOnly();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(oldBody), Is.True);
        Assert.That(BodyContains(oldBody, a), Is.True);
        Assert.That(BodyContains(oldBody, b), Is.True);
    }

    [Test]
    public void RigidBodyLifecycle_LocalAffectedSourceRevokePatchesOldBody()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var body = CreateManualBody<RigidBodyScopeTag>(a, b);
        entityManager.RemoveComponent<BodySourceTag<RigidBodyScopeTag>>(a);
        MarkRigidDirty();
        MarkAffectedSource<RigidBodyScopeTag>(a);
        MarkAffectedBody<RigidBodyScopeTag>(body);

        UpdateRigidLifecycleOnly();

        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(body), Is.True);
        Assert.That(BodyContains(body, a), Is.False);
        Assert.That(BodyContains(body, b), Is.True);
        Assert.That(BodyMemberCount(body), Is.EqualTo(1));
    }

    [Test]
    public void RigidBodyLifecycle_LocalAffectedSourceRevokeRetiresEmptyOldBody()
    {
        var source = CreateRigidSource();
        var body = CreateManualBody<RigidBodyScopeTag>(source);
        entityManager.RemoveComponent<BodySourceTag<RigidBodyScopeTag>>(source);
        MarkRigidDirty();
        MarkAffectedSource<RigidBodyScopeTag>(source);
        MarkAffectedBody<RigidBodyScopeTag>(body);

        UpdateRigidLifecycleOnly();

        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(body), Is.False);
        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(0));
        Assert.That(entityManager.GetComponentData<DestroyRequest>(GetSingleEntity<DestroyRequest>()).Target, Is.EqualTo(body));
        Assert.That(Count<BodyDestroyedEvent<RigidBodyScopeTag>>(), Is.EqualTo(1));
    }

    [Test]
    public void RigidBodyLifecycle_LocalAffectedEdgeCreateMergesAndReusesOldBody()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var oldA = CreateManualBody<RigidBodyScopeTag>(a);
        var oldB = CreateManualBody<RigidBodyScopeTag>(b);
        CreateGraphEdge(a, b, hard: true);
        MarkRigidDirty();
        MarkAffectedEndpoint<RigidBodyScopeTag>(a);
        MarkAffectedEndpoint<RigidBodyScopeTag>(b);
        MarkAffectedBody<RigidBodyScopeTag>(oldA);
        MarkAffectedBody<RigidBodyScopeTag>(oldB);

        UpdateRigidLifecycleOnly();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(oldA), Is.True);
        Assert.That(BodyContains(oldA, a), Is.True);
        Assert.That(BodyContains(oldA, b), Is.True);
        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(oldB), Is.False);
        Assert.That(Count<BodyMergedEvent<RigidBodyScopeTag>>(), Is.EqualTo(1));
    }

    [Test]
    public void RigidBodyLifecycle_LocalAffectedEdgeDestroySplitsOldBody()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var c = CreateRigidSource();
        var oldBody = CreateManualBody<RigidBodyScopeTag>(a, b, c);
        CreateGraphEdge(b, c, hard: true);
        MarkRigidDirty();
        MarkAffectedBody<RigidBodyScopeTag>(oldBody);
        MarkAffectedEndpoint<RigidBodyScopeTag>(a);
        MarkAffectedEndpoint<RigidBodyScopeTag>(b);

        UpdateRigidLifecycleOnly();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(2));
        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(oldBody), Is.True);
        Assert.That(BodyContains(oldBody, b), Is.True);
        Assert.That(BodyContains(oldBody, c), Is.True);
        Assert.That(FindBodyContaining<RigidBodyScopeTag>(a), Is.Not.EqualTo(Entity.Null));
        Assert.That(FindBodyContaining<RigidBodyScopeTag>(a), Is.Not.EqualTo(oldBody));
        Assert.That(Count<BodySplitEvent<RigidBodyScopeTag>>(), Is.EqualTo(1));
    }

    [Test]
    public void RigidBodyLifecycle_GraphCreateRequestMergesAfterIncidentIndexRebuild()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        CreateManualBody<RigidBodyScopeTag>(a);
        CreateManualBody<RigidBodyScopeTag>(b);
        CreateGraphCreateRequest(a, b, hard: true);

        UpdateRigidGraphAndLifecycle();
        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        rigidOwnerIndexSystem.Update();
        DestroyTickPipelineEvents();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(1));
        Assert.That(entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(a).Body, Is.EqualTo(entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(b).Body));
    }

    [Test]
    public void RigidBodyLifecycle_RetagRemovingHardTagLocallySplitsOldBody()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var edge = CreateGraphEdge(a, b, hard: true);
        var oldBody = CreateManualBody<RigidBodyScopeTag>(a, b);
        CreateGraphRetagRequest(edge);

        UpdateRigidGraphAndLifecycle();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(2));
        Assert.That(FindBodyContaining<RigidBodyScopeTag>(a), Is.Not.EqualTo(Entity.Null));
        Assert.That(FindBodyContaining<RigidBodyScopeTag>(b), Is.Not.EqualTo(Entity.Null));
        Assert.That(FindBodyContaining<RigidBodyScopeTag>(a), Is.Not.EqualTo(FindBodyContaining<RigidBodyScopeTag>(b)));
        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(oldBody), Is.True);
        Assert.That(Count<BodySplitEvent<RigidBodyScopeTag>>(), Is.EqualTo(1));
    }

    [Test]
    public void RigidBodyLifecycle_LocalAffectedEndpointDestroyExcludesUnavailableEndpoint()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var body = CreateManualBody<RigidBodyScopeTag>(a, b);
        AddPendingDestroy(a);
        MarkRigidDirty();
        MarkAffectedEndpoint<RigidBodyScopeTag>(a);
        MarkAffectedBody<RigidBodyScopeTag>(body);

        UpdateRigidLifecycleOnly(TickPipelineFlags.Cleanup);

        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(body), Is.True);
        Assert.That(BodyContains(body, a), Is.False);
        Assert.That(BodyContains(body, b), Is.True);
        Assert.That(BodyMemberCount(body), Is.EqualTo(1));
    }

    [Test]
    public void RigidBodyLifecycle_IncidentEdgeWithoutScopeTagIsIgnored()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        CreateManualBody<RigidBodyScopeTag>(a);
        var bBody = CreateManualBody<RigidBodyScopeTag>(b);
        CreateGraphEdge(a, b, health: true);
        MarkRigidDirty();
        MarkAffectedSource<RigidBodyScopeTag>(a);

        UpdateRigidLifecycleOnly();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(2));
        Assert.That(entityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(bBody), Is.True);
        Assert.That(BodyContains(bBody, b), Is.True);
    }

    [Test]
    public void RigidBodyLifecycle_StaleIncidentEdgeIsIgnored()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        var stale = CreateGraphEdge(a, b, hard: true);
        AddIncident(a, stale);
        entityManager.DestroyEntity(stale);
        MarkRigidDirty();
        MarkAffectedSource<RigidBodyScopeTag>(a);

        UpdateRigidLifecycleOnly();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(1));
        var body = GetSingleBody<RigidBodyScopeTag>();
        Assert.That(BodyContains(body, a), Is.True);
        Assert.That(BodyContains(body, b), Is.False);
    }

    [Test]
    public void RigidBodyLifecycle_MissingAffectedSetFallsBackToFullReconcile()
    {
        var a = CreateRigidSource();
        var b = CreateRigidSource();
        CreateGraphEdge(a, b, hard: true);
        MarkRigidDirty();

        UpdateRigidLifecycleOnly();

        Assert.That(CountBodies<RigidBodyScopeTag>(), Is.EqualTo(1));
        var body = GetSingleBody<RigidBodyScopeTag>();
        Assert.That(BodyContains(body, a), Is.True);
        Assert.That(BodyContains(body, b), Is.True);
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

        AddIncident(a, edge);
        AddIncident(b, edge);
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
        EnsureDirty<RigidBodyScopeTag>();
    }

    private void EnsureDirty<TScope>()
        where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyDirtyTag<TScope>));

        if (!query.IsEmptyIgnoreFilter)
        {
            return;
        }

        var dirty = entityManager.CreateEntity();
        entityManager.AddComponentData(dirty, new BodyDirtyTag<TScope>());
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

    private void ClearDirty<TScope>() where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyDirtyTag<TScope>));
        using var dirty = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < dirty.Length; i++)
        {
            entityManager.DestroyEntity(dirty[i]);
        }
    }

    private void ClearAffected<TScope>() where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyAffectedSource<TScope>));
        using var affected = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < affected.Length; i++)
        {
            entityManager.DestroyEntity(affected[i]);
        }
    }

    private void UpdateRigidLifecycle(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        EnsureDirty<RigidBodyScopeTag>();
        CreateTickPipelineEvent(flags);
        rigidGraphDirtySystem.Update();
        graphLifecycleSystem.Update();
        graphIncidentIndexSystem.Update();
        rigidSourceDirtySystem.Update();
        rigidLifecycleSystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateHealthLifecycle(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        EnsureDirty<HealthBodyScopeTag>();
        CreateTickPipelineEvent(flags);
        healthGraphDirtySystem.Update();
        graphLifecycleSystem.Update();
        graphIncidentIndexSystem.Update();
        healthSourceDirtySystem.Update();
        healthLifecycleSystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateAllScopes(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        EnsureDirty<RigidBodyScopeTag>();
        EnsureDirty<HealthBodyScopeTag>();
        CreateTickPipelineEvent(flags);
        rigidGraphDirtySystem.Update();
        healthGraphDirtySystem.Update();
        graphLifecycleSystem.Update();
        graphIncidentIndexSystem.Update();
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
        graphIncidentIndexSystem.Update();
        rigidLifecycleSystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateHealthGraphAndLifecycle(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        CreateTickPipelineEvent(flags);
        healthGraphDirtySystem.Update();
        graphLifecycleSystem.Update();
        graphIncidentIndexSystem.Update();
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

    private void AddIncident(Entity endpoint, Entity edge)
    {
        var buffer = entityManager.HasBuffer<GraphIncidentEdge>(endpoint)
            ? entityManager.GetBuffer<GraphIncidentEdge>(endpoint)
            : entityManager.AddBuffer<GraphIncidentEdge>(endpoint);

        buffer.Add(new GraphIncidentEdge
        {
            Edge = edge
        });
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

    private int CountAffectedSetEntities<TScope>()
        where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyAffectedSource<TScope>));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private int CountOwnerAffectedSetEntities<TScope>()
        where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyMemberOwnerAffectedBody<TScope>));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private int CountAffectedSources<TScope>(Entity source)
        where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyAffectedSource<TScope>));
        using var entities = query.ToEntityArray(Allocator.Temp);
        var count = 0;

        for (int i = 0; i < entities.Length; i++)
        {
            var buffer = entityManager.GetBuffer<BodyAffectedSource<TScope>>(entities[i]);

            for (int j = 0; j < buffer.Length; j++)
            {
                if (buffer[j].Source == source)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private int CountAffectedEndpoints<TScope>(Entity endpoint)
        where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyAffectedEndpoint<TScope>));
        using var entities = query.ToEntityArray(Allocator.Temp);
        var count = 0;

        for (int i = 0; i < entities.Length; i++)
        {
            var buffer = entityManager.GetBuffer<BodyAffectedEndpoint<TScope>>(entities[i]);

            for (int j = 0; j < buffer.Length; j++)
            {
                if (buffer[j].Endpoint == endpoint)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private int CountAffectedEdges<TScope>(Entity edge)
        where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyAffectedEdge<TScope>));
        using var entities = query.ToEntityArray(Allocator.Temp);
        var count = 0;

        for (int i = 0; i < entities.Length; i++)
        {
            var buffer = entityManager.GetBuffer<BodyAffectedEdge<TScope>>(entities[i]);

            for (int j = 0; j < buffer.Length; j++)
            {
                if (buffer[j].Edge == edge)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private int CountAffectedBodies<TScope>(Entity body)
        where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyAffectedBody<TScope>));
        using var entities = query.ToEntityArray(Allocator.Temp);
        var count = 0;

        for (int i = 0; i < entities.Length; i++)
        {
            var buffer = entityManager.GetBuffer<BodyAffectedBody<TScope>>(entities[i]);

            for (int j = 0; j < buffer.Length; j++)
            {
                if (buffer[j].Body == body)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private int CountBodyMemberBuffers()
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyMember));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }
}

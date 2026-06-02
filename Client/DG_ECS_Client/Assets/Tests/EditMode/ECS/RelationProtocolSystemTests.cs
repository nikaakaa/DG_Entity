using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;

public sealed class RelationProtocolSystemTests
{
    private World world;
    private EntityManager entityManager;
    private RigidBodySourceCommandSystem rigidCommandSystem;
    private HealthBodySourceCommandSystem healthCommandSystem;
    private RigidBodySourceGrantRequestSystem rigidGrantRequestSystem;
    private RigidBodySourceReleaseRequestSystem rigidReleaseRequestSystem;
    private RigidBodySourceGrantResolutionSystem rigidGrantResolutionSystem;
    private GraphLifecycleSystem graphLifecycleSystem;
    private DeferredDestroySystem destroySystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("RelationProtocolSystemTests");
        entityManager = world.EntityManager;
        rigidCommandSystem = world.CreateSystemManaged<RigidBodySourceCommandSystem>();
        healthCommandSystem = world.CreateSystemManaged<HealthBodySourceCommandSystem>();
        rigidGrantRequestSystem = world.CreateSystemManaged<RigidBodySourceGrantRequestSystem>();
        rigidReleaseRequestSystem = world.CreateSystemManaged<RigidBodySourceReleaseRequestSystem>();
        rigidGrantResolutionSystem = world.CreateSystemManaged<RigidBodySourceGrantResolutionSystem>();
        graphLifecycleSystem = world.CreateSystemManaged<GraphLifecycleSystem>();
        destroySystem = world.CreateSystemManaged<DeferredDestroySystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void CrudAttach_CreatesTreeAttachRequestOnly()
    {
        var parent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);

        crud.Attach(parent, child);

        var request = GetSingleEntity<TreeAttachRequest>();
        var attach = entityManager.GetComponentData<TreeAttachRequest>(request);
        Assert.That(attach.Parent, Is.EqualTo(parent));
        Assert.That(attach.Child, Is.EqualTo(child));
        Assert.That(entityManager.HasComponent<TreeChild>(child), Is.False);
        Assert.That(Count<TreeDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void CrudDetach_CreatesTreeDetachRequestOnly()
    {
        var child = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);

        crud.Detach(child);

        var request = GetSingleEntity<TreeDetachRequest>();
        Assert.That(entityManager.GetComponentData<TreeDetachRequest>(request).Child, Is.EqualTo(child));
        Assert.That(Count<TreeDirtyTag>(), Is.EqualTo(0));
        Assert.That(Count<TreeDetachedEvent>(), Is.EqualTo(0));
    }

    [Test]
    public void CrudMoveSubtree_CreatesTreeMoveSubtreeRequestOnly()
    {
        var newParent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);

        crud.MoveSubtree(newParent, child);

        var request = GetSingleEntity<TreeMoveSubtreeRequest>();
        var move = entityManager.GetComponentData<TreeMoveSubtreeRequest>(request);
        Assert.That(move.NewParent, Is.EqualTo(newParent));
        Assert.That(move.Child, Is.EqualTo(child));
        Assert.That(entityManager.HasComponent<TreeChild>(child), Is.False);
        Assert.That(Count<TreeDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void CrudDestroySubtree_CreatesTreeDestroySubtreeRequestOnly()
    {
        var root = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);

        crud.DestroySubtree(root);

        var request = GetSingleEntity<TreeDestroySubtreeRequest>();
        Assert.That(entityManager.GetComponentData<TreeDestroySubtreeRequest>(request).Root, Is.EqualTo(root));
        Assert.That(Count<TreeSubtreeDestroyingEvent>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void CrudCreateEdgeWithGenericTag_CreatesGraphCreateRequestOnly()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);

        crud.CreateEdge(a, b).WithEdgeTag<HardEdgeTag>();

        var request = GetSingleEntity<GraphCreateRequest>();
        var create = entityManager.GetComponentData<GraphCreateRequest>(request);
        Assert.That(create.A, Is.EqualTo(a));
        Assert.That(create.B, Is.EqualTo(b));
        Assert.That(entityManager.HasComponent<HardEdgeTag>(request), Is.True);
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void CrudCreateRopeEdgeWithDefinition_CreatesGraphCreateRequestOnly()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);

        crud.CreateEdge(a, b)
            .WithEdgeTag<RopeEdgeTag>()
            .WithRopeDefinition(BehaviorRopeDefinitionRegistry.LengthTwoId);

        var request = GetSingleEntity<GraphCreateRequest>();
        var create = entityManager.GetComponentData<GraphCreateRequest>(request);
        var definition = entityManager.GetComponentData<RopeEdgeDefinitionRef>(request);
        Assert.That(create.A, Is.EqualTo(a));
        Assert.That(create.B, Is.EqualTo(b));
        Assert.That(entityManager.HasComponent<RopeEdgeTag>(request), Is.True);
        Assert.That(definition.DefinitionId.Value, Is.EqualTo(BehaviorRopeDefinitionRegistry.LengthTwoId.Value));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void CrudCreateForcedAdjacencyConstraintEdge_CreatesGraphCreateRequestOnly()
    {
        var endpointA = entityManager.CreateEntity();
        var endpointB = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);

        crud.CreateEdge(endpointA, endpointB).WithEdgeTag<ForcedAdjacencyConstraintEdgeTag>();

        var request = GetSingleEntity<GraphCreateRequest>();
        var create = entityManager.GetComponentData<GraphCreateRequest>(request);
        Assert.That(create.A, Is.EqualTo(endpointA));
        Assert.That(create.B, Is.EqualTo(endpointB));
        Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(request), Is.True);
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void GraphLifecycle_CreatesRopeEdgeWithDefinitionFromProtocolRequest()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);
        crud.CreateEdge(a, b)
            .WithEdgeTag<RopeEdgeTag>()
            .WithRopeDefinition(BehaviorRopeDefinitionRegistry.LengthTwoId);

        UpdateGraphLifecycle();

        var edge = GetSingleEntity<GraphEdge>();
        var graphEdge = entityManager.GetComponentData<GraphEdge>(edge);
        var definition = entityManager.GetComponentData<RopeEdgeDefinitionRef>(edge);
        Assert.That(graphEdge.A, Is.EqualTo(a));
        Assert.That(graphEdge.B, Is.EqualTo(b));
        Assert.That(entityManager.HasComponent<RopeEdgeTag>(edge), Is.True);
        Assert.That(definition.DefinitionId.Value, Is.EqualTo(BehaviorRopeDefinitionRegistry.LengthTwoId.Value));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void GraphLifecycle_RopeEdgeWithoutDefinitionRemainsValid()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        new RelationCrud(entityManager).CreateEdge(a, b).WithEdgeTag<RopeEdgeTag>();

        UpdateGraphLifecycle();

        var edge = GetSingleEntity<GraphEdge>();
        Assert.That(entityManager.HasComponent<RopeEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<RopeEdgeDefinitionRef>(edge), Is.False);
        Assert.That(BehaviorRopeDefinitionRegistry.Resolve(default).Id.Value, Is.EqualTo(BehaviorRopeDefinitionRegistry.DefaultId.Value));
    }

    [Test]
    public void GraphLifecycle_InvalidEndpointDoesNotCreateGraphEdge()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        entityManager.DestroyEntity(b);
        new RelationCrud(entityManager).CreateEdge(a, b).WithEdgeTag<RopeEdgeTag>();

        UpdateGraphLifecycle();

        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void ProtocolRopeEdge_DoesNotRequireRopeableTag()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();

        new RelationCrud(entityManager).CreateEdge(a, b).WithEdgeTag<RopeEdgeTag>();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<RopeableTag>(a), Is.False);
        Assert.That(entityManager.HasComponent<RopeableTag>(b), Is.False);
    }

    [Test]
    public void CrudRetagEdgeWithGenericTag_CreatesGraphRetagRequestOnly()
    {
        var edge = CreateGraphEdge(hard: true, health: true);
        var crud = new RelationCrud(entityManager);

        crud.RetagEdge(edge).WithEdgeTag<HardEdgeTag>();

        var request = GetSingleEntity<GraphRetagRequest>();
        Assert.That(entityManager.GetComponentData<GraphRetagRequest>(request).Edge, Is.EqualTo(edge));
        Assert.That(entityManager.HasComponent<HardEdgeTag>(request), Is.True);
        Assert.That(entityManager.HasComponent<HealthEdgeTag>(request), Is.False);
        Assert.That(entityManager.HasComponent<HealthEdgeTag>(edge), Is.True);
    }

    [Test]
    public void CrudDestroyEdge_CreatesGraphDestroyRequestOnly()
    {
        var edge = CreateGraphEdge();
        var crud = new RelationCrud(entityManager);

        crud.DestroyEdge(edge);

        var request = GetSingleEntity<GraphDestroyRequest>();
        Assert.That(entityManager.GetComponentData<GraphDestroyRequest>(request).Edge, Is.EqualTo(edge));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<PendingDestroy>(edge), Is.False);
    }

    [Test]
    public void CrudDestroyRopeEdge_CreatesGraphDestroyRequestOnly()
    {
        var edge = CreateGraphEdge(rope: true);
        var crud = new RelationCrud(entityManager);

        crud.DestroyEdge(edge);

        var request = GetSingleEntity<GraphDestroyRequest>();
        Assert.That(entityManager.GetComponentData<GraphDestroyRequest>(request).Edge, Is.EqualTo(edge));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<GraphEdge>(edge), Is.True);
        Assert.That(entityManager.HasComponent<RopeEdgeTag>(edge), Is.True);
    }

    [Test]
    public void CrudDestroyForcedAdjacencyConstraintEdge_CreatesGraphDestroyRequestOnly()
    {
        var edge = CreateGraphEdge(forcedAdjacency: true);
        var crud = new RelationCrud(entityManager);

        crud.DestroyEdge(edge);

        var request = GetSingleEntity<GraphDestroyRequest>();
        Assert.That(entityManager.GetComponentData<GraphDestroyRequest>(request).Edge, Is.EqualTo(edge));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<GraphEdge>(edge), Is.True);
        Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(edge), Is.True);
    }

    [Test]
    public void CrudDeclareBodySource_CreatesDeclareRequestOnly()
    {
        var source = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);

        crud.DeclareBodySource<RigidBodyScopeTag>(source);

        var request = GetSingleEntity<BodySourceDeclareRequest<RigidBodyScopeTag>>();
        Assert.That(entityManager.GetComponentData<BodySourceDeclareRequest<RigidBodyScopeTag>>(request).Source, Is.EqualTo(source));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.False);
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void RigidDeclareRequest_ActiveGameplayWritesSourceAndDirty()
    {
        var source = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);
        crud.DeclareBodySource<RigidBodyScopeTag>(source);

        UpdateRigidCommand();

        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.True);
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(Count<BodySourceDeclareRequest<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void RigidDeclareRequest_RecordsAffectedSource()
    {
        var source = entityManager.CreateEntity();
        new RelationCrud(entityManager).DeclareBodySource<RigidBodyScopeTag>(source);

        UpdateRigidCommand();

        Assert.That(CountAffectedSources<RigidBodyScopeTag>(source), Is.EqualTo(1));
        Assert.That(CountAffectedSetEntities<HealthBodyScopeTag>(), Is.EqualTo(0));
    }

    [Test]
    public void RigidDeclareRequest_WaitsWithoutActiveGameplay()
    {
        var source = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);
        crud.DeclareBodySource<RigidBodyScopeTag>(source);

        UpdateRigidCommand(TickPipelineFlags.Cleanup);

        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.False);
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<BodySourceDeclareRequest<RigidBodyScopeTag>>(), Is.EqualTo(1));
    }

    [Test]
    public void RigidDeclareRequest_PendingTargetIsConsumedWithoutSource()
    {
        var source = entityManager.CreateEntity();
        entityManager.AddComponentData(source, new PendingDestroy());
        var crud = new RelationCrud(entityManager);
        crud.DeclareBodySource<RigidBodyScopeTag>(source);

        UpdateRigidCommand();

        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.False);
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<BodySourceDeclareRequest<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void RigidDeclareRequest_MissingTargetIsConsumedWithoutSource()
    {
        var source = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);
        crud.DeclareBodySource<RigidBodyScopeTag>(source);
        entityManager.DestroyEntity(source);

        UpdateRigidCommand();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<BodySourceDeclareRequest<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void RigidRevokeRequest_RemovesSourceAndMarksDirty()
    {
        var source = entityManager.CreateEntity();
        entityManager.AddComponentData(source, new BodySourceTag<RigidBodyScopeTag>());
        var crud = new RelationCrud(entityManager);

        crud.RevokeBodySource<RigidBodyScopeTag>(source);
        UpdateRigidCommand();

        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.False);
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(Count<BodySourceRevokeRequest<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void RigidRevokeRequest_RecordsAffectedSourceAndOldBody()
    {
        var source = entityManager.CreateEntity();
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(source, new BodySourceTag<RigidBodyScopeTag>());
        entityManager.AddComponentData(source, new BodyMemberOwner<RigidBodyScopeTag>
        {
            Body = body,
            IsAmbiguous = 0
        });

        new RelationCrud(entityManager).RevokeBodySource<RigidBodyScopeTag>(source);
        UpdateRigidCommand();

        Assert.That(CountAffectedSources<RigidBodyScopeTag>(source), Is.EqualTo(1));
        Assert.That(CountAffectedBodies<RigidBodyScopeTag>(body), Is.EqualTo(1));
    }

    [Test]
    public void RigidRevokeRequest_PendingTargetIsConsumedWithoutRemovingSource()
    {
        var source = entityManager.CreateEntity();
        entityManager.AddComponentData(source, new BodySourceTag<RigidBodyScopeTag>());
        entityManager.AddComponentData(source, new PendingDestroy());
        var crud = new RelationCrud(entityManager);

        crud.RevokeBodySource<RigidBodyScopeTag>(source);
        UpdateRigidCommand();

        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.True);
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<BodySourceRevokeRequest<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void RigidRevokeRequest_MissingTargetIsConsumedWithoutDirty()
    {
        var source = entityManager.CreateEntity();
        entityManager.AddComponentData(source, new BodySourceTag<RigidBodyScopeTag>());
        var crud = new RelationCrud(entityManager);
        crud.RevokeBodySource<RigidBodyScopeTag>(source);
        entityManager.DestroyEntity(source);

        UpdateRigidCommand();

        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<BodySourceRevokeRequest<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void DeclareAndRevoke_DoNotWriteBodyMember()
    {
        var source = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);

        crud.DeclareBodySource<RigidBodyScopeTag>(source);
        UpdateRigidCommand();
        crud.RevokeBodySource<RigidBodyScopeTag>(source);
        UpdateRigidCommand();

        Assert.That(CountBodyMemberBuffers(), Is.EqualTo(0));
        Assert.That(Count<BodyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void GrantBodySource_CreatesGrantRequestOnly()
    {
        var source = entityManager.CreateEntity();
        var key = new BodySourceGrantKey { Value = 1 };
        var crud = new RelationCrud(entityManager);

        crud.GrantBodySource<RigidBodyScopeTag>(source, key);

        var request = GetSingleEntity<BodySourceGrantRequest<RigidBodyScopeTag>>();
        var grant = entityManager.GetComponentData<BodySourceGrantRequest<RigidBodyScopeTag>>(request);
        Assert.That(grant.Source, Is.EqualTo(source));
        Assert.That(grant.Key.Value, Is.EqualTo(key.Value));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.False);
        Assert.That(CountBodyMemberBuffers(), Is.EqualTo(0));
    }

    [Test]
    public void RigidGrantRequest_ActiveGameplayCreatesGrantOnly()
    {
        var source = entityManager.CreateEntity();
        new RelationCrud(entityManager).GrantBodySource<RigidBodyScopeTag>(source, new BodySourceGrantKey { Value = 1 });

        UpdateRigidGrantRequest();

        var grantEntity = GetSingleEntity<BodySourceGrant<RigidBodyScopeTag>>();
        var grant = entityManager.GetComponentData<BodySourceGrant<RigidBodyScopeTag>>(grantEntity);
        Assert.That(grant.Source, Is.EqualTo(source));
        Assert.That(grant.Key.Value, Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.False);
        Assert.That(CountBodyMemberBuffers(), Is.EqualTo(0));
    }

    [Test]
    public void RigidGrantRequest_WaitsWithoutActiveGameplay()
    {
        var source = entityManager.CreateEntity();
        new RelationCrud(entityManager).GrantBodySource<RigidBodyScopeTag>(source, new BodySourceGrantKey { Value = 1 });

        UpdateRigidGrantRequest(TickPipelineFlags.Cleanup);

        Assert.That(Count<BodySourceGrant<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<BodySourceGrantRequest<RigidBodyScopeTag>>(), Is.EqualTo(1));
    }

    [Test]
    public void RigidReleaseRequest_RemovesOnlyMatchingGrant()
    {
        var source = entityManager.CreateEntity();
        AddGrant(source, 1);
        AddGrant(source, 2);
        new RelationCrud(entityManager).ReleaseBodySource<RigidBodyScopeTag>(source, new BodySourceGrantKey { Value = 1 });

        UpdateRigidReleaseRequest();

        Assert.That(Count<BodySourceGrant<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(HasGrant(source, 2), Is.True);
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.False);
    }

    [Test]
    public void RigidGrantResolution_FirstGrantDeclaresSource()
    {
        var source = entityManager.CreateEntity();
        AddGrant(source, 1);

        UpdateRigidGrantResolution();

        Assert.That(GetSingleRequest<BodySourceDeclareRequest<RigidBodyScopeTag>>().Source, Is.EqualTo(source));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.False);
        Assert.That(CountBodyMemberBuffers(), Is.EqualTo(0));
    }

    [Test]
    public void RigidGrantResolution_RemainingGrantPreventsRevoke()
    {
        var source = entityManager.CreateEntity();
        entityManager.AddComponentData(source, new BodySourceTag<RigidBodyScopeTag>());
        entityManager.AddComponentData(source, new BodySourceManagedByGrants<RigidBodyScopeTag>());
        AddGrant(source, 2);

        UpdateRigidGrantResolution();

        Assert.That(Count<BodySourceRevokeRequest<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.True);
    }

    [Test]
    public void RigidGrantResolution_LastManagedGrantReleasesSource()
    {
        var source = entityManager.CreateEntity();
        entityManager.AddComponentData(source, new BodySourceTag<RigidBodyScopeTag>());
        entityManager.AddComponentData(source, new BodySourceManagedByGrants<RigidBodyScopeTag>());

        UpdateRigidGrantResolution();

        Assert.That(GetSingleRequest<BodySourceRevokeRequest<RigidBodyScopeTag>>().Source, Is.EqualTo(source));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.True);
    }

    [Test]
    public void RigidGrantResolution_DirectSourceWithoutManagedMarkerIsNotRevoked()
    {
        var source = entityManager.CreateEntity();
        entityManager.AddComponentData(source, new BodySourceTag<RigidBodyScopeTag>());

        UpdateRigidGrantResolution();

        Assert.That(Count<BodySourceRevokeRequest<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.True);
    }

    [Test]
    public void RigidGrantResolution_ScopedGrantDoesNotDeclareHealth()
    {
        var source = entityManager.CreateEntity();
        AddGrant(source, 1);

        UpdateRigidGrantResolution();

        Assert.That(Count<BodySourceDeclareRequest<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(Count<BodySourceDeclareRequest<HealthBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void HealthDeclare_DoesNotDirtyRigidScope()
    {
        var source = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);

        crud.DeclareBodySource<HealthBodyScopeTag>(source);
        UpdateHealthCommand();

        Assert.That(entityManager.HasComponent<BodySourceTag<HealthBodyScopeTag>>(source), Is.True);
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(source), Is.False);
        Assert.That(Count<BodyDirtyTag<HealthBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void CrudHelper_DoesNotWriteInternalDirtyTags()
    {
        var parent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();
        var source = entityManager.CreateEntity();
        var crud = new RelationCrud(entityManager);

        crud.Attach(parent, child);
        crud.DeclareBodySource<RigidBodyScopeTag>(source);

        Assert.That(Count<TreeDirtyTag>(), Is.EqualTo(0));
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void RetagBuilder_DeclaresFullSemanticSet()
    {
        var edge = CreateGraphEdge(hard: true, health: true);
        var crud = new RelationCrud(entityManager);

        crud.RetagEdge(edge).WithEdgeTag<HardEdgeTag>();
        UpdateGraphLifecycle();

        Assert.That(entityManager.HasComponent<HardEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<HealthEdgeTag>(edge), Is.False);
        Assert.That(Count<GraphRetagRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void GraphDestroy_StillUsesDeferredDestroy()
    {
        var edge = CreateGraphEdge(hard: true);
        var crud = new RelationCrud(entityManager);

        crud.DestroyEdge(edge);
        UpdateGraphLifecycle();

        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<PendingDestroy>(edge), Is.False);

        CreateSimulationTick(2);
        UpdateDestroy();

        Assert.That(entityManager.HasComponent<PendingDestroy>(edge), Is.True);
    }

    private Entity CreateGraphEdge(bool hard = false, bool health = false, bool rope = false, bool forcedAdjacency = false)
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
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

        if (rope)
        {
            entityManager.AddComponentData(edge, new RopeEdgeTag());
        }

        if (forcedAdjacency)
        {
            entityManager.AddComponentData(edge, new ForcedAdjacencyConstraintEdgeTag());
        }

        return edge;
    }

    private void UpdateRigidCommand(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        var tickEvent = CreateTickPipelineEvent(flags);
        rigidCommandSystem.Update();
        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateRigidGrantRequest(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        var tickEvent = CreateTickPipelineEvent(flags);
        rigidGrantRequestSystem.Update();
        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateRigidReleaseRequest(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        var tickEvent = CreateTickPipelineEvent(flags);
        rigidReleaseRequestSystem.Update();
        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateRigidGrantResolution(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        var tickEvent = CreateTickPipelineEvent(flags);
        rigidGrantResolutionSystem.Update();
        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateHealthCommand(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        var tickEvent = CreateTickPipelineEvent(flags);
        healthCommandSystem.Update();
        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateGraphLifecycle(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        var tickEvent = CreateTickPipelineEvent(flags);
        graphLifecycleSystem.Update();
        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateDestroy()
    {
        var tickEvent = CreateTickPipelineEvent(TickPipelineFlags.Cleanup);
        destroySystem.Update();
        entityManager.DestroyEntity(tickEvent);
    }

    private Entity CreateTickPipelineEvent(TickPipelineFlags flags)
    {
        var tickEvent = entityManager.CreateEntity();
        entityManager.AddComponentData(tickEvent, new TransientEventTag());
        entityManager.AddComponentData(tickEvent, new TickPipelineEvent
        {
            Flags = flags,
            SourceId = 0
        });
        return tickEvent;
    }

    private void CreateSimulationTick(uint value)
    {
        var tick = entityManager.CreateEntity();
        entityManager.AddComponentData(tick, new SimulationTick
        {
            Value = value
        });
    }

    private Entity GetSingleEntity<T>() where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private T GetSingleRequest<T>() where T : unmanaged, IComponentData
    {
        return entityManager.GetComponentData<T>(GetSingleEntity<T>());
    }

    private void AddGrant(Entity source, ulong key)
    {
        var grant = entityManager.CreateEntity();
        entityManager.AddComponentData(grant, new BodySourceGrant<RigidBodyScopeTag>
        {
            Source = source,
            Key = new BodySourceGrantKey { Value = key }
        });
    }

    private bool HasGrant(Entity source, ulong key)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodySourceGrant<RigidBodyScopeTag>));
        using var grants = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < grants.Length; i++)
        {
            var grant = entityManager.GetComponentData<BodySourceGrant<RigidBodyScopeTag>>(grants[i]);

            if (grant.Source == source && grant.Key.Value == key)
            {
                return true;
            }
        }

        return false;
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

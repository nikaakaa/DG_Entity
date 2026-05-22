using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;

public sealed class RelationLifecycleSystemTests
{
    private World world;
    private EntityManager entityManager;
    private RelationLifecycleSystem system;
    private RelationIncidentIndexBuildSystem incidentIndexSystem;
    private RelationGroupDirtyFromDestroySystem relationGroupDirtyFromDestroySystem;
    private RelationGroupCacheBuildSystem relationGroupCacheBuildSystem;
    private DeferredDestroySystem destroySystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("RelationLifecycleSystemTests");
        entityManager = world.EntityManager;
        system = world.CreateSystemManaged<RelationLifecycleSystem>();
        incidentIndexSystem = world.CreateSystemManaged<RelationIncidentIndexBuildSystem>();
        relationGroupDirtyFromDestroySystem = world.CreateSystemManaged<RelationGroupDirtyFromDestroySystem>();
        relationGroupCacheBuildSystem = world.CreateSystemManaged<RelationGroupCacheBuildSystem>();
        destroySystem = world.CreateSystemManaged<DeferredDestroySystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void CreateRequest_CreatesEdgeWithRelationTags()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();

        CreateRelationRequest(a, b, hard: true, deleteBoundary: true);
        UpdateTick();

        var edge = GetSingleEntity<RelationEdge>();
        var relation = entityManager.GetComponentData<RelationEdge>(edge);

        Assert.That(relation.A, Is.EqualTo(a));
        Assert.That(relation.B, Is.EqualTo(b));
        Assert.That(entityManager.HasComponent<HardRelationTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<DeleteBoundaryRelationTag>(edge), Is.True);
        Assert.That(Count<RelationCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationEdge_CanCarryMultipleRelationTags()
    {
        var edge = CreateRelationEdge(hard: true, deleteBoundary: true);

        Assert.That(entityManager.HasComponent<HardRelationTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<DeleteBoundaryRelationTag>(edge), Is.True);
    }

    [Test]
    public void CreateRequest_ConsumesInvalidEndpointRequest()
    {
        var b = entityManager.CreateEntity();

        CreateRelationRequest(Entity.Null, b, hard: true);
        UpdateTick();

        Assert.That(Count<RelationCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<RelationEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void CreateRequest_ConsumesSelfLoopRequest()
    {
        var a = entityManager.CreateEntity();

        CreateRelationRequest(a, a, hard: true);
        UpdateTick();

        Assert.That(Count<RelationCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<RelationEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void CreateRequest_ConsumesPendingEndpointRequest()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        AddPendingDestroy(a);

        CreateRelationRequest(a, b, hard: true);
        UpdateTick();

        Assert.That(Count<RelationCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<RelationEdge>(), Is.EqualTo(0));
        Assert.That(Count<RigidRelationGroupDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void IncidentIndex_AddsEdgeToBothEndpointBuffers()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var edge = CreateRelationEdge(a, b, hard: true);

        UpdateIncidentIndex();

        Assert.That(BufferContains(a, edge), Is.True);
        Assert.That(BufferContains(b, edge), Is.True);
    }

    [Test]
    public void IncidentIndex_ReplacesStaleBuffers()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var stale = entityManager.CreateEntity();
        var edge = CreateRelationEdge(a, b, deleteBoundary: true);
        entityManager.AddBuffer<RelationIncidentEdge>(a).Add(new RelationIncidentEdge { Edge = stale });

        UpdateIncidentIndex();

        Assert.That(IncidentCount(a), Is.EqualTo(1));
        Assert.That(BufferContains(a, edge), Is.True);
        Assert.That(BufferContains(a, stale), Is.False);
    }

    [Test]
    public void IncidentIndex_SkipsPendingDestroyEdge()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var edge = CreateRelationEdge(a, b, hard: true);
        AddPendingDestroy(edge);

        UpdateIncidentIndex();

        Assert.That(IncidentCount(a), Is.EqualTo(0));
        Assert.That(IncidentCount(b), Is.EqualTo(0));
    }

    [Test]
    public void IncidentIndex_SkipsEdgeWhenEndpointIsPendingDestroy()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        CreateRelationEdge(a, b, hard: true);
        AddPendingDestroy(a);

        UpdateIncidentIndex();

        Assert.That(IncidentCount(a), Is.EqualTo(0));
        Assert.That(IncidentCount(b), Is.EqualTo(0));
    }

    [Test]
    public void IncidentIndex_WaitsForActiveGameplayOrCleanupFlag()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var edge = CreateRelationEdge(a, b, hard: true);

        UpdateIncidentIndex(TickPipelineFlags.PassiveSimulation);

        Assert.That(IncidentCount(a), Is.EqualTo(0));
        Assert.That(IncidentCount(b), Is.EqualTo(0));

        UpdateIncidentIndex(TickPipelineFlags.Cleanup);

        Assert.That(BufferContains(a, edge), Is.True);
        Assert.That(BufferContains(b, edge), Is.True);
    }

    [Test]
    public void DestroyRequest_EnqueuesDeferredDestroyForRelationEdge()
    {
        var edge = CreateRelationEdge(hard: true);

        CreateDestroyRequest(edge);
        UpdateTick();

        Assert.That(entityManager.Exists(edge), Is.True);
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        Assert.That(Count<RelationDestroyRequest>(), Is.EqualTo(0));

        CreateSimulationTick(12);
        UpdateCleanupTick();

        Assert.That(entityManager.Exists(edge), Is.True);
        Assert.That(entityManager.HasComponent<PendingDestroy>(edge), Is.True);
        Assert.That(entityManager.GetComponentData<PendingDestroy>(edge).Reason.ToString(), Is.EqualTo("RelationEdge"));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void DestroyRequest_ConsumesMissingEdgeRequest()
    {
        var missingEdge = entityManager.CreateEntity();
        entityManager.DestroyEntity(missingEdge);

        CreateDestroyRequest(missingEdge);
        UpdateTick();

        Assert.That(Count<RelationDestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<RelationEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void DestroyRequest_ConsumesPendingEdgeRequestWithoutCreatingDestroyRequest()
    {
        var edge = CreateRelationEdge(hard: true);
        AddPendingDestroy(edge);

        CreateDestroyRequest(edge);
        UpdateTick();

        Assert.That(Count<RelationDestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationRetagRequest_UpdatesTagsWithoutChangingEndpoints()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var edge = CreateRelationEdge(a, b, hard: true);

        CreateRetagRequest(edge, deleteBoundary: true);
        UpdateTick();

        var relation = entityManager.GetComponentData<RelationEdge>(edge);

        Assert.That(relation.A, Is.EqualTo(a));
        Assert.That(relation.B, Is.EqualTo(b));
        Assert.That(entityManager.HasComponent<HardRelationTag>(edge), Is.False);
        Assert.That(entityManager.HasComponent<DeleteBoundaryRelationTag>(edge), Is.True);
        Assert.That(Count<RelationRetagRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationRetagRequest_MarksRigidGroupDirtyWhenHardTagChanges()
    {
        var edge = CreateRelationEdge(deleteBoundary: true);

        CreateRetagRequest(edge, hard: true);
        UpdateTick();

        Assert.That(Count<RigidRelationGroupDirtyTag>(), Is.EqualTo(1));
    }

    [Test]
    public void RelationRetagRequest_DoesNotMarkDirtyWhenOnlyNonGroupTagsChange()
    {
        var edge = CreateRelationEdge(hard: true);

        CreateRetagRequest(edge, hard: true, deleteBoundary: true);
        UpdateTick();

        Assert.That(Count<RigidRelationGroupDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationRetagRequest_ConsumesMissingEdgeRequestWithoutCreatingEdge()
    {
        var missingEdge = entityManager.CreateEntity();
        entityManager.DestroyEntity(missingEdge);

        CreateRetagRequest(missingEdge, hard: true);
        UpdateTick();

        Assert.That(Count<RelationRetagRequest>(), Is.EqualTo(0));
        Assert.That(Count<RelationEdge>(), Is.EqualTo(0));
        Assert.That(Count<RigidRelationGroupDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationRetagRequest_ConsumesPendingEdgeRequestWithoutChangingTags()
    {
        var edge = CreateRelationEdge(hard: true);
        AddPendingDestroy(edge);

        CreateRetagRequest(edge, deleteBoundary: true);
        UpdateTick();

        Assert.That(Count<RelationRetagRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<HardRelationTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<DeleteBoundaryRelationTag>(edge), Is.False);
        Assert.That(Count<RigidRelationGroupDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationRetagRequest_ConsumesMalformedEdgeWithoutChangingTags()
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new HardRelationTag());

        CreateRetagRequest(edge, deleteBoundary: true);
        UpdateTick();

        Assert.That(Count<RelationRetagRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<HardRelationTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<DeleteBoundaryRelationTag>(edge), Is.False);
        Assert.That(Count<RigidRelationGroupDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationGroupCache_StoresMembersOnRigidGroupEntity()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var group = entityManager.CreateEntity();
        entityManager.AddComponentData(group, new RelationGroup());
        entityManager.AddComponentData(group, new RigidRelationGroupTag());
        var members = entityManager.AddBuffer<RelationGroupMember>(group);

        members.Add(new RelationGroupMember { Member = a });
        members.Add(new RelationGroupMember { Member = b });

        Assert.That(entityManager.HasComponent<RelationGroup>(group), Is.True);
        Assert.That(entityManager.HasComponent<RigidRelationGroupTag>(group), Is.True);
        Assert.That(entityManager.HasBuffer<RelationGroupMember>(group), Is.True);
        Assert.That(members.Length, Is.EqualTo(2));
        Assert.That(members[0].Member, Is.EqualTo(a));
        Assert.That(members[1].Member, Is.EqualTo(b));
    }

    [Test]
    public void RelationLifecycle_DoesNotGenerateRelationGroupBeforeTickEndBuilder()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        entityManager.AddComponentData(b, new TreeChild { Parent = a, NextSibling = Entity.Null });
        CreateRelationRequest(a, b, hard: true);

        UpdateTick();

        Assert.That(Count<RelationGroup>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationGroupCacheBuildSystem_CreatesGroupFromCreatedHardRelations()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();

        CreateRelationRequest(a, b, hard: true);
        UpdateTick();
        UpdateRelationGroupCache();

        var group = GetSingleEntity<RigidRelationGroupTag>();
        Assert.That(GroupContains(group, a), Is.True);
        Assert.That(GroupContains(group, b), Is.True);
        Assert.That(Count<RigidRelationGroupDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationLifecycle_DoesNotMarkGroupDirtyForNonGroupTags()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();

        CreateRelationRequest(a, b, structure: true, deleteBoundary: true);
        UpdateTick();

        Assert.That(Count<RigidRelationGroupDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationGroupCacheBuildSystem_RebuildsConnectedComponents()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var c = entityManager.CreateEntity();

        CreateRelationRequest(a, b, hard: true);
        CreateRelationRequest(b, c, hard: true);
        UpdateTick();
        UpdateRelationGroupCache();

        var group = GetSingleEntity<RigidRelationGroupTag>();
        Assert.That(GroupMemberCount(group), Is.EqualTo(3));
        Assert.That(GroupContains(group, a), Is.True);
        Assert.That(GroupContains(group, b), Is.True);
        Assert.That(GroupContains(group, c), Is.True);
    }

    [Test]
    public void RelationGroupCacheBuildSystem_WaitsWithoutDirty()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var group = entityManager.CreateEntity();
        entityManager.AddComponentData(group, new RelationGroup());
        entityManager.AddComponentData(group, new RigidRelationGroupTag());
        entityManager.AddBuffer<RelationGroupMember>(group).Add(new RelationGroupMember { Member = a });
        CreateRelationEdge(a, b, hard: true);

        UpdateRelationGroupCache();

        Assert.That(entityManager.Exists(group), Is.True);
        Assert.That(GroupMemberCount(group), Is.EqualTo(1));
    }

    [Test]
    public void RelationGroupCacheBuildSystem_RebuildsRigidGroupsFromHardRelations()
    {
        var rigidA = entityManager.CreateEntity();
        var rigidB = entityManager.CreateEntity();
        var ignoredA = entityManager.CreateEntity();
        var ignoredB = entityManager.CreateEntity();
        CreateRelationEdge(rigidA, rigidB, hard: true);
        CreateRelationEdge(ignoredA, ignoredB, deleteBoundary: true);
        MarkRigidRelationGroupDirty();
        UpdateRelationGroupCache();

        var rigidGroup = GetSingleEntity<RigidRelationGroupTag>();
        Assert.That(Count<RelationGroup>(), Is.EqualTo(1));
        Assert.That(GroupContains(rigidGroup, rigidA), Is.True);
        Assert.That(GroupContains(rigidGroup, rigidB), Is.True);
        Assert.That(GroupContains(rigidGroup, ignoredA), Is.False);
        Assert.That(GroupContains(rigidGroup, ignoredB), Is.False);
    }

    [Test]
    public void RelationRetagRequest_RebuildsGroupsWhenHardRelationChanges()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var edge = CreateRelationEdge(a, b, deleteBoundary: true);

        CreateRetagRequest(edge, hard: true, deleteBoundary: true);
        UpdateTick();
        UpdateRelationGroupCache();

        var group = GetSingleEntity<RigidRelationGroupTag>();
        Assert.That(GroupContains(group, a), Is.True);
        Assert.That(GroupContains(group, b), Is.True);
    }

    [Test]
    public void RelationGroupCacheBuildSystem_DoesNotCreateGroupFromTreeMembershipAlone()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        entityManager.AddComponentData(b, new TreeChild { Parent = a, NextSibling = Entity.Null });
        MarkRigidRelationGroupDirty();

        UpdateRelationGroupCache();

        Assert.That(Count<RelationGroup>(), Is.EqualTo(0));
        Assert.That(Count<RigidRelationGroupDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationGroupCacheBuildSystem_SkipsMalformedRelationEdges()
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new HardRelationTag());
        MarkRigidRelationGroupDirty();

        UpdateRelationGroupCache();

        Assert.That(Count<RelationGroup>(), Is.EqualTo(0));
        Assert.That(Count<RigidRelationGroupDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationGroupCacheBuildSystem_SkipsPendingDestroyEdges()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var edge = CreateRelationEdge(a, b, hard: true);
        MarkRigidRelationGroupDirty();
        UpdateRelationGroupCache();

        Assert.That(Count<RelationGroup>(), Is.EqualTo(1));

        AddPendingDestroy(edge);
        MarkRigidRelationGroupDirty();
        UpdateRelationGroupCache();

        Assert.That(Count<RelationGroup>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationGroupDirtyFromDestroySystem_MarksDirtyWhenHardRelationEdgeBecomesPendingDestroy()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var edge = CreateRelationEdge(a, b, hard: true);
        MarkRigidRelationGroupDirty();
        UpdateRelationGroupCache();

        Assert.That(Count<RelationGroup>(), Is.EqualTo(1));

        CreateSimulationTick(12);
        CreateDestroyRequest(edge);
        UpdateTick();
        UpdateCleanupSystems();

        Assert.That(Count<RelationGroup>(), Is.EqualTo(0));
        Assert.That(Count<RigidRelationGroupDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationGroupDirtyFromDestroySystem_MergesDirtyFromMultipleDestroyingEvents()
    {
        var firstA = entityManager.CreateEntity();
        var firstB = entityManager.CreateEntity();
        var secondA = entityManager.CreateEntity();
        var secondB = entityManager.CreateEntity();
        var firstEdge = CreateRelationEdge(firstA, firstB, hard: true);
        var secondEdge = CreateRelationEdge(secondA, secondB, hard: true);
        MarkRigidRelationGroupDirty();
        UpdateRelationGroupCache();

        Assert.That(Count<RelationGroup>(), Is.EqualTo(2));

        CreateSimulationTick(20);
        CreateDestroyRequest(firstEdge);
        CreateDestroyRequest(secondEdge);
        UpdateTick();
        UpdateCleanupSystems();

        Assert.That(Count<RelationGroup>(), Is.EqualTo(0));
        Assert.That(Count<RigidRelationGroupDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void LifecycleSystem_WaitsForActiveGameplayFlag()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        CreateRelationRequest(a, b, hard: true);

        system.Update();

        Assert.That(Count<RelationCreateRequest>(), Is.EqualTo(1));
        Assert.That(Count<RelationEdge>(), Is.EqualTo(0));

        UpdateTick(TickPipelineFlags.Cleanup);

        Assert.That(Count<RelationCreateRequest>(), Is.EqualTo(1));
        Assert.That(Count<RelationEdge>(), Is.EqualTo(0));

        UpdateTick();

        Assert.That(Count<RelationCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<RelationEdge>(), Is.EqualTo(1));
    }

    private Entity CreateRelationEdge(
        bool structure = false,
        bool hard = false,
        bool deleteBoundary = false)
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        return CreateRelationEdge(a, b, structure, hard, deleteBoundary);
    }

    private Entity CreateRelationEdge(
        Entity a,
        Entity b,
        bool structure = false,
        bool hard = false,
        bool deleteBoundary = false)
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new RelationEdge
        {
            A = a,
            B = b
        });
        AddRelationTags(edge, structure, hard, deleteBoundary);
        return edge;
    }

    private void AddPendingDestroy(Entity entity)
    {
        entityManager.AddComponentData(entity, new PendingDestroy
        {
            RequestedTick = 0
        });
    }

    private void CreateRelationRequest(
        Entity a,
        Entity b,
        bool structure = false,
        bool hard = false,
        bool deleteBoundary = false)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new RelationCreateRequest
        {
            A = a,
            B = b
        });
        AddRelationTags(request, structure, hard, deleteBoundary);
    }

    private void CreateDestroyRequest(Entity edge)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new RelationDestroyRequest
        {
            Edge = edge
        });
    }

    private void CreateRetagRequest(
        Entity edge,
        bool structure = false,
        bool hard = false,
        bool deleteBoundary = false)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new RelationRetagRequest
        {
            Edge = edge
        });
        AddRelationTags(request, structure, hard, deleteBoundary);
    }

    private void AddRelationTags(
        Entity entity,
        bool structure,
        bool hard,
        bool deleteBoundary)
    {
        if (structure)
        {
            entityManager.AddComponentData(entity, new StructureRelationTag());
        }

        if (hard)
        {
            entityManager.AddComponentData(entity, new HardRelationTag());
        }

        if (deleteBoundary)
        {
            entityManager.AddComponentData(entity, new DeleteBoundaryRelationTag());
        }
    }

    private void UpdateTick(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        var tickEvent = entityManager.CreateEntity();
        entityManager.AddComponentData(tickEvent, new TransientEventTag());
        entityManager.AddComponentData(tickEvent, new TickPipelineEvent
        {
            Flags = flags
        });

        system.Update();

        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateCleanupTick()
    {
        var tickEvent = entityManager.CreateEntity();
        entityManager.AddComponentData(tickEvent, new TransientEventTag());
        entityManager.AddComponentData(tickEvent, new TickPipelineEvent
        {
            Flags = TickPipelineFlags.Cleanup
        });

        destroySystem.Update();

        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateIncidentIndex(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        var tickEvent = entityManager.CreateEntity();
        entityManager.AddComponentData(tickEvent, new TransientEventTag());
        entityManager.AddComponentData(tickEvent, new TickPipelineEvent
        {
            Flags = flags
        });

        incidentIndexSystem.Update();

        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateRelationGroupCache(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        var tickEvent = entityManager.CreateEntity();
        entityManager.AddComponentData(tickEvent, new TransientEventTag());
        entityManager.AddComponentData(tickEvent, new TickPipelineEvent
        {
            Flags = flags
        });

        relationGroupCacheBuildSystem.Update();

        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateCleanupSystems()
    {
        var tickEvent = entityManager.CreateEntity();
        entityManager.AddComponentData(tickEvent, new TransientEventTag());
        entityManager.AddComponentData(tickEvent, new TickPipelineEvent
        {
            Flags = TickPipelineFlags.Cleanup
        });

        destroySystem.Update();
        relationGroupDirtyFromDestroySystem.Update();
        relationGroupCacheBuildSystem.Update();

        entityManager.DestroyEntity(tickEvent);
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

    private int Count<T>() where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private int IncidentCount(Entity entity)
    {
        if (!entityManager.HasBuffer<RelationIncidentEdge>(entity))
        {
            return 0;
        }

        return entityManager.GetBuffer<RelationIncidentEdge>(entity).Length;
    }

    private int GroupMemberCount(Entity group)
    {
        if (!entityManager.HasBuffer<RelationGroupMember>(group))
        {
            return 0;
        }

        return entityManager.GetBuffer<RelationGroupMember>(group).Length;
    }

    private bool GroupContains(Entity group, Entity member)
    {
        if (!entityManager.HasBuffer<RelationGroupMember>(group))
        {
            return false;
        }

        var buffer = entityManager.GetBuffer<RelationGroupMember>(group);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Member == member)
            {
                return true;
            }
        }

        return false;
    }

    private void MarkRigidRelationGroupDirty()
    {
        using var query = entityManager.CreateEntityQuery(typeof(RigidRelationGroupDirtyTag));

        if (!query.IsEmptyIgnoreFilter)
        {
            return;
        }

        var dirty = entityManager.CreateEntity();
        entityManager.AddComponentData(dirty, new RigidRelationGroupDirtyTag());
    }

    private bool BufferContains(Entity entity, Entity edge)
    {
        if (!entityManager.HasBuffer<RelationIncidentEdge>(entity))
        {
            return false;
        }

        var buffer = entityManager.GetBuffer<RelationIncidentEdge>(entity);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Edge == edge)
            {
                return true;
            }
        }

        return false;
    }
}

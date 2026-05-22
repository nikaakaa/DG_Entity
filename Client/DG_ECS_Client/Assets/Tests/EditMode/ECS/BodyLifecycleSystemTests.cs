using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BodyLifecycleSystemTests
{
    private World world;
    private EntityManager entityManager;
    private RelationLifecycleSystem relationLifecycleSystem;
    private RelationBodySourceDirtySystem bodySourceDirtySystem;
    private RelationBodyDirtyFromDestroySystem bodyDirtyFromDestroySystem;
    private RelationBodyLifecycleSystem bodyLifecycleSystem;
    private DeferredDestroySystem destroySystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BodyLifecycleSystemTests");
        entityManager = world.EntityManager;
        relationLifecycleSystem = world.CreateSystemManaged<RelationLifecycleSystem>();
        bodySourceDirtySystem = world.CreateSystemManaged<RelationBodySourceDirtySystem>();
        bodyDirtyFromDestroySystem = world.CreateSystemManaged<RelationBodyDirtyFromDestroySystem>();
        bodyLifecycleSystem = world.CreateSystemManaged<RelationBodyLifecycleSystem>();
        destroySystem = world.CreateSystemManaged<DeferredDestroySystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void BodyLifecycle_CreatesSingleEntityBodyForBodySource()
    {
        var source = CreateBodySource();

        UpdateBodyLifecycle();

        var body = GetSingleEntity<BodyTag>();
        Assert.That(entityManager.HasComponent<SingleEntityBodyTag>(body), Is.True);
        Assert.That(entityManager.HasComponent<HardBodyTag>(body), Is.False);
        Assert.That(BodyContains(body, source), Is.True);
        Assert.That(BodyMemberCount(body), Is.EqualTo(1));
    }

    [Test]
    public void BodyLifecycle_HardRelationMergesBodies()
    {
        var a = CreateBodySource();
        var b = CreateBodySource();
        CreateRelationEdge(a, b, hard: true);

        UpdateBodyLifecycle();

        var body = GetSingleEntity<HardBodyTag>();
        Assert.That(Count<BodyTag>(), Is.EqualTo(1));
        Assert.That(BodyContains(body, a), Is.True);
        Assert.That(BodyContains(body, b), Is.True);
    }

    [Test]
    public void BodyLifecycle_RemovingHardRelationSplitsBodies()
    {
        var a = CreateBodySource();
        var b = CreateBodySource();
        var edge = CreateRelationEdge(a, b, hard: true);

        UpdateBodyLifecycle();
        DestroyTransientEvents();
        entityManager.RemoveComponent<HardRelationTag>(edge);
        MarkBodyDirty();
        UpdateBodyLifecycle();

        Assert.That(Count<BodyTag>(), Is.EqualTo(2));
        Assert.That(Count<SingleEntityBodyTag>(), Is.EqualTo(2));
        Assert.That(Count<HardBodyTag>(), Is.EqualTo(0));
        Assert.That(Count<BodySplitEvent>(), Is.EqualTo(1));
    }

    [Test]
    public void BodyLifecycle_PendingDestroyEdgeIsExcluded()
    {
        var a = CreateBodySource();
        var b = CreateBodySource();
        var edge = CreateRelationEdge(a, b, hard: true);
        AddPendingDestroy(edge);

        UpdateBodyLifecycle();

        Assert.That(Count<BodyTag>(), Is.EqualTo(2));
        Assert.That(Count<SingleEntityBodyTag>(), Is.EqualTo(2));
        Assert.That(Count<HardBodyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void BodyLifecycle_PendingDestroyEndpointIsExcluded()
    {
        var a = CreateBodySource();
        var b = CreateBodySource();
        CreateRelationEdge(a, b, hard: true);
        AddPendingDestroy(a);

        UpdateBodyLifecycle();

        var body = GetSingleEntity<BodyTag>();
        Assert.That(BodyContains(body, a), Is.False);
        Assert.That(BodyContains(body, b), Is.True);
        Assert.That(BodyMemberCount(body), Is.EqualTo(1));
    }

    [Test]
    public void BodyLifecycle_DoesNotChangeTreeParent()
    {
        var parent = CreateBodySource();
        var child = CreateBodySource();
        entityManager.AddComponentData(child, new TreeChild
        {
            Parent = parent,
            NextSibling = Entity.Null
        });

        UpdateBodyLifecycle();

        var treeChild = entityManager.GetComponentData<TreeChild>(child);
        Assert.That(treeChild.Parent, Is.EqualTo(parent));
        Assert.That(treeChild.NextSibling, Is.EqualTo(Entity.Null));
    }

    [Test]
    public void BodyLifecycle_DoesNotWriteGridPosition()
    {
        var source = CreateBodySource();
        entityManager.AddComponentData(source, new GridPosition
        {
            Value = new int2(3, -1)
        });

        UpdateBodyLifecycle();

        Assert.That(entityManager.GetComponentData<GridPosition>(source).Value, Is.EqualTo(new int2(3, -1)));
        Assert.That(entityManager.HasComponent<GridPosition>(GetSingleEntity<BodyTag>()), Is.False);
    }

    [Test]
    public void BodyLifecycle_WaitsWithoutActiveGameplayOrCleanupFlag()
    {
        CreateBodySource();
        MarkBodyDirty();

        UpdateBodyLifecycle(TickPipelineFlags.PassiveSimulation);

        Assert.That(Count<BodyTag>(), Is.EqualTo(0));
        Assert.That(Count<BodyDirtyTag>(), Is.EqualTo(1));
    }

    [Test]
    public void BodyLifecycle_WaitsWithoutDirty()
    {
        CreateBodySource();

        UpdateBodyLifecycleOnly();

        Assert.That(Count<BodyTag>(), Is.EqualTo(0));
        Assert.That(Count<BodyDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void BodySourceDirty_MarksDirtyForNewBodySource()
    {
        CreateBodySource();

        UpdateBodySourceDirty();

        Assert.That(Count<BodyDirtyTag>(), Is.EqualTo(1));
    }

    [Test]
    public void BodySourceDirty_MarksDirtyWhenBodyMemberLosesBodySource()
    {
        var source = CreateBodySource();

        UpdateBodyLifecycle();
        entityManager.RemoveComponent<BodySourceTag>(source);
        UpdateBodySourceDirty();

        Assert.That(Count<BodyDirtyTag>(), Is.EqualTo(1));
    }

    [Test]
    public void BodySourceDirty_MarksDirtyWhenBodyMemberPendingDestroy()
    {
        var source = CreateBodySource();

        UpdateBodyLifecycle();
        AddPendingDestroy(source);
        UpdateBodySourceDirty(TickPipelineFlags.Cleanup);

        Assert.That(Count<BodyDirtyTag>(), Is.EqualTo(1));
    }

    [Test]
    public void BodyLifecycle_EmitsCreatedAndChangedEvents()
    {
        var a = CreateBodySource();
        var b = CreateBodySource();

        UpdateBodyLifecycle();
        Assert.That(Count<BodyCreatedEvent>(), Is.EqualTo(2));
        Assert.That(FirstEventHasTransient<BodyCreatedEvent>(), Is.True);

        DestroyTransientEvents();
        CreateRelationEdge(a, b, hard: true);
        MarkBodyDirty();
        UpdateBodyLifecycle();

        Assert.That(Count<BodyChangedEvent>(), Is.EqualTo(1));
        Assert.That(Count<BodyMergedEvent>(), Is.EqualTo(1));
    }

    [Test]
    public void BodyLifecycle_EmitsMergedAndSplitEvents()
    {
        var a = CreateBodySource();
        var b = CreateBodySource();
        var edge = CreateRelationEdge(a, b, hard: true);

        UpdateBodyLifecycle();
        DestroyTransientEvents();
        entityManager.RemoveComponent<HardRelationTag>(edge);
        MarkBodyDirty();
        UpdateBodyLifecycle();

        Assert.That(Count<BodySplitEvent>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<TransientEventTag>(GetSingleEntity<BodySplitEvent>()), Is.True);
    }

    [Test]
    public void BodyLifecycle_UsesTransientEventWriterEvents()
    {
        CreateBodySource();

        UpdateBodyLifecycle();

        var createdEvent = GetSingleEntity<BodyCreatedEvent>();
        Assert.That(entityManager.HasComponent<TransientEventTag>(createdEvent), Is.True);
    }

    [Test]
    public void BodyLifecycle_DoesNotCreateBodyFromTreeMembershipAlone()
    {
        var parent = CreateBodySource();
        var child = CreateBodySource();
        entityManager.AddComponentData(child, new TreeChild
        {
            Parent = parent,
            NextSibling = Entity.Null
        });

        UpdateBodyLifecycle();

        Assert.That(Count<BodyTag>(), Is.EqualTo(2));
        Assert.That(Count<SingleEntityBodyTag>(), Is.EqualTo(2));
        Assert.That(Count<HardBodyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void BodyLifecycle_DoesNotConsumeRelationGroupAsAuthority()
    {
        var a = CreateBodySource();
        var b = CreateBodySource();
        var group = entityManager.CreateEntity();
        entityManager.AddComponentData(group, new RelationGroup());
        entityManager.AddComponentData(group, new RigidRelationGroupTag());
        var members = entityManager.AddBuffer<RelationGroupMember>(group);
        members.Add(new RelationGroupMember { Member = a });
        members.Add(new RelationGroupMember { Member = b });

        UpdateBodyLifecycle();

        Assert.That(entityManager.Exists(group), Is.True);
        Assert.That(Count<RelationGroup>(), Is.EqualTo(1));
        Assert.That(Count<BodyTag>(), Is.EqualTo(2));
        Assert.That(Count<SingleEntityBodyTag>(), Is.EqualTo(2));
        Assert.That(Count<HardBodyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void RelationLifecycle_HardCreateMarksBodyDirty()
    {
        var a = CreateBodySource();
        var b = CreateBodySource();
        CreateRelationRequest(a, b, hard: true);

        UpdateRelationLifecycle();

        Assert.That(Count<BodyDirtyTag>(), Is.EqualTo(1));
    }

    [Test]
    public void RelationLifecycle_HardRetagMarksBodyDirty()
    {
        var a = CreateBodySource();
        var b = CreateBodySource();
        var edge = CreateRelationEdge(a, b, hard: false);
        CreateRetagRequest(edge, hard: true);

        UpdateRelationLifecycle();

        Assert.That(Count<BodyDirtyTag>(), Is.EqualTo(1));
    }

    [Test]
    public void RelationLifecycle_NonHardRetagDoesNotMarkBodyDirty()
    {
        var a = CreateBodySource();
        var b = CreateBodySource();
        var edge = CreateRelationEdge(a, b, hard: false);
        CreateRetagRequest(edge, deleteBoundary: true);

        UpdateRelationLifecycle();

        Assert.That(Count<BodyDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void BodyDirtyFromDestroy_MarksDirtyForHardEdgeAndEndpoint()
    {
        CreateSimulationTick(3);
        var a = CreateBodySource();
        var b = CreateBodySource();
        var edge = CreateRelationEdge(a, b, hard: true);
        EntityLifecycle.TryRequestDestroy(entityManager, edge, new FixedString64Bytes("TestEdge"), out _);

        UpdateDestroyAndBodyDirty();

        Assert.That(Count<BodyDirtyTag>(), Is.EqualTo(1));

        ClearBodyDirty();
        DestroyTransientEvents();
        EntityLifecycle.TryRequestDestroy(entityManager, b, new FixedString64Bytes("TestEndpoint"), out _);
        UpdateDestroyAndBodyDirty();

        Assert.That(Count<BodyDirtyTag>(), Is.EqualTo(1));
    }

    [Test]
    public void BodyLifecycle_DestroyedBodyEventEmitsWhenSourceBecomesUnavailable()
    {
        var source = CreateBodySource();

        UpdateBodyLifecycle();
        DestroyTransientEvents();
        AddPendingDestroy(source);
        UpdateBodyLifecycle(TickPipelineFlags.Cleanup);

        Assert.That(Count<BodyTag>(), Is.EqualTo(0));
        Assert.That(Count<BodyDestroyedEvent>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<TransientEventTag>(GetSingleEntity<BodyDestroyedEvent>()), Is.True);
    }

    private Entity CreateBodySource()
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new BodySourceTag());
        return entity;
    }

    private Entity CreateRelationEdge(Entity a, Entity b, bool hard = false, bool deleteBoundary = false)
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new RelationEdge
        {
            A = a,
            B = b
        });

        if (hard)
        {
            entityManager.AddComponentData(edge, new HardRelationTag());
        }

        if (deleteBoundary)
        {
            entityManager.AddComponentData(edge, new DeleteBoundaryRelationTag());
        }

        return edge;
    }

    private void CreateRelationRequest(Entity a, Entity b, bool hard = false)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new RelationCreateRequest
        {
            A = a,
            B = b
        });

        if (hard)
        {
            entityManager.AddComponentData(request, new HardRelationTag());
        }
    }

    private void CreateRetagRequest(Entity edge, bool hard = false, bool deleteBoundary = false)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new RelationRetagRequest
        {
            Edge = edge
        });

        if (hard)
        {
            entityManager.AddComponentData(request, new HardRelationTag());
        }

        if (deleteBoundary)
        {
            entityManager.AddComponentData(request, new DeleteBoundaryRelationTag());
        }
    }

    private void AddPendingDestroy(Entity entity)
    {
        entityManager.AddComponentData(entity, new PendingDestroy());
    }

    private void MarkBodyDirty()
    {
        var dirty = entityManager.CreateEntity();
        entityManager.AddComponentData(dirty, new BodyDirtyTag());
    }

    private void ClearBodyDirty()
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyDirtyTag));
        using var dirty = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < dirty.Length; i++)
        {
            entityManager.DestroyEntity(dirty[i]);
        }
    }

    private void UpdateRelationLifecycle(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        CreateTickPipelineEvent(flags);
        relationLifecycleSystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateBodyLifecycle(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        CreateTickPipelineEvent(flags);
        bodySourceDirtySystem.Update();
        bodyLifecycleSystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateBodyLifecycleOnly(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        CreateTickPipelineEvent(flags);
        bodyLifecycleSystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateBodySourceDirty(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        CreateTickPipelineEvent(flags);
        bodySourceDirtySystem.Update();
        DestroyTickPipelineEvents();
    }

    private void UpdateDestroyAndBodyDirty()
    {
        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);
        destroySystem.Update();
        bodyDirtyFromDestroySystem.Update();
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

    private void CreateSimulationTick(uint value)
    {
        var tick = entityManager.CreateEntity();
        entityManager.AddComponentData(tick, new SimulationTick
        {
            Value = value
        });
    }

    private bool BodyContains(Entity body, Entity member)
    {
        if (!entityManager.HasBuffer<BodyMember>(body))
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
        if (!entityManager.HasBuffer<BodyMember>(body))
        {
            return 0;
        }

        return entityManager.GetBuffer<BodyMember>(body).Length;
    }

    private Entity GetSingleEntity<T>() where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private bool FirstEventHasTransient<T>() where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.GreaterThan(0));
        return entityManager.HasComponent<TransientEventTag>(entities[0]);
    }

    private int Count<T>() where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }
}

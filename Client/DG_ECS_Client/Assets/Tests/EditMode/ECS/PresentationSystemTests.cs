using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

public sealed class PresentationSystemTests
{
    private World world;
    private EntityManager entityManager;
    private PresentationMaterializationSystem materializationSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("PresentationSystemTests");
        entityManager = world.EntityManager;
        materializationSystem = world.CreateSystemManaged<PresentationMaterializationSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void PresentationPrefabCatalog_CanStorePrefabEntityReferences()
    {
        var nodePrefab = CreatePresentationPrefab();
        var relationPrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, relationPrefab);

        var catalog = GetSingle<PresentationPrefabCatalog>();

        Assert.That(catalog.NodePrefab, Is.EqualTo(nodePrefab));
        Assert.That(catalog.RelationPrefab, Is.EqualTo(relationPrefab));
    }

    [Test]
    public void PresentationMaterialization_CreatesNodePresentationFromManualNodeView()
    {
        var nodePrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, Entity.Null);
        var source = entityManager.CreateEntity();
        var body = entityManager.CreateEntity();
        var treeRoot = entityManager.CreateEntity();
        CreateNodeView(source, body, treeRoot, new int2(2, 3), 99, 5);

        UpdateMaterialization();

        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(1));
        var node = GetSingleEntity<PresentationNodeState>();
        var state = entityManager.GetComponentData<PresentationNodeState>(node);
        Assert.That(entityManager.GetComponentData<PresentationSource>(node).Source, Is.EqualTo(source));
        Assert.That(state.Source, Is.EqualTo(source));
        Assert.That(state.GridPosition, Is.EqualTo(new int2(2, 3)));
        Assert.That(state.StableId, Is.EqualTo(99));
        Assert.That(state.Tick, Is.EqualTo(5));
        Assert.That(entityManager.GetComponentData<LocalTransform>(node).Position, Is.EqualTo(new float3(2f, 0f, 3f)));
    }

    [Test]
    public void PresentationMaterialization_UpdatesTransformFromManualNodeView()
    {
        var nodePrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, Entity.Null);
        var source = entityManager.CreateEntity();
        var view = CreateNodeView(source, Entity.Null, Entity.Null, new int2(0, 0), 7, 1);

        UpdateMaterialization();
        entityManager.SetComponentData(view, new BehaviorPresentationNodeView
        {
            Source = source,
            Body = Entity.Null,
            TreeRoot = Entity.Null,
            GridPosition = new int2(4, -2),
            StableId = 7,
            Tick = 2
        });
        UpdateMaterialization();

        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(1));
        var node = GetSingleEntity<PresentationNodeState>();
        var state = entityManager.GetComponentData<PresentationNodeState>(node);
        Assert.That(state.GridPosition, Is.EqualTo(new int2(4, -2)));
        Assert.That(state.Tick, Is.EqualTo(2));
        Assert.That(entityManager.GetComponentData<LocalTransform>(node).Position, Is.EqualTo(new float3(4f, 0f, -2f)));
    }

    [Test]
    public void PresentationMaterialization_CreatesRelationPresentationFromManualRelationView()
    {
        var relationPrefab = CreatePresentationPrefab();
        CreateCatalog(Entity.Null, relationPrefab);
        var edge = entityManager.CreateEntity();
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        CreateRelationView(edge, a, b, 12);

        UpdateMaterialization();

        Assert.That(Count<PresentationRelationState>(), Is.EqualTo(1));
        var relationPresentation = GetSingleEntity<PresentationRelationState>();
        var state = entityManager.GetComponentData<PresentationRelationState>(relationPresentation);
        Assert.That(entityManager.GetComponentData<PresentationSource>(relationPresentation).Source, Is.EqualTo(edge));
        Assert.That(state.SourceEdge, Is.EqualTo(edge));
        Assert.That(state.A, Is.EqualTo(a));
        Assert.That(state.B, Is.EqualTo(b));
        Assert.That(state.Tick, Is.EqualTo(12));
    }

    [Test]
    public void PresentationMaterialization_ConsumesScopedBodyDebugViewAsDebugOnly()
    {
        var relationPrefab = CreatePresentationPrefab();
        CreateCatalog(Entity.Null, relationPrefab);
        var body = entityManager.CreateEntity();
        CreateRigidBodyDebugView(body, 3, 9);

        UpdateMaterialization();

        Assert.That(Count<PresentationBodyDebugState<RigidBodyScopeTag>>(), Is.EqualTo(1));
        var presentation = GetSingleEntity<PresentationBodyDebugState<RigidBodyScopeTag>>();
        var state = entityManager.GetComponentData<PresentationBodyDebugState<RigidBodyScopeTag>>(presentation);
        Assert.That(entityManager.GetComponentData<PresentationSource>(presentation).Source, Is.EqualTo(body));
        Assert.That(state.SourceBody, Is.EqualTo(body));
        Assert.That(state.MemberCount, Is.EqualTo(3));
        Assert.That(state.Tick, Is.EqualTo(9));
        Assert.That(Count<BodyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(CountBuffer<BodyMember>(), Is.EqualTo(0));
    }

    [Test]
    public void PresentationMaterialization_DoesNotReadTreeGraphOrBodyDirectly()
    {
        var nodePrefab = CreatePresentationPrefab();
        var relationPrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, relationPrefab);
        var source = entityManager.CreateEntity();
        entityManager.AddComponentData(source, new GridPosition { Value = new int2(8, 8) });
        entityManager.AddComponentData(source, new TreeChild { Parent = Entity.Null, NextSibling = Entity.Null });
        entityManager.AddComponentData(source, new BodyTag<RigidBodyScopeTag>());
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = source, B = entityManager.CreateEntity() });

        UpdateMaterialization();

        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
        Assert.That(Count<PresentationRelationState>(), Is.EqualTo(0));
        Assert.That(Count<PresentationBodyDebugState<RigidBodyScopeTag>>(), Is.EqualTo(0));
    }

    [Test]
    public void PresentationCue_DisplacementCueDoesNotWriteDomainFacts()
    {
        var nodePrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, Entity.Null);
        var target = entityManager.CreateEntity();
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(target, new GridPosition { Value = new int2(1, 1) });
        CreateDisplacementCue(target, body, false, 4);

        UpdateMaterialization();

        Assert.That(Count<PresentationDisplacementCue>(), Is.EqualTo(1));
        var cue = GetSingle<PresentationDisplacementCue>();
        Assert.That(cue.Target, Is.EqualTo(target));
        Assert.That(cue.Body, Is.EqualTo(body));
        Assert.That(cue.Succeeded, Is.False);
        Assert.That(cue.FailureKind, Is.EqualTo(4));
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(1, 1)));
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
    }

    [Test]
    public void PresentationCue_DestroyingAndDestroyedCueDoNotBypassEntityLifecycle()
    {
        var nodePrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, Entity.Null);
        var source = entityManager.CreateEntity();
        CreateNodeView(source, Entity.Null, Entity.Null, new int2(1, 0), 1, 1);
        UpdateMaterialization();
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(1));

        CreateDestroyingCue(source, 2);
        UpdateMaterialization();
        Assert.That(entityManager.Exists(source), Is.True);
        Assert.That(entityManager.HasComponent<DestroyRequest>(source), Is.False);
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(1));

        CreateDestroyedCue(source, 3);
        UpdateMaterialization();
        Assert.That(entityManager.Exists(source), Is.True);
        Assert.That(entityManager.HasComponent<DestroyRequest>(source), Is.False);
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
    }

    [Test]
    public void PresentationMaterialization_ReusesLargeExistingNodePresentationSet()
    {
        var nodePrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, Entity.Null);
        const int count = 96;

        for (var i = 0; i < count; i++)
        {
            var source = entityManager.CreateEntity();
            CreateNodePresentation(source, new int2(-1, -1), 1, 1);
            CreateNodeView(source, Entity.Null, Entity.Null, new int2(i, i + 1), (ulong)(1000 + i), 9);
        }

        UpdateMaterialization();

        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(count));
        Assert.That(Count<PresentationSource>(), Is.EqualTo(count));
    }

    [Test]
    public void PresentationMaterialization_CreatesOneNodePresentationPerMissingSource()
    {
        var nodePrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, Entity.Null);
        const int count = 96;

        for (var i = 0; i < count; i++)
        {
            var source = entityManager.CreateEntity();
            CreateNodeView(source, Entity.Null, Entity.Null, new int2(i, -i), (ulong)(2000 + i), 3);
        }

        UpdateMaterialization();

        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(count));
        Assert.That(Count<PresentationSource>(), Is.EqualTo(count));
    }

    [Test]
    public void PresentationMaterialization_DuplicateNodeViewsCreateOnePresentationAndLastViewWins()
    {
        var nodePrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, Entity.Null);
        var source = entityManager.CreateEntity();
        CreateNodeView(source, Entity.Null, Entity.Null, new int2(1, 1), 11, 1);
        CreateNodeView(source, Entity.Null, Entity.Null, new int2(5, 6), 12, 2);

        UpdateMaterialization();

        Assert.That(CountPresentationsForSource<PresentationNodeState>(source), Is.EqualTo(1));
        var presentation = GetPresentationForSource<PresentationNodeState>(source);
        var state = entityManager.GetComponentData<PresentationNodeState>(presentation);
        Assert.That(state.GridPosition, Is.EqualTo(new int2(5, 6)));
        Assert.That(state.StableId, Is.EqualTo(12));
        Assert.That(state.Tick, Is.EqualTo(2));
    }

    [Test]
    public void PresentationMaterialization_DestroysStaleNodePresentationWhenSourceUnavailableOrViewMissing()
    {
        var nodePrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, Entity.Null);
        var pendingSource = entityManager.CreateEntity();
        var sourceWithoutView = entityManager.CreateEntity();
        entityManager.AddComponentData(pendingSource, new PendingDestroy { RequestedTick = 1 });
        CreateNodePresentation(pendingSource, new int2(1, 1), 1, 1);
        CreateNodePresentation(sourceWithoutView, new int2(2, 2), 2, 1);
        CreateNodeView(pendingSource, Entity.Null, Entity.Null, new int2(3, 3), 3, 2);

        UpdateMaterialization();

        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
        Assert.That(Count<PresentationSource>(), Is.EqualTo(0));
    }

    [Test]
    public void PresentationMaterialization_RetainsNodePresentationWithUsableView()
    {
        var nodePrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, Entity.Null);
        var source = entityManager.CreateEntity();
        CreateNodePresentation(source, new int2(0, 0), 1, 1);
        CreateNodeView(source, Entity.Null, Entity.Null, new int2(4, 4), 4, 4);

        UpdateMaterialization();

        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(1));
        Assert.That(CountPresentationsForSource<PresentationNodeState>(source), Is.EqualTo(1));
    }

    [Test]
    public void PresentationMaterialization_ReusesExistingRelationPresentation()
    {
        var relationPrefab = CreatePresentationPrefab();
        CreateCatalog(Entity.Null, relationPrefab);
        var edge = entityManager.CreateEntity();
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        CreateRelationPresentation(edge, Entity.Null, Entity.Null, 1);
        CreateRelationView(edge, a, b, 8);

        UpdateMaterialization();

        Assert.That(Count<PresentationRelationState>(), Is.EqualTo(1));
        Assert.That(CountPresentationsForSource<PresentationRelationState>(edge), Is.EqualTo(1));
        var state = entityManager.GetComponentData<PresentationRelationState>(
            GetPresentationForSource<PresentationRelationState>(edge));
        Assert.That(state.A, Is.EqualTo(a));
        Assert.That(state.B, Is.EqualTo(b));
        Assert.That(state.Tick, Is.EqualTo(8));
    }

    [Test]
    public void PresentationMaterialization_ReusesExistingRigidBodyDebugPresentation()
    {
        var relationPrefab = CreatePresentationPrefab();
        CreateCatalog(Entity.Null, relationPrefab);
        var body = entityManager.CreateEntity();
        CreateRigidBodyDebugPresentation(body, 1, 1);
        CreateRigidBodyDebugView(body, 7, 9);

        UpdateMaterialization();

        Assert.That(Count<PresentationBodyDebugState<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(CountPresentationsForSource<PresentationBodyDebugState<RigidBodyScopeTag>>(body), Is.EqualTo(1));
        var state = entityManager.GetComponentData<PresentationBodyDebugState<RigidBodyScopeTag>>(
            GetPresentationForSource<PresentationBodyDebugState<RigidBodyScopeTag>>(body));
        Assert.That(state.MemberCount, Is.EqualTo(7));
        Assert.That(state.Tick, Is.EqualTo(9));
    }

    [Test]
    public void PresentationMaterialization_ReusesExistingHealthBodyDebugPresentation()
    {
        var relationPrefab = CreatePresentationPrefab();
        CreateCatalog(Entity.Null, relationPrefab);
        var body = entityManager.CreateEntity();
        CreateHealthBodyDebugPresentation(body, 1, 1);
        CreateHealthBodyDebugView(body, 5, 6);

        UpdateMaterialization();

        Assert.That(Count<PresentationBodyDebugState<HealthBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(CountPresentationsForSource<PresentationBodyDebugState<HealthBodyScopeTag>>(body), Is.EqualTo(1));
        var state = entityManager.GetComponentData<PresentationBodyDebugState<HealthBodyScopeTag>>(
            GetPresentationForSource<PresentationBodyDebugState<HealthBodyScopeTag>>(body));
        Assert.That(state.MemberCount, Is.EqualTo(5));
        Assert.That(state.Tick, Is.EqualTo(6));
    }

    [Test]
    public void PresentationDestroyedCue_RemovesAllPresentationKindsForSource()
    {
        CreateCatalog(Entity.Null, Entity.Null);
        var source = entityManager.CreateEntity();
        CreateNodePresentation(source, new int2(0, 0), 1, 1);
        CreateRelationPresentation(source, Entity.Null, Entity.Null, 1);
        CreateRigidBodyDebugPresentation(source, 1, 1);
        CreateHealthBodyDebugPresentation(source, 1, 1);
        CreateDestroyedCue(source, 3);

        UpdateMaterialization();

        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
        Assert.That(Count<PresentationRelationState>(), Is.EqualTo(0));
        Assert.That(Count<PresentationBodyDebugState<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<PresentationBodyDebugState<HealthBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<PresentationSource>(), Is.EqualTo(0));
    }

    [Test]
    public void PresentationMaterialization_DoesNotWriteAuthorityFacts()
    {
        var nodePrefab = CreatePresentationPrefab();
        var relationPrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, relationPrefab);
        var source = entityManager.CreateEntity();
        var edge = entityManager.CreateEntity();
        var body = entityManager.CreateEntity();
        CreateNodeView(source, body, Entity.Null, new int2(2, 2), 2, 2);
        CreateRelationView(edge, source, body, 2);
        CreateRigidBodyDebugView(body, 2, 2);
        CreateHealthBodyDebugView(body, 2, 2);

        UpdateMaterialization();

        Assert.That(Count<GridPosition>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(CountBuffer<BodyMember>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
    }

    [Test]
    public void PresentationMaterialization_DoesNotOverrideOwnedNodeTransform()
    {
        var nodePrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, Entity.Null);
        var source = entityManager.CreateEntity();
        var presentation = CreateNodePresentation(source, new int2(0, 0), 1, 1);
        entityManager.SetComponentData(
            presentation,
            LocalTransform.FromPosition(new float3(9f, 0f, 9f)));
        entityManager.AddComponentData(
            presentation,
            new PresentationBodyAnimationOwnership { Root = entityManager.CreateEntity() });
        CreateNodeView(source, Entity.Null, Entity.Null, new int2(4, 4), 4, 4);

        UpdateMaterialization();

        var state = entityManager.GetComponentData<PresentationNodeState>(presentation);
        Assert.That(state.GridPosition, Is.EqualTo(new int2(4, 4)));
        Assert.That(entityManager.GetComponentData<LocalTransform>(presentation).Position, Is.EqualTo(new float3(9f, 0f, 9f)));
    }

    [Test]
    public void PresentationMaterialization_WaitsWithoutPrefabCatalog()
    {
        CreateNodeView(entityManager.CreateEntity(), Entity.Null, Entity.Null, new int2(1, 1), 1, 1);
        CreateRelationView(entityManager.CreateEntity(), entityManager.CreateEntity(), entityManager.CreateEntity(), 1);

        UpdateMaterialization();

        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
        Assert.That(Count<PresentationRelationState>(), Is.EqualTo(0));
        Assert.That(Count<PresentationSource>(), Is.EqualTo(0));
    }

    [Test]
    public void PresentationLayer_DoesNotRequireBehaviorEmissionSystemInFirstVersion()
    {
        var nodePrefab = CreatePresentationPrefab();
        CreateCatalog(nodePrefab, Entity.Null);
        var source = entityManager.CreateEntity();
        CreateNodeView(source, Entity.Null, Entity.Null, new int2(3, 5), 123, 6);

        UpdateMaterialization();

        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(1));
        Assert.That(Count<BehaviorPresentationNodeView>(), Is.EqualTo(1));
    }

    private void UpdateMaterialization()
    {
        CreateTickPipelineEvent();
        materializationSystem.Update();
        DestroyTickPipelineEvents();
    }

    private Entity CreatePresentationPrefab()
    {
        var prefab = entityManager.CreateEntity();
        entityManager.AddComponentData(prefab, new Prefab());
        entityManager.AddComponentData(prefab, LocalTransform.Identity);
        return prefab;
    }

    private Entity CreateCatalog(Entity nodePrefab, Entity relationPrefab)
    {
        var catalog = entityManager.CreateEntity();
        entityManager.AddComponentData(catalog, new PresentationPrefabCatalog
        {
            NodePrefab = nodePrefab,
            RelationPrefab = relationPrefab
        });
        return catalog;
    }

    private Entity CreateNodeView(Entity source, Entity body, Entity treeRoot, int2 gridPosition, ulong stableId, uint tick)
    {
        var view = entityManager.CreateEntity();
        entityManager.AddComponentData(view, new BehaviorPresentationNodeView
        {
            Source = source,
            Body = body,
            TreeRoot = treeRoot,
            GridPosition = gridPosition,
            StableId = stableId,
            Tick = tick
        });
        return view;
    }

    private Entity CreateRelationView(Entity sourceEdge, Entity a, Entity b, uint tick)
    {
        var view = entityManager.CreateEntity();
        entityManager.AddComponentData(view, new BehaviorPresentationRelationView
        {
            SourceEdge = sourceEdge,
            A = a,
            B = b,
            Tick = tick
        });
        return view;
    }

    private Entity CreateRigidBodyDebugView(Entity sourceBody, int memberCount, uint tick)
    {
        var view = entityManager.CreateEntity();
        entityManager.AddComponentData(view, new BehaviorPresentationBodyView<RigidBodyScopeTag>
        {
            SourceBody = sourceBody,
            MemberCount = memberCount,
            Tick = tick
        });
        return view;
    }

    private Entity CreateHealthBodyDebugView(Entity sourceBody, int memberCount, uint tick)
    {
        var view = entityManager.CreateEntity();
        entityManager.AddComponentData(view, new BehaviorPresentationBodyView<HealthBodyScopeTag>
        {
            SourceBody = sourceBody,
            MemberCount = memberCount,
            Tick = tick
        });
        return view;
    }

    private Entity CreateNodePresentation(Entity source, int2 gridPosition, ulong stableId, uint tick)
    {
        var presentation = entityManager.CreateEntity();
        entityManager.AddComponentData(presentation, new PresentationSource { Source = source });
        entityManager.AddComponentData(presentation, new PresentationNodeState
        {
            Source = source,
            GridPosition = gridPosition,
            StableId = stableId,
            Tick = tick
        });
        entityManager.AddComponentData(
            presentation,
            LocalTransform.FromPosition(new float3(gridPosition.x, 0f, gridPosition.y)));
        return presentation;
    }

    private Entity CreateRelationPresentation(Entity sourceEdge, Entity a, Entity b, uint tick)
    {
        var presentation = entityManager.CreateEntity();
        entityManager.AddComponentData(presentation, new PresentationSource { Source = sourceEdge });
        entityManager.AddComponentData(presentation, new PresentationRelationState
        {
            SourceEdge = sourceEdge,
            A = a,
            B = b,
            Tick = tick
        });
        return presentation;
    }

    private Entity CreateRigidBodyDebugPresentation(Entity sourceBody, int memberCount, uint tick)
    {
        var presentation = entityManager.CreateEntity();
        entityManager.AddComponentData(presentation, new PresentationSource { Source = sourceBody });
        entityManager.AddComponentData(presentation, new PresentationBodyDebugState<RigidBodyScopeTag>
        {
            SourceBody = sourceBody,
            MemberCount = memberCount,
            Tick = tick
        });
        return presentation;
    }

    private Entity CreateHealthBodyDebugPresentation(Entity sourceBody, int memberCount, uint tick)
    {
        var presentation = entityManager.CreateEntity();
        entityManager.AddComponentData(presentation, new PresentationSource { Source = sourceBody });
        entityManager.AddComponentData(presentation, new PresentationBodyDebugState<HealthBodyScopeTag>
        {
            SourceBody = sourceBody,
            MemberCount = memberCount,
            Tick = tick
        });
        return presentation;
    }

    private Entity CreateDisplacementCue(Entity target, Entity body, bool succeeded, int failureKind)
    {
        var cue = entityManager.CreateEntity();
        entityManager.AddComponentData(cue, new TransientEventTag());
        entityManager.AddComponentData(cue, new PresentationCueTag());
        entityManager.AddComponentData(cue, new PresentationDisplacementCue
        {
            Target = target,
            Body = body,
            Succeeded = succeeded,
            FailureKind = failureKind
        });
        return cue;
    }

    private Entity CreateDestroyingCue(Entity source, uint tick)
    {
        var cue = entityManager.CreateEntity();
        entityManager.AddComponentData(cue, new TransientEventTag());
        entityManager.AddComponentData(cue, new PresentationCueTag());
        entityManager.AddComponentData(cue, new PresentationDestroyingCue
        {
            Source = source,
            Tick = tick
        });
        return cue;
    }

    private Entity CreateDestroyedCue(Entity source, uint tick)
    {
        var cue = entityManager.CreateEntity();
        entityManager.AddComponentData(cue, new TransientEventTag());
        entityManager.AddComponentData(cue, new PresentationCueTag());
        entityManager.AddComponentData(cue, new PresentationDestroyedCue
        {
            Source = source,
            Tick = tick
        });
        return cue;
    }

    private Entity CreateTickPipelineEvent()
    {
        var tickEvent = entityManager.CreateEntity();
        entityManager.AddComponentData(tickEvent, new TransientEventTag());
        entityManager.AddComponentData(tickEvent, new TickPipelineEvent
        {
            Flags = TickPipelineFlags.ActiveGameplay,
            SourceId = 0
        });
        return tickEvent;
    }

    private void DestroyTickPipelineEvents()
    {
        using var query = entityManager.CreateEntityQuery(typeof(TickPipelineEvent));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            entityManager.DestroyEntity(entities[i]);
        }
    }

    private T GetSingle<T>() where T : unmanaged, IComponentData
    {
        return entityManager.GetComponentData<T>(GetSingleEntity<T>());
    }

    private Entity GetSingleEntity<T>() where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private Entity GetPresentationForSource<T>(Entity source) where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(PresentationSource), typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            if (entityManager.GetComponentData<PresentationSource>(entities[i]).Source == source)
            {
                return entities[i];
            }
        }

        Assert.Fail("Expected presentation source was not found.");
        return Entity.Null;
    }

    private int CountPresentationsForSource<T>(Entity source) where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(PresentationSource), typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        var count = 0;

        for (var i = 0; i < entities.Length; i++)
        {
            if (entityManager.GetComponentData<PresentationSource>(entities[i]).Source == source)
            {
                count++;
            }
        }

        return count;
    }

    private int Count<T>() where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private int CountBuffer<T>() where T : unmanaged, IBufferElementData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }
}

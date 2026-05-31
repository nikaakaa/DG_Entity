using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

public sealed class BehaviorPresentationEmissionTests
{
    private World world;
    private EntityManager entityManager;
    private BehaviorPresentationNodeEmissionSystem emissionSystem;
    private BehaviorRopePresentationBridgeSystem ropeBridgeSystem;
    private PresentationMaterializationSystem materializationSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorPresentationEmissionTests");
        entityManager = world.EntityManager;
        emissionSystem = world.CreateSystemManaged<BehaviorPresentationNodeEmissionSystem>();
        ropeBridgeSystem = world.CreateSystemManaged<BehaviorRopePresentationBridgeSystem>();
        materializationSystem = world.CreateSystemManaged<PresentationMaterializationSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void BehaviorPresentationNodeEmission_CreatesNodeViewFromGridPresenceEntity()
    {
        var source = CreateGridEntity(new int2(2, 3), 99);
        SetTick(7, TickPipelineFlags.ActiveGameplay);

        emissionSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorPresentationNodeView>(source), Is.True);
        var view = entityManager.GetComponentData<BehaviorPresentationNodeView>(source);
        Assert.That(view.Source, Is.EqualTo(source));
        Assert.That(view.Body, Is.EqualTo(Entity.Null));
        Assert.That(view.TreeRoot, Is.EqualTo(Entity.Null));
        Assert.That(view.GridPosition, Is.EqualTo(new int2(2, 3)));
        Assert.That(view.StableId, Is.EqualTo(99));
        Assert.That(view.Tick, Is.EqualTo(7));
    }

    [Test]
    public void BehaviorPresentationNodeEmission_UpdatesNodeViewWhenGridPositionChanges()
    {
        var source = CreateGridEntity(new int2(0, 0), 5);
        SetTick(1, TickPipelineFlags.ActiveGameplay);
        emissionSystem.Update();

        entityManager.SetComponentData(source, new GridPosition { Value = new int2(4, -2) });
        SetTick(2, TickPipelineFlags.Commit);
        emissionSystem.Update();

        var view = entityManager.GetComponentData<BehaviorPresentationNodeView>(source);
        Assert.That(view.GridPosition, Is.EqualTo(new int2(4, -2)));
        Assert.That(view.StableId, Is.EqualTo(5));
        Assert.That(view.Tick, Is.EqualTo(2));
    }

    [Test]
    public void BehaviorPresentationNodeEmission_SkipsEntityWithoutGridPresenceTag()
    {
        var source = CreateGridEntity(new int2(1, 1), 1, presence: false);
        SetTick(1, TickPipelineFlags.ActiveGameplay);

        emissionSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorPresentationNodeView>(source), Is.False);
    }

    [Test]
    public void BehaviorPresentationNodeEmission_SkipsEntityWithoutStableEntityId()
    {
        var source = CreateGridEntity(new int2(1, 1), 1, stable: false);
        SetTick(1, TickPipelineFlags.ActiveGameplay);

        emissionSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorPresentationNodeView>(source), Is.False);
    }

    [Test]
    public void BehaviorPresentationNodeEmission_SkipsPendingDestroyEntity()
    {
        var source = CreateGridEntity(new int2(1, 1), 1);
        entityManager.AddComponentData(source, new PendingDestroy
        {
            RequestedTick = 1
        });
        SetTick(1, TickPipelineFlags.Cleanup);

        emissionSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorPresentationNodeView>(source), Is.False);
    }

    [Test]
    public void BehaviorPresentationNodeEmission_RemovesViewWhenEntityNoLongerEligible()
    {
        var source = CreateGridEntity(new int2(2, 2), 2);
        SetTick(1, TickPipelineFlags.ActiveGameplay);
        emissionSystem.Update();
        Assert.That(entityManager.HasComponent<BehaviorPresentationNodeView>(source), Is.True);

        entityManager.RemoveComponent<GridPresenceTag>(source);
        SetTick(2, TickPipelineFlags.Cleanup);
        emissionSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorPresentationNodeView>(source), Is.False);
    }

    [Test]
    public void BehaviorPresentationNodeEmission_WaitsWithoutAuthorizedTickFlag()
    {
        var source = CreateGridEntity(new int2(3, 3), 3);
        SetTick(1, TickPipelineFlags.PassiveSimulation);

        emissionSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorPresentationNodeView>(source), Is.False);
    }

    [Test]
    public void BehaviorPresentationNodeEmission_DoesNotWriteDomainFacts()
    {
        var source = CreateGridEntity(new int2(4, 4), 4);
        var parent = entityManager.CreateEntity();
        var edge = entityManager.CreateEntity();
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(source, new TreeChild { Parent = parent, NextSibling = Entity.Null });
        entityManager.AddComponentData(edge, new GraphEdge { A = source, B = parent });
        entityManager.AddBuffer<BodyMember>(body).Add(new BodyMember { Member = source });
        entityManager.AddComponentData(body, new BodySourceTag<RigidBodyScopeTag>());
        entityManager.AddComponentData(body, new BodyDirtyTag<RigidBodyScopeTag>());
        var bodyMemberCount = Count<BodyMember>();
        SetTick(4, TickPipelineFlags.ActiveGameplay);

        emissionSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(source).Value, Is.EqualTo(new int2(4, 4)));
        Assert.That(entityManager.GetComponentData<TreeChild>(source).Parent, Is.EqualTo(parent));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(source));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).B, Is.EqualTo(parent));
        Assert.That(Count<BodyMember>(), Is.EqualTo(bodyMemberCount));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(body), Is.True);
        Assert.That(entityManager.HasComponent<BodyDirtyTag<RigidBodyScopeTag>>(body), Is.True);
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRequestTerminal>(), Is.EqualTo(0));
    }

    [Test]
    public void PresentationMaterialization_ConsumesEmittedNodeView()
    {
        var prefab = CreatePresentationPrefab();
        CreateCatalog(prefab, Entity.Null);
        var source = CreateGridEntity(new int2(5, 6), 56);
        SetTick(5, TickPipelineFlags.ActiveGameplay);

        emissionSystem.Update();
        materializationSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorPresentationNodeView>(source), Is.True);
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(1));
        var presentation = GetSingleEntity<PresentationNodeState>();
        var state = entityManager.GetComponentData<PresentationNodeState>(presentation);
        Assert.That(entityManager.GetComponentData<PresentationSource>(presentation).Source, Is.EqualTo(source));
        Assert.That(state.Source, Is.EqualTo(source));
        Assert.That(state.GridPosition, Is.EqualTo(new int2(5, 6)));
        Assert.That(state.StableId, Is.EqualTo(56));
        Assert.That(state.Tick, Is.EqualTo(5));
        Assert.That(entityManager.GetComponentData<LocalTransform>(presentation).Position, Is.EqualTo(new float3(5f, 0f, 6f)));
    }

    [Test]
    public void RopePresentationBridge_EmitsRopeRelationView()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(2, 0), 2);
        var edge = CreateRopeEdge(a, b, BehaviorRopeDefinitionRegistry.LengthTwoId);
        SetTick(6, TickPipelineFlags.ActiveGameplay);

        ropeBridgeSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorPresentationRelationView>(edge), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorPresentationRopeRelationView>(edge), Is.True);
        var view = entityManager.GetComponentData<BehaviorPresentationRopeRelationView>(edge);
        Assert.That(view.SourceEdge, Is.EqualTo(edge));
        Assert.That(view.A, Is.EqualTo(a));
        Assert.That(view.B, Is.EqualTo(b));
        Assert.That(view.CurrentLengthCells, Is.EqualTo(2));
        Assert.That(view.MaxLengthCells, Is.EqualTo(2));
        Assert.That(view.VisualStyleId.Value, Is.EqualTo(BehaviorRopeDefinitionRegistry.DefaultVisualStyleId.Value));
    }

    [Test]
    public void RopePresentationBridge_SkipsMissingEndpointPosition()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = entityManager.CreateEntity();
        var edge = CreateRopeEdge(a, b, BehaviorRopeDefinitionRegistry.LengthTwoId);
        SetTick(6, TickPipelineFlags.ActiveGameplay);

        ropeBridgeSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorPresentationRelationView>(edge), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorPresentationRopeRelationView>(edge), Is.False);
    }

    [Test]
    public void PresentationMaterialization_ConsumesRopeRelationView()
    {
        var relationPrefab = CreatePresentationPrefab();
        CreateCatalog(Entity.Null, relationPrefab);
        var edge = entityManager.CreateEntity();
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new BehaviorPresentationRelationView
        {
            SourceEdge = edge,
            A = a,
            B = b,
            Tick = 9
        });
        entityManager.AddComponentData(edge, new BehaviorPresentationRopeRelationView
        {
            SourceEdge = edge,
            A = a,
            B = b,
            DefinitionId = BehaviorRopeDefinitionRegistry.LengthTwoId,
            RestLengthCells = 1,
            MaxLengthCells = 2,
            CurrentLengthCells = 2,
            VisualStyleId = BehaviorRopeDefinitionRegistry.DefaultVisualStyleId,
            Tick = 9
        });
        SetTick(9, TickPipelineFlags.ActiveGameplay);

        materializationSystem.Update();

        Assert.That(Count<PresentationRelationState>(), Is.EqualTo(1));
        Assert.That(Count<PresentationRopeRelationState>(), Is.EqualTo(1));
        var state = GetSingle<PresentationRopeRelationState>();
        Assert.That(state.SourceEdge, Is.EqualTo(edge));
        Assert.That(state.MaxLengthCells, Is.EqualTo(2));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void PresentationMaterialization_RemovesPresentationWhenSourceViewIsRemovedByCleanup()
    {
        var prefab = CreatePresentationPrefab();
        CreateCatalog(prefab, Entity.Null);
        var source = CreateGridEntity(new int2(1, 2), 12);
        SetTick(1, TickPipelineFlags.ActiveGameplay);
        emissionSystem.Update();
        materializationSystem.Update();
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(1));

        entityManager.AddComponentData(source, new PendingDestroy { RequestedTick = 1 });
        SetTick(1, TickPipelineFlags.Cleanup);
        emissionSystem.Update();
        materializationSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorPresentationNodeView>(source), Is.False);
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
        Assert.That(Count<PresentationSource>(), Is.EqualTo(0));
        Assert.That(GetSingle<SimulationTick>().Value, Is.EqualTo(1));
    }

    private Entity CreateGridEntity(
        int2 cell,
        ulong stableId,
        bool presence = true,
        bool stable = true)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });

        if (presence)
        {
            entityManager.AddComponentData(entity, new GridPresenceTag());
        }

        if (stable)
        {
            entityManager.AddComponentData(entity, new StableEntityId { Value = stableId });
        }

        return entity;
    }

    private Entity CreateRopeEdge(Entity a, Entity b, RopeDefinitionId definitionId)
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = a, B = b });
        entityManager.AddComponentData(edge, new RopeEdgeTag());
        entityManager.AddComponentData(edge, new RopeEdgeDefinitionRef { DefinitionId = definitionId });
        return edge;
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

    private Entity GetSingleEntity<T>()
        where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private T GetSingle<T>()
        where T : unmanaged, IComponentData
    {
        return entityManager.GetComponentData<T>(GetSingleEntity<T>());
    }

    private int Count<T>()
        where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }
}

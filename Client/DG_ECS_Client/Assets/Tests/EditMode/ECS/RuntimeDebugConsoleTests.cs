#if UNITY_EDITOR || DEVELOPMENT_BUILD
using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class RuntimeDebugUtilityTests
{
    private World world;
    private EntityManager entityManager;
    private RuntimeDebugGridEntitySpawnSystem spawnSystem;
    private RuntimeDebugEntityDestroySystem destroySystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("RuntimeDebugUtilityTests");
        entityManager = world.EntityManager;
        spawnSystem = world.CreateSystemManaged<RuntimeDebugGridEntitySpawnSystem>();
        destroySystem = world.CreateSystemManaged<RuntimeDebugEntityDestroySystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void RuntimeDebugSpawnGridEntity_CreatesGridPresenceEntity()
    {
        CreateSpawnRequest(new int2(2, 3), 44, true);

        spawnSystem.Update();

        Assert.That(Count<RuntimeDebugSpawnGridEntityRequest>(), Is.EqualTo(0));
        Assert.That(Count<GridPosition>(), Is.EqualTo(1));
        var source = GetSingleEntity<GridPosition>();
        Assert.That(entityManager.GetComponentData<GridPosition>(source).Value, Is.EqualTo(new int2(2, 3)));
        Assert.That(entityManager.HasComponent<GridPresenceTag>(source), Is.True);
        Assert.That(entityManager.GetComponentData<StableEntityId>(source).Value, Is.EqualTo(44));
    }

    [Test]
    public void RuntimeDebugSpawnGridEntity_AssignsStableEntityId()
    {
        CreateSpawnRequest(new int2(0, 0), 0, false);
        CreateSpawnRequest(new int2(1, 0), 0, false);

        spawnSystem.Update();

        using var query = entityManager.CreateEntityQuery(typeof(StableEntityId), typeof(GridPosition));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(2));
        var a = entityManager.GetComponentData<StableEntityId>(entities[0]).Value;
        var b = entityManager.GetComponentData<StableEntityId>(entities[1]).Value;
        Assert.That(a, Is.Not.EqualTo(0));
        Assert.That(b, Is.Not.EqualTo(0));
        Assert.That(a, Is.Not.EqualTo(b));
        Assert.That(Count<RuntimeDebugStableIdCounter>(), Is.EqualTo(1));
    }

    [Test]
    public void RuntimeDebugSpawnGridEntity_ConsumesRequest()
    {
        var request = CreateSpawnRequest(new int2(1, 1), 7, true);

        spawnSystem.Update();

        Assert.That(entityManager.Exists(request), Is.False);
        Assert.That(Count<RuntimeDebugSpawnGridEntityRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void RuntimeDebugSpawnGridEntity_DoesNotWriteRelationBodyBehaviorOrPresentationFacts()
    {
        CreateSpawnRequest(new int2(5, 6), 56, true);

        spawnSystem.Update();

        Assert.That(Count<TreeChild>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<BodyTag>(), Is.EqualTo(0));
        Assert.That(Count<BodyMember>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRuntime>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorPresentationNodeView>(), Is.EqualTo(0));
        Assert.That(Count<PresentationSource>(), Is.EqualTo(0));
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
    }

    [Test]
    public void RuntimeDebugDestroyEntity_CreatesDestroyRequestThroughEntityLifecycle()
    {
        var target = entityManager.CreateEntity();
        CreateDestroyRequest(target);

        destroySystem.Update();

        Assert.That(entityManager.Exists(target), Is.True);
        Assert.That(entityManager.HasComponent<PendingDestroy>(target), Is.False);
        Assert.That(Count<RuntimeDebugDestroyEntityRequest>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        var destroyRequest = GetSingle<DestroyRequest>();
        Assert.That(destroyRequest.Target, Is.EqualTo(target));
        Assert.That(destroyRequest.Reason.ToString(), Is.EqualTo("RuntimeDebug"));
    }

    [Test]
    public void RuntimeDebugDestroyEntity_SkipsPendingDestroyTarget()
    {
        var target = entityManager.CreateEntity();
        entityManager.AddComponentData(target, new PendingDestroy());
        CreateDestroyRequest(target);

        destroySystem.Update();

        Assert.That(entityManager.Exists(target), Is.True);
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<RuntimeDebugDestroyEntityRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void RuntimeDebugDestroyEntity_DoesNotDestroyTargetDirectly()
    {
        var target = entityManager.CreateEntity();
        CreateDestroyRequest(target);

        destroySystem.Update();

        Assert.That(entityManager.Exists(target), Is.True);
        Assert.That(entityManager.HasComponent<PendingDestroy>(target), Is.False);
    }

    [Test]
    public void RuntimeDebugTickButton_CreatesTickDriverRequest()
    {
        RuntimeDebugUtility.CreateTickDriverRequest(
            entityManager,
            TickPipelineFlags.ActiveGameplay | TickPipelineFlags.AdvanceSimulation);

        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(1));
        var request = GetSingle<TickDriverRequest>();
        Assert.That(request.Flags, Is.EqualTo(TickPipelineFlags.ActiveGameplay | TickPipelineFlags.AdvanceSimulation));
        Assert.That(request.SourceId, Is.EqualTo(RuntimeDebugUtility.DebugSourceId));
        Assert.That(Count<TickPipelineRequest>(), Is.EqualTo(0));
        Assert.That(Count<TickPipelineEvent>(), Is.EqualTo(0));
        Assert.That(Count<SimulationTick>(), Is.EqualTo(0));
    }

    [Test]
    public void RuntimeDebugInspector_ReadsPresentationNodeStateWithoutWritingFacts()
    {
        var source = entityManager.CreateEntity();
        var presentation = entityManager.CreateEntity();
        entityManager.AddComponentData(source, new GridPosition { Value = new int2(3, 4) });
        entityManager.AddComponentData(source, new GridPresenceTag());
        entityManager.AddComponentData(source, new StableEntityId { Value = 34 });
        entityManager.AddComponentData(source, new BehaviorPresentationNodeView
        {
            Source = source,
            Body = Entity.Null,
            TreeRoot = Entity.Null,
            GridPosition = new int2(3, 4),
            StableId = 34,
            Tick = 8
        });
        entityManager.AddComponentData(presentation, new PresentationSource { Source = source });
        entityManager.AddComponentData(presentation, new PresentationNodeState
        {
            Source = source,
            GridPosition = new int2(3, 4),
            StableId = 34,
            Tick = 8
        });

        var inspection = RuntimeDebugUtility.Inspect(entityManager, source);

        Assert.That(inspection.Exists, Is.True);
        Assert.That(inspection.CanUse, Is.True);
        Assert.That(inspection.HasGridPosition, Is.True);
        Assert.That(inspection.HasGridPresence, Is.True);
        Assert.That(inspection.HasStableEntityId, Is.True);
        Assert.That(inspection.HasBehaviorPresentationNodeView, Is.True);
        Assert.That(inspection.HasPresentationNodeState, Is.True);
        Assert.That(inspection.PresentationEntity, Is.EqualTo(presentation));
        Assert.That(Count<RuntimeDebugSpawnGridEntityRequest>(), Is.EqualTo(0));
        Assert.That(Count<RuntimeDebugDestroyEntityRequest>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorPresentationNodeView>(), Is.EqualTo(1));
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(1));
    }

    private Entity CreateSpawnRequest(int2 position, ulong stableId, bool useProvidedStableId)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new RuntimeDebugSpawnGridEntityRequest
        {
            GridPosition = position,
            StableId = stableId,
            UseProvidedStableId = useProvidedStableId ? (byte)1 : (byte)0,
            AddGridBlocker = 0,
            AddRuntimeDebugFixtureTag = 0
        });
        return request;
    }

    private Entity CreateDestroyRequest(Entity target)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new RuntimeDebugDestroyEntityRequest
        {
            Target = target
        });
        return request;
    }

    private T GetSingle<T>() where T : unmanaged, IComponentData
    {
        return entityManager.GetComponentData<T>(GetSingleEntity<T>());
    }

    private Entity GetSingleEntity<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private int Count<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }
}
#endif

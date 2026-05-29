using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;

public sealed class InfrastructureSystemTests
{
    private World world;
    private EntityManager entityManager;

    [SetUp]
    public void SetUp()
    {
        world = new World("InfrastructureSystemTests");
        entityManager = world.EntityManager;
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void SimulationTickSystem_CreatesDefaultSimulationTick()
    {
        world.CreateSystemManaged<SimulationTickSystem>();

        Assert.That(Count<SimulationTick>(), Is.EqualTo(1));
        Assert.That(GetSingleton<SimulationTick>().Value, Is.EqualTo(0));
        Assert.That(Count<AuthorityTick>(), Is.EqualTo(0));
        Assert.That(Count<TickPipelineEvent>(), Is.EqualTo(0));
    }

    [Test]
    public void AuthorityTick_CanBeStoredSeparatelyFromSimulationTick()
    {
        CreateTick(7);
        var authority = entityManager.CreateEntity();
        entityManager.AddComponentData(authority, new AuthorityTick { Value = 3 });

        Assert.That(GetSingleton<SimulationTick>().Value, Is.EqualTo(7));
        Assert.That(GetSingleton<AuthorityTick>().Value, Is.EqualTo(3));
    }

    [Test]
    public void SimulationTickSystem_AdvanceFlagIncrementsByOneAndConsumesRequest()
    {
        var system = world.CreateSystemManaged<SimulationTickSystem>();
        CreateInternalTickPipelineRequest(TickPipelineFlags.AdvanceSimulation | TickPipelineFlags.ActiveGameplay, 9);

        system.Update();

        Assert.That(GetSingleton<SimulationTick>().Value, Is.EqualTo(1));
        Assert.That(Count<TickPipelineRequest>(), Is.EqualTo(0));
        Assert.That(GetSingleton<TickPipelineEvent>().Flags, Is.EqualTo(TickPipelineFlags.AdvanceSimulation | TickPipelineFlags.ActiveGameplay));
        Assert.That(GetSingleton<TickPipelineEvent>().SourceId, Is.EqualTo(9));
    }

    [Test]
    public void SimulationTickSystem_CleanupOnlyRunsPipelineWithoutAdvancingSimulationTick()
    {
        var system = world.CreateSystemManaged<SimulationTickSystem>();
        CreateInternalTickPipelineRequest(TickPipelineFlags.Cleanup, 42);

        system.Update();

        var tickEvent = GetSingleton<TickPipelineEvent>();
        Assert.That(GetSingleton<SimulationTick>().Value, Is.EqualTo(0));
        Assert.That(tickEvent.Flags, Is.EqualTo(TickPipelineFlags.Cleanup));
        Assert.That(tickEvent.SourceId, Is.EqualTo(42));
    }

    [Test]
    public void TickDriverSystem_NoDriverRequest_CreatesCleanupPipelineRequest()
    {
        var system = world.CreateSystemManaged<SimulationTickDriverSystem>();

        system.Update();

        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(0));
        Assert.That(Count<TickPipelineRequest>(), Is.EqualTo(1));
        var request = GetSingleton<TickPipelineRequest>();
        Assert.That(request.Flags, Is.EqualTo(TickPipelineFlags.Cleanup));
        Assert.That(request.SourceId, Is.EqualTo(0));
    }

    [Test]
    public void TickDriverSystem_MergesDriverRequestsAndCreatesInternalRequest()
    {
        var system = world.CreateSystemManaged<SimulationTickDriverSystem>();
        CreateExternalTickDriverRequest(TickPipelineFlags.Cleanup, 7);
        CreateExternalTickDriverRequest(TickPipelineFlags.AdvanceSimulation | TickPipelineFlags.ActiveGameplay, 3);

        system.Update();

        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(0));
        Assert.That(Count<TickPipelineRequest>(), Is.EqualTo(1));
        var request = GetSingleton<TickPipelineRequest>();
        Assert.That(request.Flags, Is.EqualTo(TickPipelineFlags.Cleanup | TickPipelineFlags.AdvanceSimulation | TickPipelineFlags.ActiveGameplay));
        Assert.That(request.SourceId, Is.EqualTo(3));
    }

    [Test]
    public void SimulationTickSystem_MultipleInternalPipelineRequestsAdvanceOnlyOneTick()
    {
        var system = world.CreateSystemManaged<SimulationTickSystem>();
        CreateInternalTickPipelineRequest(TickPipelineFlags.Cleanup, 2);
        CreateInternalTickPipelineRequest(TickPipelineFlags.AdvanceSimulation, 1);

        system.Update();

        Assert.That(GetSingleton<SimulationTick>().Value, Is.EqualTo(1));
        Assert.That(Count<TickPipelineRequest>(), Is.EqualTo(0));
        Assert.That(Count<TickPipelineEvent>(), Is.EqualTo(1));
        Assert.That(GetSingleton<TickPipelineEvent>().Flags, Is.EqualTo(TickPipelineFlags.Cleanup | TickPipelineFlags.AdvanceSimulation));
        Assert.That(GetSingleton<TickPipelineEvent>().SourceId, Is.EqualTo(1));
        Assert.That(Count<AuthorityTick>(), Is.EqualTo(0));
    }

    [Test]
    public void EventCleanupSystem_DestroysTickPipelineEvent()
    {
        var cleanupSystem = world.CreateSystemManaged<EventCleanupSystem>();
        CreateTickPipelineEvent();

        cleanupSystem.Update();

        Assert.That(Count<TickPipelineEvent>(), Is.EqualTo(0));
    }

    [Test]
    public void EventCleanupSystem_DestroysTransientEventsWithoutKnowingEventType()
    {
        var cleanupSystem = world.CreateSystemManaged<EventCleanupSystem>();
        var eventEntity = entityManager.CreateEntity();
        entityManager.AddComponentData(eventEntity, new TransientEventTag());
        entityManager.AddComponentData(eventEntity, new TreeAttachedEvent
        {
            Parent = Entity.Null,
            Child = Entity.Null
        });

        cleanupSystem.Update();

        Assert.That(entityManager.Exists(eventEntity), Is.False);
    }

    [Test]
    public void TransientEventWriter_CreatesEventWithComponent()
    {
        var parent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();

        var eventEntity = TransientEventWriter.Create(entityManager, new TreeAttachedEvent
        {
            Parent = parent,
            Child = child
        });

        Assert.That(entityManager.HasComponent<TreeAttachedEvent>(eventEntity), Is.True);
        var treeEvent = entityManager.GetComponentData<TreeAttachedEvent>(eventEntity);
        Assert.That(treeEvent.Parent, Is.EqualTo(parent));
        Assert.That(treeEvent.Child, Is.EqualTo(child));
    }

    [Test]
    public void TransientEventWriter_AddsTransientEventTag()
    {
        var eventEntity = TransientEventWriter.Create(entityManager, new TreeAttachedEvent
        {
            Parent = Entity.Null,
            Child = Entity.Null
        });

        Assert.That(entityManager.HasComponent<TransientEventTag>(eventEntity), Is.True);
    }

    [Test]
    public void TransientEventWriter_ReturnsCreatedEventEntity()
    {
        var eventEntity = TransientEventWriter.Create(entityManager, new TreeDetachedEvent
        {
            OldParent = Entity.Null,
            Child = Entity.Null
        });

        Assert.That(eventEntity, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.Exists(eventEntity), Is.True);
        Assert.That(Count<TreeDetachedEvent>(), Is.EqualTo(1));
    }

    [Test]
    public void EventCleanupSystem_DestroysWriterCreatedEvent()
    {
        var cleanupSystem = world.CreateSystemManaged<EventCleanupSystem>();
        var eventEntity = TransientEventWriter.Create(entityManager, new TreeAttachedEvent
        {
            Parent = Entity.Null,
            Child = Entity.Null
        });

        cleanupSystem.Update();

        Assert.That(entityManager.Exists(eventEntity), Is.False);
    }

    [Test]
    public void EntityLifecycle_CanUseExistingNonPendingEntity()
    {
        var entity = entityManager.CreateEntity();

        Assert.That(EntityLifecycle.CanUse(entityManager, entity), Is.True);
    }

    [Test]
    public void EntityLifecycle_RejectsPendingDestroyEntity()
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new PendingDestroy());

        Assert.That(EntityLifecycle.CanUse(entityManager, entity), Is.False);
    }

    [Test]
    public void EntityLifecycle_RejectsMissingEntity()
    {
        var entity = entityManager.CreateEntity();
        entityManager.DestroyEntity(entity);

        Assert.That(EntityLifecycle.CanUse(entityManager, entity), Is.False);
    }

    [Test]
    public void EntityLifecycle_TryRequestDestroyCreatesDestroyRequest()
    {
        var target = entityManager.CreateEntity();

        var created = EntityLifecycle.TryRequestDestroy(
            entityManager,
            target,
            new FixedString64Bytes("External"),
            out var request);

        Assert.That(created, Is.True);
        Assert.That(entityManager.Exists(request), Is.True);
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        var destroyRequest = entityManager.GetComponentData<DestroyRequest>(request);
        Assert.That(destroyRequest.Target, Is.EqualTo(target));
        Assert.That(destroyRequest.Reason.ToString(), Is.EqualTo("External"));
    }

    [Test]
    public void EntityLifecycle_TryRequestDestroyRejectsPendingTarget()
    {
        var target = entityManager.CreateEntity();
        entityManager.AddComponentData(target, new PendingDestroy());

        var created = EntityLifecycle.TryRequestDestroy(
            entityManager,
            target,
            new FixedString64Bytes("External"),
            out var request);

        Assert.That(created, Is.False);
        Assert.That(request, Is.EqualTo(Entity.Null));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void DeferredDestroySystem_MarksPendingDestroyAndEmitsDestroyingEvent()
    {
        var system = world.CreateSystemManaged<DeferredDestroySystem>();
        var tickEntity = CreateTick(10);
        var target = entityManager.CreateEntity();
        CreateDestroyRequest(target, new FixedString64Bytes("Despawn"));

        system.Update();

        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<PendingDestroy>(target), Is.False);

        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);
        system.Update();

        Assert.That(entityManager.Exists(target), Is.True);
        Assert.That(entityManager.HasComponent<PendingDestroy>(target), Is.True);
        Assert.That(entityManager.GetComponentData<PendingDestroy>(target).RequestedTick, Is.EqualTo(10));
        Assert.That(entityManager.GetComponentData<DestroyOnTick>(target).Value, Is.EqualTo(11));
        Assert.That(Count<EntityDestroyingEvent>(), Is.EqualTo(1));
        Assert.That(GetSingleton<EntityDestroyingEvent>().Tick, Is.EqualTo(10));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));

        DestroyTickPipelineEvents();
        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);
        system.Update();

        Assert.That(entityManager.Exists(target), Is.True);
        Assert.That(Count<EntityDestroyedEvent>(), Is.EqualTo(0));

        entityManager.SetComponentData(tickEntity, new SimulationTick { Value = 11 });
        DestroyTickPipelineEvents();
        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);
        system.Update();

        Assert.That(entityManager.Exists(target), Is.False);
        Assert.That(Count<EntityDestroyedEvent>(), Is.EqualTo(1));
        Assert.That(GetSingleton<EntityDestroyedEvent>().Tick, Is.EqualTo(11));
    }

    [Test]
    public void DeferredDestroySystem_WaitsWithoutCleanupFlag()
    {
        var system = world.CreateSystemManaged<DeferredDestroySystem>();
        CreateTick(5);
        var target = entityManager.CreateEntity();
        CreateDestroyRequest(target, new FixedString64Bytes("Despawn"));

        CreateTickPipelineEvent(TickPipelineFlags.ActiveGameplay);
        system.Update();

        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<PendingDestroy>(target), Is.False);
        Assert.That(Count<EntityDestroyingEvent>(), Is.EqualTo(0));
    }

    [Test]
    public void DeferredDestroySystem_DefaultCleanupPipelineCanMarkPendingDestroy()
    {
        var driverSystem = world.CreateSystemManaged<SimulationTickDriverSystem>();
        CreateTick(40);
        var tickSystem = world.CreateSystemManaged<SimulationTickSystem>();
        var destroySystem = world.CreateSystemManaged<DeferredDestroySystem>();
        var target = entityManager.CreateEntity();
        CreateDestroyRequest(target, new FixedString64Bytes("DefaultCleanup"));

        driverSystem.Update();
        tickSystem.Update();
        destroySystem.Update();

        Assert.That(GetSingleton<SimulationTick>().Value, Is.EqualTo(40));
        Assert.That(entityManager.HasComponent<PendingDestroy>(target), Is.True);
        Assert.That(entityManager.GetComponentData<PendingDestroy>(target).RequestedTick, Is.EqualTo(40));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(GetSingleton<TickPipelineEvent>().Flags, Is.EqualTo(TickPipelineFlags.Cleanup));
    }

    [Test]
    public void DeferredDestroySystem_IgnoresDuplicateDestroyRequests()
    {
        var system = world.CreateSystemManaged<DeferredDestroySystem>();
        CreateTick(20);
        var target = entityManager.CreateEntity();
        CreateDestroyRequest(target, new FixedString64Bytes("Despawn"));
        CreateDestroyRequest(target, new FixedString64Bytes("GameplayDeath"));

        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);
        system.Update();

        Assert.That(entityManager.Exists(target), Is.True);
        Assert.That(entityManager.GetComponentData<PendingDestroy>(target).Reason.ToString(), Is.EqualTo("Despawn"));
        Assert.That(Count<EntityDestroyingEvent>(), Is.EqualTo(1));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void DeferredDestroySystem_KeepsStringDestroyReason()
    {
        var system = world.CreateSystemManaged<DeferredDestroySystem>();
        CreateTick(30);
        var target = entityManager.CreateEntity();
        CreateDestroyRequest(target, new FixedString64Bytes("QuestCleanup"));

        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);
        system.Update();

        Assert.That(entityManager.GetComponentData<PendingDestroy>(target).Reason.ToString(), Is.EqualTo("QuestCleanup"));
        Assert.That(GetSingleton<EntityDestroyingEvent>().Reason.ToString(), Is.EqualTo("QuestCleanup"));

        DestroyTickPipelineEvents();
        entityManager.SetComponentData(GetSingletonEntity<SimulationTick>(), new SimulationTick { Value = 31 });
        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);
        system.Update();

        Assert.That(GetSingleton<EntityDestroyedEvent>().Reason.ToString(), Is.EqualTo("QuestCleanup"));
    }

    private Entity CreateTick(uint value)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new SimulationTick { Value = value });
        return entity;
    }

    private void CreateDestroyRequest(Entity target, FixedString64Bytes reason)
    {
        EntityLifecycle.TryRequestDestroy(entityManager, target, reason, out _);
    }

    private void CreateExternalTickDriverRequest(
        TickPipelineFlags flags = TickPipelineFlags.AdvanceSimulation,
        uint sourceId = 0)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TickDriverRequest
        {
            Flags = flags,
            SourceId = sourceId
        });
    }

    private void CreateInternalTickPipelineRequest(
        TickPipelineFlags flags = TickPipelineFlags.AdvanceSimulation,
        uint sourceId = 0)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TickPipelineRequest
        {
            Flags = flags,
            SourceId = sourceId
        });
    }

    private Entity CreateTickPipelineEvent(
        TickPipelineFlags flags = TickPipelineFlags.Cleanup,
        uint sourceId = 0)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new TransientEventTag());
        entityManager.AddComponentData(entity, new TickPipelineEvent
        {
            Flags = flags,
            SourceId = sourceId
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

    private T GetSingleton<T>() where T : unmanaged, IComponentData
    {
        return entityManager.GetComponentData<T>(GetSingletonEntity<T>());
    }

    private Entity GetSingletonEntity<T>() where T : unmanaged, IComponentData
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
}

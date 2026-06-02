using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

public sealed class GraphLifecycleSystemTests
{
    private World world;
    private EntityManager entityManager;
    private GraphLifecycleSystem lifecycleSystem;
    private GraphIncidentIndexBuildSystem incidentIndexSystem;
    private GraphIncidentIndexDirtyFromDestroySystem incidentDirtyFromDestroySystem;
    private DeferredDestroySystem destroySystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("GraphLifecycleSystemTests");
        entityManager = world.EntityManager;
        lifecycleSystem = world.CreateSystemManaged<GraphLifecycleSystem>();
        incidentIndexSystem = world.CreateSystemManaged<GraphIncidentIndexBuildSystem>();
        incidentDirtyFromDestroySystem = world.CreateSystemManaged<GraphIncidentIndexDirtyFromDestroySystem>();
        destroySystem = world.CreateSystemManaged<DeferredDestroySystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void CreateRequest_CreatesEdgeWithEdgeTags()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();

        CreateGraphCreateRequest(a, b, structure: true, hard: true, health: true, rope: true, circuit: true, contact: true, deleteBoundary: true);
        UpdateLifecycle();

        var edge = GetSingleEntity<GraphEdge>();
        var graphEdge = entityManager.GetComponentData<GraphEdge>(edge);

        Assert.That(graphEdge.A, Is.EqualTo(a));
        Assert.That(graphEdge.B, Is.EqualTo(b));
        Assert.That(entityManager.HasComponent<StructureEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<HardEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<HealthEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<RopeEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<CircuitEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<ContactEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<DeleteBoundaryEdgeTag>(edge), Is.True);
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void CreateRequest_CopiesRopeDefinitionMetadataToEdge()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();

        CreateGraphCreateRequest(a, b, rope: true, ropeDefinition: BehaviorRopeDefinitionRegistry.LengthTwoId);
        UpdateLifecycle();

        var edge = GetSingleEntity<GraphEdge>();
        var definition = entityManager.GetComponentData<RopeEdgeDefinitionRef>(edge);
        Assert.That(entityManager.HasComponent<RopeEdgeTag>(edge), Is.True);
        Assert.That(definition.DefinitionId.Value, Is.EqualTo(BehaviorRopeDefinitionRegistry.LengthTwoId.Value));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void CreateRequest_CreatesForcedAdjacencyConstraintEdge()
    {
        var endpointA = entityManager.CreateEntity();
        var endpointB = entityManager.CreateEntity();

        CreateGraphCreateRequest(endpointA, endpointB, forcedAdjacency: true);
        UpdateLifecycle();

        var edge = GetSingleEntity<GraphEdge>();
        var graphEdge = entityManager.GetComponentData<GraphEdge>(edge);

        Assert.That(graphEdge.A, Is.EqualTo(endpointA));
        Assert.That(graphEdge.B, Is.EqualTo(endpointB));
        Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(edge), Is.True);
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void CreateRequest_MarksIncidentIndexDirty()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();

        CreateGraphCreateRequest(a, b, hard: true);
        UpdateLifecycle();

        Assert.That(Count<GraphIncidentIndexDirtyTag>(), Is.EqualTo(1));
    }

    [Test]
    public void GraphEdge_CanCarryMultipleEdgeTags()
    {
        var edge = CreateGraphEdge(hard: true, health: true, deleteBoundary: true);

        Assert.That(entityManager.HasComponent<HardEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<HealthEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<DeleteBoundaryEdgeTag>(edge), Is.True);
    }

    [Test]
    public void CreateRequest_ConsumesInvalidEndpointRequest()
    {
        var b = entityManager.CreateEntity();

        CreateGraphCreateRequest(Entity.Null, b, hard: true);
        UpdateLifecycle();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void CreateRequest_ConsumesSelfLoopRequest()
    {
        var a = entityManager.CreateEntity();

        CreateGraphCreateRequest(a, a, hard: true);
        UpdateLifecycle();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void CreateRequest_ConsumesPendingEndpointRequest()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        AddPendingDestroy(a);

        CreateGraphCreateRequest(a, b, hard: true);
        UpdateLifecycle();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void DestroyRequest_EnqueuesDeferredDestroyForGraphEdge()
    {
        var edge = CreateGraphEdge(hard: true);

        CreateGraphDestroyRequest(edge);
        UpdateLifecycle();

        Assert.That(entityManager.Exists(edge), Is.True);
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        Assert.That(Count<GraphDestroyRequest>(), Is.EqualTo(0));

        CreateSimulationTick(12);
        UpdateDeferredDestroy();

        Assert.That(entityManager.Exists(edge), Is.True);
        Assert.That(entityManager.HasComponent<PendingDestroy>(edge), Is.True);
        Assert.That(entityManager.GetComponentData<PendingDestroy>(edge).Reason.ToString(), Is.EqualTo("GraphEdge"));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void DestroyRequest_RopeEdgeUsesDeferredDestroyLifecycle()
    {
        var edge = CreateGraphEdge(rope: true);

        CreateGraphDestroyRequest(edge);
        UpdateLifecycle();

        Assert.That(entityManager.Exists(edge), Is.True);
        Assert.That(entityManager.HasComponent<RopeEdgeTag>(edge), Is.True);
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        Assert.That(Count<GraphDestroyRequest>(), Is.EqualTo(0));

        CreateSimulationTick(12);
        UpdateDeferredDestroy();

        Assert.That(entityManager.Exists(edge), Is.True);
        Assert.That(entityManager.HasComponent<PendingDestroy>(edge), Is.True);
        Assert.That(entityManager.GetComponentData<PendingDestroy>(edge).Reason.ToString(), Is.EqualTo("GraphEdge"));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void DestroyRequest_ForcedAdjacencyEdgeUsesDeferredDestroyLifecycle()
    {
        var edge = CreateGraphEdge(forcedAdjacency: true);

        CreateGraphDestroyRequest(edge);
        UpdateLifecycle();

        Assert.That(entityManager.Exists(edge), Is.True);
        Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(edge), Is.True);
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        Assert.That(Count<GraphDestroyRequest>(), Is.EqualTo(0));

        CreateSimulationTick(12);
        UpdateDeferredDestroy();

        Assert.That(entityManager.Exists(edge), Is.True);
        Assert.That(entityManager.HasComponent<PendingDestroy>(edge), Is.True);
        Assert.That(entityManager.GetComponentData<PendingDestroy>(edge).Reason.ToString(), Is.EqualTo("GraphEdge"));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void DestroyRequest_MarksIncidentIndexDirtyWhenDestroyRequestIsCreated()
    {
        var edge = CreateGraphEdge(hard: true);

        CreateGraphDestroyRequest(edge);
        UpdateLifecycle();

        Assert.That(Count<GraphIncidentIndexDirtyTag>(), Is.EqualTo(1));
    }

    [Test]
    public void DestroyRequest_ConsumesMissingEdgeRequest()
    {
        var missingEdge = entityManager.CreateEntity();
        entityManager.DestroyEntity(missingEdge);

        CreateGraphDestroyRequest(missingEdge);
        UpdateLifecycle();

        Assert.That(Count<GraphDestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void DestroyRequest_ConsumesPendingEdgeRequestWithoutCreatingDestroyRequest()
    {
        var edge = CreateGraphEdge(hard: true);
        AddPendingDestroy(edge);

        CreateGraphDestroyRequest(edge);
        UpdateLifecycle();

        Assert.That(Count<GraphDestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void GraphRetagRequest_UpdatesTagsWithoutChangingEndpoints()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var edge = CreateGraphEdge(a, b, hard: true);

        CreateGraphRetagRequest(edge, health: true, deleteBoundary: true);
        UpdateLifecycle();

        var graphEdge = entityManager.GetComponentData<GraphEdge>(edge);

        Assert.That(graphEdge.A, Is.EqualTo(a));
        Assert.That(graphEdge.B, Is.EqualTo(b));
        Assert.That(entityManager.HasComponent<HardEdgeTag>(edge), Is.False);
        Assert.That(entityManager.HasComponent<HealthEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<DeleteBoundaryEdgeTag>(edge), Is.True);
        Assert.That(Count<GraphRetagRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void GraphRetagRequest_DoesNotMarkIncidentIndexDirty()
    {
        var edge = CreateGraphEdge(hard: true);

        CreateGraphRetagRequest(edge, health: true);
        UpdateLifecycle();

        Assert.That(Count<GraphIncidentIndexDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void GraphRetagRequest_PreservesHealthEdgeTagAsAuthority()
    {
        var edge = CreateGraphEdge(hard: true);

        CreateGraphRetagRequest(edge, health: true);
        UpdateLifecycle();

        Assert.That(entityManager.HasComponent<HardEdgeTag>(edge), Is.False);
        Assert.That(entityManager.HasComponent<HealthEdgeTag>(edge), Is.True);
    }

    [Test]
    public void GraphRetagRequest_ConsumesMissingEdgeRequestWithoutCreatingEdge()
    {
        var missingEdge = entityManager.CreateEntity();
        entityManager.DestroyEntity(missingEdge);

        CreateGraphRetagRequest(missingEdge, hard: true);
        UpdateLifecycle();

        Assert.That(Count<GraphRetagRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void GraphRetagRequest_ConsumesPendingEdgeRequestWithoutChangingTags()
    {
        var edge = CreateGraphEdge(hard: true);
        AddPendingDestroy(edge);

        CreateGraphRetagRequest(edge, deleteBoundary: true);
        UpdateLifecycle();

        Assert.That(Count<GraphRetagRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<HardEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<DeleteBoundaryEdgeTag>(edge), Is.False);
    }

    [Test]
    public void GraphRetagRequest_ConsumesMalformedEdgeWithoutChangingTags()
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new HardEdgeTag());

        CreateGraphRetagRequest(edge, deleteBoundary: true);
        UpdateLifecycle();

        Assert.That(Count<GraphRetagRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<HardEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<DeleteBoundaryEdgeTag>(edge), Is.False);
    }

    [Test]
    public void IncidentIndex_AddsEdgeToBothEndpointBuffers()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var edge = CreateGraphEdge(a, b, hard: true);

        UpdateIncidentIndex();

        Assert.That(BufferContains(a, edge), Is.True);
        Assert.That(BufferContains(b, edge), Is.True);
    }

    [Test]
    public void IncidentIndexBuildJob_IsBurstCompileMarked()
    {
        Assert.That(HasAttribute<GraphIncidentIndexBuildJob>("BurstCompileAttribute"), Is.True);
    }

    [Test]
    public void IncidentIndexBuildJob_OutputsTwoEndpointRecordsForAvailableEdge()
    {
        var edge = new Entity { Index = 1, Version = 1 };
        var a = new Entity { Index = 2, Version = 1 };
        var b = new Entity { Index = 3, Version = 1 };
        var inputs = new NativeList<GraphIncidentIndexBuildInput>(1, Allocator.TempJob);
        var incidents = new NativeList<GraphIncidentIndexBuildRecord>(2, Allocator.TempJob);

        try
        {
            inputs.Add(new GraphIncidentIndexBuildInput
            {
                Edge = edge,
                A = a,
                B = b,
                EdgeAvailable = 1,
                AAvailable = 1,
                BAvailable = 1
            });

            var job = new GraphIncidentIndexBuildJob
            {
                Inputs = inputs,
                IncidentRecords = incidents
            };

            job.Schedule().Complete();

            Assert.That(incidents.Length, Is.EqualTo(2));
            Assert.That(incidents[0].Endpoint, Is.EqualTo(a));
            Assert.That(incidents[0].Edge, Is.EqualTo(edge));
            Assert.That(incidents[1].Endpoint, Is.EqualTo(b));
            Assert.That(incidents[1].Edge, Is.EqualTo(edge));
        }
        finally
        {
            incidents.Dispose();
            inputs.Dispose();
        }
    }

    [Test]
    public void IncidentIndexBuildJob_SkipsUnavailableEdgeOrEndpoint()
    {
        var edge = new Entity { Index = 1, Version = 1 };
        var a = new Entity { Index = 2, Version = 1 };
        var b = new Entity { Index = 3, Version = 1 };
        var inputs = new NativeList<GraphIncidentIndexBuildInput>(3, Allocator.TempJob);
        var incidents = new NativeList<GraphIncidentIndexBuildRecord>(6, Allocator.TempJob);

        try
        {
            inputs.Add(new GraphIncidentIndexBuildInput
            {
                Edge = edge,
                A = a,
                B = b,
                EdgeAvailable = 0,
                AAvailable = 1,
                BAvailable = 1
            });
            inputs.Add(new GraphIncidentIndexBuildInput
            {
                Edge = edge,
                A = a,
                B = b,
                EdgeAvailable = 1,
                AAvailable = 0,
                BAvailable = 1
            });
            inputs.Add(new GraphIncidentIndexBuildInput
            {
                Edge = edge,
                A = a,
                B = b,
                EdgeAvailable = 1,
                AAvailable = 1,
                BAvailable = 0
            });

            var job = new GraphIncidentIndexBuildJob
            {
                Inputs = inputs,
                IncidentRecords = incidents
            };

            job.Schedule().Complete();

            Assert.That(incidents.Length, Is.EqualTo(0));
        }
        finally
        {
            incidents.Dispose();
            inputs.Dispose();
        }
    }

    [Test]
    public void IncidentIndex_ActiveGameplayWithoutDirtyKeepsExistingBuffers()
    {
        var a = entityManager.CreateEntity();
        var stale = entityManager.CreateEntity();
        entityManager.AddBuffer<GraphIncidentEdge>(a).Add(new GraphIncidentEdge { Edge = stale });

        UpdateIncidentIndex(TickPipelineFlags.ActiveGameplay, markDirty: false);

        Assert.That(IncidentCount(a), Is.EqualTo(1));
        Assert.That(BufferContains(a, stale), Is.True);
    }

    [Test]
    public void IncidentIndex_CleanupWithoutDirtyKeepsExistingBuffers()
    {
        var a = entityManager.CreateEntity();
        var stale = entityManager.CreateEntity();
        entityManager.AddBuffer<GraphIncidentEdge>(a).Add(new GraphIncidentEdge { Edge = stale });

        UpdateIncidentIndex(TickPipelineFlags.Cleanup, markDirty: false);

        Assert.That(IncidentCount(a), Is.EqualTo(1));
        Assert.That(BufferContains(a, stale), Is.True);
    }

    [Test]
    public void IncidentIndex_ReplacesStaleBuffers()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var stale = entityManager.CreateEntity();
        var edge = CreateGraphEdge(a, b, hard: true);
        entityManager.AddBuffer<GraphIncidentEdge>(a).Add(new GraphIncidentEdge { Edge = stale });

        UpdateIncidentIndex();

        Assert.That(IncidentCount(a), Is.EqualTo(1));
        Assert.That(BufferContains(a, edge), Is.True);
        Assert.That(BufferContains(a, stale), Is.False);
    }

    [Test]
    public void IncidentIndex_DirtyRebuildClearsDirty()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var edge = CreateGraphEdge(a, b, hard: true);

        UpdateIncidentIndex();

        Assert.That(BufferContains(a, edge), Is.True);
        Assert.That(Count<GraphIncidentIndexDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void IncidentIndex_SkipsPendingDestroyEdge()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        var edge = CreateGraphEdge(a, b, hard: true);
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
        CreateGraphEdge(a, b, hard: true);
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
        var edge = CreateGraphEdge(a, b, hard: true);

        UpdateIncidentIndex(TickPipelineFlags.PassiveSimulation);

        Assert.That(IncidentCount(a), Is.EqualTo(0));
        Assert.That(IncidentCount(b), Is.EqualTo(0));

        UpdateIncidentIndex(TickPipelineFlags.Cleanup);

        Assert.That(BufferContains(a, edge), Is.True);
        Assert.That(BufferContains(b, edge), Is.True);
    }

    [Test]
    public void IncidentDirtyFromDestroy_GraphEdgeDestroyingEventMarksDirty()
    {
        var edge = CreateGraphEdge(hard: true);
        CreateDestroyingEvent(edge);

        UpdateIncidentDirtyFromDestroy();

        Assert.That(Count<GraphIncidentIndexDirtyTag>(), Is.EqualTo(1));
    }

    [Test]
    public void IncidentDirtyFromDestroy_EndpointDestroyingEventMarksDirty()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        CreateGraphEdge(a, b, hard: true);
        CreateDestroyingEvent(a);

        UpdateIncidentDirtyFromDestroy();

        Assert.That(Count<GraphIncidentIndexDirtyTag>(), Is.EqualTo(1));
    }

    [Test]
    public void LifecycleSystem_WaitsForActiveGameplayFlag()
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        CreateGraphCreateRequest(a, b, hard: true);

        lifecycleSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(1));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));

        UpdateLifecycle(TickPipelineFlags.Cleanup);

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(1));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));

        UpdateLifecycle();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(1));
    }

    [Test]
    public void GraphLifecycle_DoesNotCreateEdgeFromTreeMembershipAlone()
    {
        var parent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();
        entityManager.AddComponentData(child, new TreeChild
        {
            Parent = parent,
            NextSibling = Entity.Null
        });

        UpdateLifecycle();

        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    private Entity CreateGraphEdge(
        bool structure = false,
        bool hard = false,
        bool health = false,
        bool rope = false,
        bool forcedAdjacency = false,
        bool circuit = false,
        bool contact = false,
        bool deleteBoundary = false)
    {
        var a = entityManager.CreateEntity();
        var b = entityManager.CreateEntity();
        return CreateGraphEdge(a, b, structure, hard, health, rope, forcedAdjacency, circuit, contact, deleteBoundary);
    }

    private Entity CreateGraphEdge(
        Entity a,
        Entity b,
        bool structure = false,
        bool hard = false,
        bool health = false,
        bool rope = false,
        bool forcedAdjacency = false,
        bool circuit = false,
        bool contact = false,
        bool deleteBoundary = false)
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge
        {
            A = a,
            B = b
        });
        AddEdgeTags(edge, structure, hard, health, rope, forcedAdjacency, circuit, contact, deleteBoundary);
        return edge;
    }

    private void CreateGraphCreateRequest(
        Entity a,
        Entity b,
        bool structure = false,
        bool hard = false,
        bool health = false,
        bool rope = false,
        bool forcedAdjacency = false,
        bool circuit = false,
        bool contact = false,
        bool deleteBoundary = false,
        RopeDefinitionId ropeDefinition = default)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GraphCreateRequest
        {
            A = a,
            B = b
        });
        AddEdgeTags(request, structure, hard, health, rope, forcedAdjacency, circuit, contact, deleteBoundary);

        if (ropeDefinition.Value != 0)
        {
            entityManager.AddComponentData(request, new RopeEdgeDefinitionRef { DefinitionId = ropeDefinition });
        }
    }

    private void CreateGraphDestroyRequest(Entity edge)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GraphDestroyRequest
        {
            Edge = edge
        });
    }

    private void CreateGraphRetagRequest(
        Entity edge,
        bool structure = false,
        bool hard = false,
        bool health = false,
        bool rope = false,
        bool forcedAdjacency = false,
        bool circuit = false,
        bool contact = false,
        bool deleteBoundary = false)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GraphRetagRequest
        {
            Edge = edge
        });
        AddEdgeTags(request, structure, hard, health, rope, forcedAdjacency, circuit, contact, deleteBoundary);
    }

    private void AddEdgeTags(
        Entity entity,
        bool structure,
        bool hard,
        bool health,
        bool rope,
        bool forcedAdjacency,
        bool circuit,
        bool contact,
        bool deleteBoundary)
    {
        if (structure)
        {
            entityManager.AddComponentData(entity, new StructureEdgeTag());
        }

        if (hard)
        {
            entityManager.AddComponentData(entity, new HardEdgeTag());
        }

        if (health)
        {
            entityManager.AddComponentData(entity, new HealthEdgeTag());
        }

        if (rope)
        {
            entityManager.AddComponentData(entity, new RopeEdgeTag());
        }

        if (forcedAdjacency)
        {
            entityManager.AddComponentData(entity, new ForcedAdjacencyConstraintEdgeTag());
        }

        if (circuit)
        {
            entityManager.AddComponentData(entity, new CircuitEdgeTag());
        }

        if (contact)
        {
            entityManager.AddComponentData(entity, new ContactEdgeTag());
        }

        if (deleteBoundary)
        {
            entityManager.AddComponentData(entity, new DeleteBoundaryEdgeTag());
        }
    }

    private void AddPendingDestroy(Entity entity)
    {
        entityManager.AddComponentData(entity, new PendingDestroy
        {
            RequestedTick = 0
        });
    }

    private void UpdateLifecycle(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        var tickEvent = CreateTickPipelineEvent(flags);
        lifecycleSystem.Update();
        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateIncidentIndex(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay, bool markDirty = true)
    {
        if (markDirty)
        {
            MarkIncidentIndexDirty();
        }

        var tickEvent = CreateTickPipelineEvent(flags);
        incidentIndexSystem.Update();
        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateIncidentDirtyFromDestroy()
    {
        var tickEvent = CreateTickPipelineEvent(TickPipelineFlags.Cleanup);
        incidentDirtyFromDestroySystem.Update();
        entityManager.DestroyEntity(tickEvent);
    }

    private void UpdateDeferredDestroy()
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
            Flags = flags
        });
        return tickEvent;
    }

    private void CreateDestroyingEvent(Entity target)
    {
        var eventEntity = entityManager.CreateEntity();
        entityManager.AddComponentData(eventEntity, new TransientEventTag());
        entityManager.AddComponentData(eventEntity, new EntityDestroyingEvent
        {
            Target = target
        });
    }

    private void MarkIncidentIndexDirty()
    {
        GraphIncidentIndexDirty.Mark(entityManager);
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
        if (!entityManager.HasBuffer<GraphIncidentEdge>(entity))
        {
            return 0;
        }

        return entityManager.GetBuffer<GraphIncidentEdge>(entity).Length;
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
    private bool BufferContains(Entity entity, Entity edge)
    {
        if (!entityManager.HasBuffer<GraphIncidentEdge>(entity))
        {
            return false;
        }

        var buffer = entityManager.GetBuffer<GraphIncidentEdge>(entity);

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

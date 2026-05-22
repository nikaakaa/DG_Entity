// using NUnit.Framework;
// using Unity.Collections;
// using Unity.Entities;
// using Unity.Mathematics;
// using Unity.Transforms;

// public sealed class PresentationSystemTests
// {
//     private World world;
//     private EntityManager entityManager;
//     private PresentationProjectionSystem projectionSystem;
//     private PresentationCueBridgeSystem cueBridgeSystem;

//     [SetUp]
//     public void SetUp()
//     {
//         world = new World("PresentationSystemTests");
//         entityManager = world.EntityManager;
//         projectionSystem = world.CreateSystemManaged<PresentationProjectionSystem>();
//         cueBridgeSystem = world.CreateSystemManaged<PresentationCueBridgeSystem>();
//     }

//     [TearDown]
//     public void TearDown()
//     {
//         world.Dispose();
//     }

//     [Test]
//     public void PresentationPrefabCatalog_CanStorePrefabEntityReferences()
//     {
//         var nodePrefab = CreatePresentationPrefab();
//         var relationPrefab = CreatePresentationPrefab();
//         CreateCatalog(nodePrefab, relationPrefab);

//         var catalog = GetSingle<PresentationPrefabCatalog>();

//         Assert.That(catalog.NodePrefab, Is.EqualTo(nodePrefab));
//         Assert.That(catalog.RelationPrefab, Is.EqualTo(relationPrefab));
//     }

//     [Test]
//     public void PresentationProjection_CreatesNodeForGridPositionSource()
//     {
//         var nodePrefab = CreatePresentationPrefab();
//         CreateCatalog(nodePrefab, Entity.Null);
//         CreateTick(5);
//         var source = CreateGridEntity(new int2(2, 3), 99);

//         UpdateProjection();

//         Assert.That(Count<PresentationNodeState>(), Is.EqualTo(1));
//         var node = GetSingleEntity<PresentationNodeState>();
//         var state = entityManager.GetComponentData<PresentationNodeState>(node);
//         Assert.That(entityManager.GetComponentData<PresentationSource>(node).Source, Is.EqualTo(source));
//         Assert.That(state.Source, Is.EqualTo(source));
//         Assert.That(state.GridPosition, Is.EqualTo(new int2(2, 3)));
//         Assert.That(state.StableId, Is.EqualTo(99));
//         Assert.That(state.Tick, Is.EqualTo(5));
//         Assert.That(entityManager.GetComponentData<LocalTransform>(node).Position, Is.EqualTo(new float3(2f, 0f, 3f)));
//     }

//     [Test]
//     public void PresentationProjection_UpdatesNodePosition()
//     {
//         var nodePrefab = CreatePresentationPrefab();
//         CreateCatalog(nodePrefab, Entity.Null);
//         var source = CreateGridEntity(new int2(0, 0));

//         UpdateProjection();
//         entityManager.SetComponentData(source, new GridPosition { Value = new int2(4, -2) });
//         UpdateProjection();

//         Assert.That(Count<PresentationNodeState>(), Is.EqualTo(1));
//         var node = GetSingleEntity<PresentationNodeState>();
//         Assert.That(entityManager.GetComponentData<PresentationNodeState>(node).GridPosition, Is.EqualTo(new int2(4, -2)));
//         Assert.That(entityManager.GetComponentData<LocalTransform>(node).Position, Is.EqualTo(new float3(4f, 0f, -2f)));
//     }

//     [Test]
//     public void PresentationProjection_SkipsPendingDestroyNodeSource()
//     {
//         var nodePrefab = CreatePresentationPrefab();
//         CreateCatalog(nodePrefab, Entity.Null);
//         var source = CreateGridEntity(new int2(1, 1));
//         entityManager.AddComponentData(source, new PendingDestroy());

//         UpdateProjection();

//         Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
//     }

//     [Test]
//     public void PresentationProjection_CleansNodeWhenSourceBecomesPendingDestroy()
//     {
//         var nodePrefab = CreatePresentationPrefab();
//         CreateCatalog(nodePrefab, Entity.Null);
//         var source = CreateGridEntity(new int2(1, 1));

//         UpdateProjection();
//         entityManager.AddComponentData(source, new PendingDestroy());
//         UpdateProjection();

//         Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
//     }

//     [Test]
//     public void PresentationProjection_CreatesRelationForValidRelationEdge()
//     {
//         var relationPrefab = CreatePresentationPrefab();
//         CreateCatalog(Entity.Null, relationPrefab);
//         var a = CreateGridEntity(new int2(0, 0));
//         var b = CreateGridEntity(new int2(1, 0));
//         var edge = CreateRelationEdge(a, b);

//         UpdateProjection();

//         Assert.That(Count<PresentationRelationState>(), Is.EqualTo(1));
//         var relationPresentation = GetSingleEntity<PresentationRelationState>();
//         var state = entityManager.GetComponentData<PresentationRelationState>(relationPresentation);
//         Assert.That(entityManager.GetComponentData<PresentationSource>(relationPresentation).Source, Is.EqualTo(edge));
//         Assert.That(state.SourceEdge, Is.EqualTo(edge));
//         Assert.That(state.A, Is.EqualTo(a));
//         Assert.That(state.B, Is.EqualTo(b));
//     }

//     [Test]
//     public void PresentationProjection_SkipsPendingDestroyRelationEdge()
//     {
//         var relationPrefab = CreatePresentationPrefab();
//         CreateCatalog(Entity.Null, relationPrefab);
//         var a = CreateGridEntity(new int2(0, 0));
//         var b = CreateGridEntity(new int2(1, 0));
//         var edge = CreateRelationEdge(a, b);
//         entityManager.AddComponentData(edge, new PendingDestroy());

//         UpdateProjection();

//         Assert.That(Count<PresentationRelationState>(), Is.EqualTo(0));
//     }

//     [Test]
//     public void PresentationProjection_SkipsRelationWhenEndpointIsPendingDestroy()
//     {
//         var relationPrefab = CreatePresentationPrefab();
//         CreateCatalog(Entity.Null, relationPrefab);
//         var a = CreateGridEntity(new int2(0, 0));
//         var b = CreateGridEntity(new int2(1, 0));
//         CreateRelationEdge(a, b);
//         entityManager.AddComponentData(b, new PendingDestroy());

//         UpdateProjection();

//         Assert.That(Count<PresentationRelationState>(), Is.EqualTo(0));
//     }

//     [Test]
//     public void PresentationProjection_WaitsWithoutCatalog()
//     {
//         CreateGridEntity(new int2(1, 1));
//         UpdateProjection();

//         Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
//         Assert.That(Count<PresentationRelationState>(), Is.EqualTo(0));
//         Assert.That(Count<PresentationSource>(), Is.EqualTo(0));
//     }

//     [Test]
//     public void PresentationProjection_DoesNotWriteDomainFacts()
//     {
//         var nodePrefab = CreatePresentationPrefab();
//         CreateCatalog(nodePrefab, Entity.Null);
//         var source = CreateGridEntity(new int2(2, 2));

//         UpdateProjection();

//         Assert.That(entityManager.GetComponentData<GridPosition>(source).Value, Is.EqualTo(new int2(2, 2)));
//         Assert.That(entityManager.HasComponent<PresentationSource>(source), Is.False);
//         Assert.That(entityManager.HasComponent<PresentationNodeState>(source), Is.False);
//     }

//     [Test]
//     public void PresentationCueBridge_CreatesDisplacementCue()
//     {
//         var subject = entityManager.CreateEntity();
//         TransientEventWriter.Create(entityManager, new SubjectDisplacementResult
//         {
//             Subject = subject,
//             Succeeded = false,
//             FailureKind = SubjectDisplacementFailureKind.BlockedByExternalGridBlocker
//         });

//         cueBridgeSystem.Update();

//         Assert.That(Count<PresentationDisplacementCue>(), Is.EqualTo(1));
//         var cue = GetSingle<PresentationDisplacementCue>();
//         Assert.That(cue.Subject, Is.EqualTo(subject));
//         Assert.That(cue.Succeeded, Is.False);
//         Assert.That(cue.FailureKind, Is.EqualTo(SubjectDisplacementFailureKind.BlockedByExternalGridBlocker));
//         Assert.That(entityManager.HasComponent<TransientEventTag>(GetSingleEntity<PresentationDisplacementCue>()), Is.True);
//     }

//     [Test]
//     public void PresentationCueBridge_CreatesDestroyingAndDestroyedCues()
//     {
//         var target = entityManager.CreateEntity();
//         TransientEventWriter.Create(entityManager, new EntityDestroyingEvent
//         {
//             Target = target,
//             Tick = 7
//         });
//         TransientEventWriter.Create(entityManager, new EntityDestroyedEvent
//         {
//             Target = target,
//             Tick = 8
//         });

//         cueBridgeSystem.Update();

//         Assert.That(Count<PresentationDestroyingCue>(), Is.EqualTo(1));
//         Assert.That(Count<PresentationDestroyedCue>(), Is.EqualTo(1));
//         Assert.That(GetSingle<PresentationDestroyingCue>().Source, Is.EqualTo(target));
//         Assert.That(GetSingle<PresentationDestroyingCue>().Tick, Is.EqualTo(7));
//         Assert.That(GetSingle<PresentationDestroyedCue>().Source, Is.EqualTo(target));
//         Assert.That(GetSingle<PresentationDestroyedCue>().Tick, Is.EqualTo(8));
//     }

//     private void UpdateProjection()
//     {
//         CreateTickPipelineEvent();
//         projectionSystem.Update();
//         DestroyTickPipelineEvents();
//     }

//     private Entity CreatePresentationPrefab()
//     {
//         var prefab = entityManager.CreateEntity();
//         entityManager.AddComponentData(prefab, new Prefab());
//         entityManager.AddComponentData(prefab, LocalTransform.Identity);
//         return prefab;
//     }

//     private Entity CreateCatalog(Entity nodePrefab, Entity relationPrefab)
//     {
//         var catalog = entityManager.CreateEntity();
//         entityManager.AddComponentData(catalog, new PresentationPrefabCatalog
//         {
//             NodePrefab = nodePrefab,
//             RelationPrefab = relationPrefab
//         });
//         return catalog;
//     }

//     private Entity CreateGridEntity(int2 position, ulong stableId = 0)
//     {
//         var entity = entityManager.CreateEntity();
//         entityManager.AddComponentData(entity, new GridPosition { Value = position });

//         if (stableId != 0)
//         {
//             entityManager.AddComponentData(entity, new StableEntityId { Value = stableId });
//         }

//         return entity;
//     }

//     private Entity CreateRelationEdge(Entity a, Entity b)
//     {
//         var edge = entityManager.CreateEntity();
//         entityManager.AddComponentData(edge, new RelationEdge
//         {
//             A = a,
//             B = b
//         });
//         return edge;
//     }

//     private Entity CreateTick(uint value)
//     {
//         var tick = entityManager.CreateEntity();
//         entityManager.AddComponentData(tick, new SimulationTick { Value = value });
//         return tick;
//     }

//     private Entity CreateTickPipelineEvent()
//     {
//         var tickEvent = entityManager.CreateEntity();
//         entityManager.AddComponentData(tickEvent, new TransientEventTag());
//         entityManager.AddComponentData(tickEvent, new TickPipelineEvent
//         {
//             Flags = TickPipelineFlags.ActiveGameplay,
//             SourceId = 0
//         });
//         return tickEvent;
//     }

//     private void DestroyTickPipelineEvents()
//     {
//         using var query = entityManager.CreateEntityQuery(typeof(TickPipelineEvent));
//         using var entities = query.ToEntityArray(Allocator.Temp);

//         for (int i = 0; i < entities.Length; i++)
//         {
//             entityManager.DestroyEntity(entities[i]);
//         }
//     }

//     private T GetSingle<T>() where T : unmanaged, IComponentData
//     {
//         return entityManager.GetComponentData<T>(GetSingleEntity<T>());
//     }

//     private Entity GetSingleEntity<T>() where T : unmanaged, IComponentData
//     {
//         using var query = entityManager.CreateEntityQuery(typeof(T));
//         using var entities = query.ToEntityArray(Allocator.Temp);
//         Assert.That(entities.Length, Is.EqualTo(1));
//         return entities[0];
//     }

//     private int Count<T>() where T : unmanaged, IComponentData
//     {
//         using var query = entityManager.CreateEntityQuery(typeof(T));
//         using var entities = query.ToEntityArray(Allocator.Temp);
//         return entities.Length;
//     }
// }

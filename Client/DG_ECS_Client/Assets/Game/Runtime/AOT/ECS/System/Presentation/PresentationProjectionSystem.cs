// using Unity.Collections;
// using Unity.Entities;
// using Unity.Mathematics;
// using Unity.Transforms;

// [UpdateInGroup(typeof(TickEndSystemGroup))]
// [UpdateAfter(typeof(SubjectDisplacementSystem))]
// public partial class PresentationProjectionSystem : SystemBase
// {
//     protected override void OnCreate()
//     {
//         RequireForUpdate<TickPipelineEvent>();
//         RequireForUpdate<PresentationPrefabCatalog>();
//     }

//     protected override void OnUpdate()
//     {
//         var catalog = SystemAPI.GetSingleton<PresentationPrefabCatalog>();
//         var tick = GetCurrentTick();

//         if (catalog.NodePrefab != Entity.Null)
//         {
//             ProjectNodes(catalog.NodePrefab, tick);
//         }

//         if (catalog.RelationPrefab != Entity.Null)
//         {
//             ProjectRelations(catalog.RelationPrefab, tick);
//         }

//         CleanupUnavailablePresentations();
//     }

//     private uint GetCurrentTick()
//     {
//         return SystemAPI.TryGetSingleton<SimulationTick>(out var tick)
//             ? tick.Value
//             : 0;
//     }

//     private void ProjectNodes(Entity prefab, uint tick)
//     {
//         var query = EntityManager.CreateEntityQuery(typeof(GridPosition));
//         var sources = query.ToEntityArray(Allocator.Temp);

//         for (int i = 0; i < sources.Length; i++)
//         {
//             var source = sources[i];

//             if (!EntityLifecycle.CanUse(EntityManager, source) || EntityManager.HasComponent<PresentationSource>(source))
//             {
//                 continue;
//             }

//             var presentation = FindPresentation(source, typeof(PresentationNodeState));

//             if (presentation == Entity.Null)
//             {
//                 presentation = EntityManager.Instantiate(prefab);
//                 SetPresentationSource(presentation, source);
//             }

//             var gridPosition = EntityManager.GetComponentData<GridPosition>(source).Value;
//             SetNodeState(presentation, source, gridPosition, tick);
//             SetTransform(presentation, gridPosition);
//         }

//         sources.Dispose();
//         query.Dispose();
//     }

//     private void ProjectRelations(Entity prefab, uint tick)
//     {
//         var query = EntityManager.CreateEntityQuery(typeof(RelationEdge));
//         var edges = query.ToEntityArray(Allocator.Temp);

//         for (int i = 0; i < edges.Length; i++)
//         {
//             var edge = edges[i];

//             if (!IsAvailableRelation(edge))
//             {
//                 continue;
//             }

//             var relation = EntityManager.GetComponentData<RelationEdge>(edge);
//             var presentation = FindPresentation(edge, typeof(PresentationRelationState));

//             if (presentation == Entity.Null)
//             {
//                 presentation = EntityManager.Instantiate(prefab);
//                 SetPresentationSource(presentation, edge);
//             }

//             SetRelationState(presentation, edge, relation, tick);
//         }

//         edges.Dispose();
//         query.Dispose();
//     }

//     private bool IsAvailableRelation(Entity edge)
//     {
//         if (!EntityLifecycle.CanUse(EntityManager, edge) || !EntityManager.HasComponent<RelationEdge>(edge))
//         {
//             return false;
//         }

//         var relation = EntityManager.GetComponentData<RelationEdge>(edge);
//         return EntityLifecycle.CanUse(EntityManager, relation.A)
//             && EntityLifecycle.CanUse(EntityManager, relation.B);
//     }

//     private Entity FindPresentation(Entity source, ComponentType stateType)
//     {
//         var query = EntityManager.CreateEntityQuery(typeof(PresentationSource), stateType);
//         var presentations = query.ToEntityArray(Allocator.Temp);

//         for (int i = 0; i < presentations.Length; i++)
//         {
//             var presentation = presentations[i];
//             var presentationSource = EntityManager.GetComponentData<PresentationSource>(presentation);

//             if (presentationSource.Source == source)
//             {
//                 presentations.Dispose();
//                 query.Dispose();
//                 return presentation;
//             }
//         }

//         presentations.Dispose();
//         query.Dispose();
//         return Entity.Null;
//     }

//     private void SetPresentationSource(Entity presentation, Entity source)
//     {
//         var presentationSource = new PresentationSource { Source = source };

//         if (EntityManager.HasComponent<PresentationSource>(presentation))
//         {
//             EntityManager.SetComponentData(presentation, presentationSource);
//             return;
//         }

//         EntityManager.AddComponentData(presentation, presentationSource);
//     }

//     private void SetNodeState(Entity presentation, Entity source, int2 gridPosition, uint tick)
//     {
//         var state = new PresentationNodeState
//         {
//             Source = source,
//             GridPosition = gridPosition,
//             StableId = EntityManager.HasComponent<StableEntityId>(source)
//                 ? EntityManager.GetComponentData<StableEntityId>(source).Value
//                 : 0,
//             Tick = tick
//         };

//         if (EntityManager.HasComponent<PresentationNodeState>(presentation))
//         {
//             EntityManager.SetComponentData(presentation, state);
//             return;
//         }

//         EntityManager.AddComponentData(presentation, state);
//     }

//     private void SetRelationState(Entity presentation, Entity edge, RelationEdge relation, uint tick)
//     {
//         var state = new PresentationRelationState
//         {
//             SourceEdge = edge,
//             A = relation.A,
//             B = relation.B,
//             Tick = tick
//         };

//         if (EntityManager.HasComponent<PresentationRelationState>(presentation))
//         {
//             EntityManager.SetComponentData(presentation, state);
//             return;
//         }

//         EntityManager.AddComponentData(presentation, state);
//     }

//     private void SetTransform(Entity presentation, int2 gridPosition)
//     {
//         var transform = LocalTransform.FromPosition(new float3(gridPosition.x, 0f, gridPosition.y));

//         if (EntityManager.HasComponent<LocalTransform>(presentation))
//         {
//             EntityManager.SetComponentData(presentation, transform);
//             return;
//         }

//         EntityManager.AddComponentData(presentation, transform);
//     }

//     private void CleanupUnavailablePresentations()
//     {
//         var query = EntityManager.CreateEntityQuery(typeof(PresentationSource));
//         var presentations = query.ToEntityArray(Allocator.Temp);

//         for (int i = 0; i < presentations.Length; i++)
//         {
//             var presentation = presentations[i];
//             var source = EntityManager.GetComponentData<PresentationSource>(presentation).Source;

//             if (EntityManager.HasComponent<PresentationNodeState>(presentation)
//                 && !EntityLifecycle.CanUse(EntityManager, source))
//             {
//                 EntityManager.DestroyEntity(presentation);
//                 continue;
//             }

//             if (EntityManager.HasComponent<PresentationRelationState>(presentation)
//                 && !IsAvailableRelation(source))
//             {
//                 EntityManager.DestroyEntity(presentation);
//             }
//         }

//         presentations.Dispose();
//         query.Dispose();
//     }
// }

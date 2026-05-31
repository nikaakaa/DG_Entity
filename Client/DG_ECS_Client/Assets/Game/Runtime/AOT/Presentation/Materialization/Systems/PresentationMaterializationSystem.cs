using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(BehaviorPresentationNodeEmissionSystem))]
public partial class PresentationMaterializationSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        if (!SystemAPI.TryGetSingleton<PresentationPrefabCatalog>(out var catalog))
        {
            return;
        }

        if (catalog.NodePrefab != Entity.Null)
        {
            using var nodePresentations = BuildPresentationIndex(
                ComponentType.ReadOnly<PresentationNodeState>(),
                CountEntities(typeof(BehaviorPresentationNodeView)));
            using var nodeViewSources = BuildUsableNodeViewSourceSet();
            MaterializeNodes(catalog.NodePrefab, nodePresentations);
            DestroyStaleNodePresentations(nodeViewSources);
        }

        if (catalog.RelationPrefab != Entity.Null)
        {
            using var relationPresentations = BuildPresentationIndex(
                ComponentType.ReadOnly<PresentationRelationState>(),
                CountEntities(typeof(BehaviorPresentationRelationView)));
            MaterializeRelations(catalog.RelationPrefab, relationPresentations);

            using var rigidBodyPresentations = BuildPresentationIndex(
                ComponentType.ReadOnly<PresentationBodyDebugState<RigidBodyScopeTag>>(),
                CountEntities(typeof(BehaviorPresentationBodyView<RigidBodyScopeTag>)));
            MaterializeBodyDebug<RigidBodyScopeTag>(catalog.RelationPrefab, rigidBodyPresentations);

            using var healthBodyPresentations = BuildPresentationIndex(
                ComponentType.ReadOnly<PresentationBodyDebugState<HealthBodyScopeTag>>(),
                CountEntities(typeof(BehaviorPresentationBodyView<HealthBodyScopeTag>)));
            MaterializeBodyDebug<HealthBodyScopeTag>(catalog.RelationPrefab, healthBodyPresentations);
        }

        ConsumeDisplacementCues();
        ConsumeDestroyingCues();
        ApplyDestroyedCues();
    }

    private void MaterializeNodes(Entity prefab, NativeParallelHashMap<Entity, Entity> presentationsBySource)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorPresentationNodeView));
        using var views = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < views.Length; i++)
        {
            var view = EntityManager.GetComponentData<BehaviorPresentationNodeView>(views[i]);
            presentationsBySource.TryGetValue(view.Source, out var presentation);

            if (presentation == Entity.Null)
            {
                presentation = EntityManager.Instantiate(prefab);
                SetPresentationSource(presentation, view.Source);
                presentationsBySource.TryAdd(view.Source, presentation);
            }

            SetNodeState(presentation, view);

            if (!EntityManager.HasComponent<PresentationBodyAnimationOwnership>(presentation))
            {
                SetTransform(presentation, view.GridPosition);
            }
        }
    }

    private void DestroyStaleNodePresentations(NativeParallelHashSet<Entity> usableViewSources)
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<PresentationSource>(), ComponentType.ReadOnly<PresentationNodeState>());
        using var presentations = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < presentations.Length; i++)
        {
            var presentation = presentations[i];
            var source = EntityManager.GetComponentData<PresentationSource>(presentation).Source;

            if (source != Entity.Null
                && EntityManager.Exists(source)
                && EntityLifecycle.CanUse(EntityManager, source)
                && usableViewSources.Contains(source))
            {
                continue;
            }

            EntityManager.DestroyEntity(presentation);
        }
    }

    private NativeParallelHashSet<Entity> BuildUsableNodeViewSourceSet()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorPresentationNodeView));
        using var views = query.ToEntityArray(Allocator.Temp);
        var sources = new NativeParallelHashSet<Entity>(math.max(1, views.Length), Allocator.Temp);

        for (var i = 0; i < views.Length; i++)
        {
            var viewEntity = views[i];

            if (!EntityLifecycle.CanUse(EntityManager, viewEntity))
            {
                continue;
            }

            var view = EntityManager.GetComponentData<BehaviorPresentationNodeView>(viewEntity);

            if (EntityLifecycle.CanUse(EntityManager, view.Source))
            {
                sources.Add(view.Source);
            }
        }

        return sources;
    }

    private void MaterializeRelations(Entity prefab, NativeParallelHashMap<Entity, Entity> presentationsBySource)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorPresentationRelationView));
        using var views = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < views.Length; i++)
        {
            var view = EntityManager.GetComponentData<BehaviorPresentationRelationView>(views[i]);
            presentationsBySource.TryGetValue(view.SourceEdge, out var presentation);

            if (presentation == Entity.Null)
            {
                presentation = EntityManager.Instantiate(prefab);
                SetPresentationSource(presentation, view.SourceEdge);
                presentationsBySource.TryAdd(view.SourceEdge, presentation);
            }

            SetRelationState(presentation, view);
            SetRopeRelationStateIfPresent(presentation, view.SourceEdge);
        }
    }

    private void SetRopeRelationStateIfPresent(Entity presentation, Entity sourceEdge)
    {
        if (!EntityManager.HasComponent<BehaviorPresentationRopeRelationView>(sourceEdge))
        {
            if (EntityManager.HasComponent<PresentationRopeRelationState>(presentation))
            {
                EntityManager.RemoveComponent<PresentationRopeRelationState>(presentation);
            }

            return;
        }

        var view = EntityManager.GetComponentData<BehaviorPresentationRopeRelationView>(sourceEdge);
        var state = new PresentationRopeRelationState
        {
            SourceEdge = view.SourceEdge,
            A = view.A,
            B = view.B,
            DefinitionId = view.DefinitionId,
            RestLengthCells = view.RestLengthCells,
            MaxLengthCells = view.MaxLengthCells,
            CurrentLengthCells = view.CurrentLengthCells,
            VisualStyleId = view.VisualStyleId,
            Tick = view.Tick
        };

        if (EntityManager.HasComponent<PresentationRopeRelationState>(presentation))
        {
            EntityManager.SetComponentData(presentation, state);
            return;
        }

        EntityManager.AddComponentData(presentation, state);
    }

    private void MaterializeBodyDebug<TScope>(
        Entity prefab,
        NativeParallelHashMap<Entity, Entity> presentationsBySource)
        where TScope : unmanaged, IComponentData
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorPresentationBodyView<TScope>));
        using var views = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < views.Length; i++)
        {
            var view = EntityManager.GetComponentData<BehaviorPresentationBodyView<TScope>>(views[i]);
            presentationsBySource.TryGetValue(view.SourceBody, out var presentation);

            if (presentation == Entity.Null)
            {
                presentation = EntityManager.Instantiate(prefab);
                SetPresentationSource(presentation, view.SourceBody);
                presentationsBySource.TryAdd(view.SourceBody, presentation);
            }

            SetBodyDebugState<TScope>(presentation, view);
        }
    }

    private void ApplyDestroyedCues()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(PresentationDestroyedCue));
        using var cues = query.ToEntityArray(Allocator.Temp);

        if (cues.Length == 0)
        {
            return;
        }

        using var cueSources = new NativeParallelHashSet<Entity>(cues.Length, Allocator.Temp);

        for (var i = 0; i < cues.Length; i++)
        {
            var cue = EntityManager.GetComponentData<PresentationDestroyedCue>(cues[i]);
            cueSources.Add(cue.Source);
        }

        DestroyPresentationsForSources(cueSources);
    }

    private void ConsumeDisplacementCues()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(PresentationDisplacementCue));
        using var cues = query.ToEntityArray(Allocator.Temp);
    }

    private void ConsumeDestroyingCues()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(PresentationDestroyingCue));
        using var cues = query.ToEntityArray(Allocator.Temp);
    }

    private NativeParallelHashMap<Entity, Entity> BuildPresentationIndex(ComponentType stateType, int additionalCapacity)
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<PresentationSource>(), stateType);
        using var presentations = query.ToEntityArray(Allocator.Temp);
        var index = new NativeParallelHashMap<Entity, Entity>(
            math.max(1, presentations.Length + additionalCapacity),
            Allocator.Temp);

        for (var i = 0; i < presentations.Length; i++)
        {
            var presentation = presentations[i];
            var presentationSource = EntityManager.GetComponentData<PresentationSource>(presentation);
            index.TryAdd(presentationSource.Source, presentation);
        }

        return index;
    }

    private int CountEntities(ComponentType componentType)
    {
        using var query = EntityManager.CreateEntityQuery(componentType);
        return query.CalculateEntityCount();
    }

    private void DestroyPresentationsForSources(NativeParallelHashSet<Entity> sources)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(PresentationSource));
        using var presentations = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < presentations.Length; i++)
        {
            var presentation = presentations[i];
            var presentationSource = EntityManager.GetComponentData<PresentationSource>(presentation);

            if (sources.Contains(presentationSource.Source))
            {
                EntityManager.DestroyEntity(presentation);
            }
        }
    }

    private void SetPresentationSource(Entity presentation, Entity source)
    {
        var presentationSource = new PresentationSource { Source = source };

        if (EntityManager.HasComponent<PresentationSource>(presentation))
        {
            EntityManager.SetComponentData(presentation, presentationSource);
            return;
        }

        EntityManager.AddComponentData(presentation, presentationSource);
    }

    private void SetNodeState(Entity presentation, BehaviorPresentationNodeView view)
    {
        var state = new PresentationNodeState
        {
            Source = view.Source,
            GridPosition = view.GridPosition,
            StableId = view.StableId,
            Tick = view.Tick
        };

        if (EntityManager.HasComponent<PresentationNodeState>(presentation))
        {
            EntityManager.SetComponentData(presentation, state);
            return;
        }

        EntityManager.AddComponentData(presentation, state);
    }

    private void SetRelationState(Entity presentation, BehaviorPresentationRelationView view)
    {
        var state = new PresentationRelationState
        {
            SourceEdge = view.SourceEdge,
            A = view.A,
            B = view.B,
            Tick = view.Tick
        };

        if (EntityManager.HasComponent<PresentationRelationState>(presentation))
        {
            EntityManager.SetComponentData(presentation, state);
            return;
        }

        EntityManager.AddComponentData(presentation, state);
    }

    private void SetBodyDebugState<TScope>(Entity presentation, BehaviorPresentationBodyView<TScope> view)
        where TScope : unmanaged, IComponentData
    {
        var state = new PresentationBodyDebugState<TScope>
        {
            SourceBody = view.SourceBody,
            MemberCount = view.MemberCount,
            Tick = view.Tick
        };

        if (EntityManager.HasComponent<PresentationBodyDebugState<TScope>>(presentation))
        {
            EntityManager.SetComponentData(presentation, state);
            return;
        }

        EntityManager.AddComponentData(presentation, state);
    }

    private void SetTransform(Entity presentation, int2 gridPosition)
    {
        var transform = LocalTransform.FromPosition(new float3(gridPosition.x, 0f, gridPosition.y));

        if (EntityManager.HasComponent<LocalTransform>(presentation))
        {
            EntityManager.SetComponentData(presentation, transform);
            return;
        }

        EntityManager.AddComponentData(presentation, transform);
    }
}

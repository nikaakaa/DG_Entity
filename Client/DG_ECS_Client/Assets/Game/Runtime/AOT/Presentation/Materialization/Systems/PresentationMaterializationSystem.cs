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
            MaterializeNodes(catalog.NodePrefab);
            DestroyStaleNodePresentations();
        }

        if (catalog.RelationPrefab != Entity.Null)
        {
            MaterializeRelations(catalog.RelationPrefab);
            MaterializeBodyDebug<RigidBodyScopeTag>(catalog.RelationPrefab);
            MaterializeBodyDebug<HealthBodyScopeTag>(catalog.RelationPrefab);
        }

        ConsumeDisplacementCues();
        ConsumeDestroyingCues();
        ApplyDestroyedCues();
    }

    private void MaterializeNodes(Entity prefab)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorPresentationNodeView));
        using var views = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < views.Length; i++)
        {
            var view = EntityManager.GetComponentData<BehaviorPresentationNodeView>(views[i]);
            var presentation = FindPresentation(view.Source, ComponentType.ReadOnly<PresentationNodeState>());

            if (presentation == Entity.Null)
            {
                presentation = EntityManager.Instantiate(prefab);
                SetPresentationSource(presentation, view.Source);
            }

            SetNodeState(presentation, view);

            if (!EntityManager.HasComponent<PresentationBodyAnimationOwnership>(presentation))
            {
                SetTransform(presentation, view.GridPosition);
            }
        }
    }

    private void DestroyStaleNodePresentations()
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<PresentationSource>(), ComponentType.ReadOnly<PresentationNodeState>());
        using var presentations = query.ToEntityArray(Allocator.Temp);
        using var viewQuery = EntityManager.CreateEntityQuery(typeof(BehaviorPresentationNodeView));
        using var views = viewQuery.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < presentations.Length; i++)
        {
            var presentation = presentations[i];
            var source = EntityManager.GetComponentData<PresentationSource>(presentation).Source;

            if (source != Entity.Null
                && EntityManager.Exists(source)
                && EntityLifecycle.CanUse(EntityManager, source)
                && HasUsableNodeViewForSource(source, views))
            {
                continue;
            }

            EntityManager.DestroyEntity(presentation);
        }
    }

    private bool HasUsableNodeViewForSource(Entity source, NativeArray<Entity> views)
    {
        for (var i = 0; i < views.Length; i++)
        {
            var viewEntity = views[i];

            if (!EntityLifecycle.CanUse(EntityManager, viewEntity))
            {
                continue;
            }

            var view = EntityManager.GetComponentData<BehaviorPresentationNodeView>(viewEntity);

            if (view.Source == source)
            {
                return true;
            }
        }

        return false;
    }

    private void MaterializeRelations(Entity prefab)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorPresentationRelationView));
        using var views = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < views.Length; i++)
        {
            var view = EntityManager.GetComponentData<BehaviorPresentationRelationView>(views[i]);
            var presentation = FindPresentation(view.SourceEdge, ComponentType.ReadOnly<PresentationRelationState>());

            if (presentation == Entity.Null)
            {
                presentation = EntityManager.Instantiate(prefab);
                SetPresentationSource(presentation, view.SourceEdge);
            }

            SetRelationState(presentation, view);
        }
    }

    private void MaterializeBodyDebug<TScope>(Entity prefab)
        where TScope : unmanaged, IComponentData
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorPresentationBodyView<TScope>));
        using var views = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < views.Length; i++)
        {
            var view = EntityManager.GetComponentData<BehaviorPresentationBodyView<TScope>>(views[i]);
            var presentation = FindPresentation(view.SourceBody, ComponentType.ReadOnly<PresentationBodyDebugState<TScope>>());

            if (presentation == Entity.Null)
            {
                presentation = EntityManager.Instantiate(prefab);
                SetPresentationSource(presentation, view.SourceBody);
            }

            SetBodyDebugState<TScope>(presentation, view);
        }
    }

    private void ApplyDestroyedCues()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(PresentationDestroyedCue));
        using var cues = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < cues.Length; i++)
        {
            var cue = EntityManager.GetComponentData<PresentationDestroyedCue>(cues[i]);
            DestroyPresentationsForSource(cue.Source);
        }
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

    private Entity FindPresentation(Entity source, ComponentType stateType)
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<PresentationSource>(), stateType);
        using var presentations = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < presentations.Length; i++)
        {
            var presentation = presentations[i];
            var presentationSource = EntityManager.GetComponentData<PresentationSource>(presentation);

            if (presentationSource.Source == source)
            {
                return presentation;
            }
        }

        return Entity.Null;
    }

    private void DestroyPresentationsForSource(Entity source)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(PresentationSource));
        using var presentations = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < presentations.Length; i++)
        {
            var presentation = presentations[i];
            var presentationSource = EntityManager.GetComponentData<PresentationSource>(presentation);

            if (presentationSource.Source == source)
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

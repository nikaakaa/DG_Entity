#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public static class RuntimeDebugUtility
{
    public const uint DebugSourceId = 9001;

    public static Entity CreateTickDriverRequest(EntityManager entityManager, TickPipelineFlags flags)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TickDriverRequest
        {
            Flags = flags,
            SourceId = DebugSourceId
        });
        return request;
    }

    public static Entity CreateTickDriverRequest(EntityManager entityManager, TickPipelineFlags flags, uint sourceId)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TickDriverRequest
        {
            Flags = flags,
            SourceId = sourceId
        });
        return request;
    }

    public static Entity CreateSpawnGridEntityRequest(
        EntityManager entityManager,
        int2 gridPosition,
        ulong stableId,
        bool useProvidedStableId)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new RuntimeDebugSpawnGridEntityRequest
        {
            GridPosition = gridPosition,
            StableId = stableId,
            UseProvidedStableId = useProvidedStableId ? (byte)1 : (byte)0,
            AddGridBlocker = 0,
            AddRuntimeDebugFixtureTag = 0
        });
        return request;
    }

    public static Entity CreateDestroyEntityRequest(EntityManager entityManager, Entity target)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new RuntimeDebugDestroyEntityRequest
        {
            Target = target
        });
        return request;
    }

    public static RuntimeDebugEntityInspection Inspect(EntityManager entityManager, Entity entity)
    {
        var inspection = new RuntimeDebugEntityInspection
        {
            Entity = entity,
            Exists = entityManager.Exists(entity)
        };

        if (!inspection.Exists)
        {
            return inspection;
        }

        inspection.CanUse = EntityLifecycle.CanUse(entityManager, entity);
        inspection.HasGridPosition = entityManager.HasComponent<GridPosition>(entity);
        inspection.HasGridPresence = entityManager.HasComponent<GridPresenceTag>(entity);
        inspection.HasStableEntityId = entityManager.HasComponent<StableEntityId>(entity);
        inspection.HasBehaviorPresentationNodeView = entityManager.HasComponent<BehaviorPresentationNodeView>(entity);

        if (inspection.HasGridPosition)
        {
            inspection.GridPosition = entityManager.GetComponentData<GridPosition>(entity).Value;
        }

        if (inspection.HasStableEntityId)
        {
            inspection.StableId = entityManager.GetComponentData<StableEntityId>(entity).Value;
        }

        if (inspection.HasBehaviorPresentationNodeView)
        {
            inspection.NodeView = entityManager.GetComponentData<BehaviorPresentationNodeView>(entity);
        }

        TryFindNodePresentation(entityManager, entity, out inspection.PresentationEntity, out inspection.NodeState);
        inspection.HasPresentationNodeState = inspection.PresentationEntity != Entity.Null;
        return inspection;
    }

    private static bool TryFindNodePresentation(
        EntityManager entityManager,
        Entity source,
        out Entity presentation,
        out PresentationNodeState nodeState)
    {
        using var query = entityManager.CreateEntityQuery(
            ComponentType.ReadOnly<PresentationSource>(),
            ComponentType.ReadOnly<PresentationNodeState>());
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            var candidate = entities[i];
            var presentationSource = entityManager.GetComponentData<PresentationSource>(candidate);

            if (presentationSource.Source != source)
            {
                continue;
            }

            presentation = candidate;
            nodeState = entityManager.GetComponentData<PresentationNodeState>(candidate);
            return true;
        }

        presentation = Entity.Null;
        nodeState = default;
        return false;
    }
}

public struct RuntimeDebugEntityInspection
{
    public Entity Entity;
    public bool Exists;
    public bool CanUse;
    public bool HasGridPosition;
    public bool HasGridPresence;
    public bool HasStableEntityId;
    public bool HasBehaviorPresentationNodeView;
    public bool HasPresentationNodeState;
    public int2 GridPosition;
    public ulong StableId;
    public BehaviorPresentationNodeView NodeView;
    public Entity PresentationEntity;
    public PresentationNodeState NodeState;
}
#endif

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(GameplayEffectSystemGroup))]
[UpdateAfter(typeof(GameplayEffectViewRebuildSystem))]
public partial class GameplayRelationPortBridgeSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.ActiveGameplay) == 0)
        {
            return;
        }

        using var query = EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<OwnedGameplayTag>(),
            ComponentType.ReadOnly<GridPosition>(),
            ComponentType.ReadOnly<GridPresenceTag>());
        using var entities = query.ToEntityArray(Allocator.Temp);
        SortEntities(entities);
        GameplayPortDiagnostics.Log("Bridge run: candidates=" + entities.Length);

        for (int i = 0; i < entities.Length; i++)
        {
            var source = entities[i];

            if (!IsCandidate(source))
            {
                continue;
            }

            TryCreateForDirection(source, new int2(1, 0), GameplayPortTagIds.Right, GameplayPortTagIds.Left, entities);
            TryCreateForDirection(source, new int2(-1, 0), GameplayPortTagIds.Left, GameplayPortTagIds.Right, entities);
            TryCreateForDirection(source, new int2(0, 1), GameplayPortTagIds.Up, GameplayPortTagIds.Down, entities);
            TryCreateForDirection(source, new int2(0, -1), GameplayPortTagIds.Down, GameplayPortTagIds.Up, entities);
        }
    }

    private void TryCreateForDirection(
        Entity source,
        int2 offset,
        GameplayTagId sourceTag,
        GameplayTagId targetTag,
        NativeArray<Entity> candidates)
    {
        var tagQuery = new GameplayTagViewQuery(EntityManager);

        if (!tagQuery.HasTag(source, sourceTag))
        {
            return;
        }

        var sourceCell = EntityManager.GetComponentData<GridPosition>(source).Value;
        var targetCell = sourceCell + offset;
        GameplayPortDiagnostics.Log("Bridge probe: source=" + GameplayPortDiagnostics.Format(source)
            + " sourceTag=" + GameplayPortDiagnostics.Format(sourceTag)
            + " sourceCell=" + GameplayPortDiagnostics.Format(sourceCell)
            + " targetCell=" + GameplayPortDiagnostics.Format(targetCell)
            + " targetTag=" + GameplayPortDiagnostics.Format(targetTag));

        for (int i = 0; i < candidates.Length; i++)
        {
            var target = candidates[i];

            if (target == source
                || CompareEntity(source, target) > 0
                || !IsCandidate(target)
                || !math.all(EntityManager.GetComponentData<GridPosition>(target).Value == targetCell)
                || !tagQuery.HasTag(target, targetTag)
                || HasHardEdgeOrRequest(source, target))
            {
                continue;
            }

            new RelationCrud(EntityManager).CreateEdge(source, target).WithEdgeTag<HardEdgeTag>();
            GameplayPortDiagnostics.Log("Bridge create: source=" + GameplayPortDiagnostics.Format(source)
                + " target=" + GameplayPortDiagnostics.Format(target)
                + " sourceTag=" + GameplayPortDiagnostics.Format(sourceTag)
                + " targetTag=" + GameplayPortDiagnostics.Format(targetTag));
            return;
        }
    }

    private bool IsCandidate(Entity entity)
    {
        return EntityLifecycle.CanUse(EntityManager, entity)
            && EntityManager.HasBuffer<OwnedGameplayTag>(entity)
            && EntityManager.HasComponent<GridPosition>(entity)
            && EntityManager.HasComponent<GridPresenceTag>(entity);
    }

    private bool HasHardEdgeOrRequest(Entity a, Entity b)
    {
        return HasHardEdge(a, b) || HasHardEdgeRequest(a, b);
    }

    private bool HasHardEdge(Entity a, Entity b)
    {
        using var query = EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<GraphEdge>(),
            ComponentType.ReadOnly<HardEdgeTag>());
        using var edges = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!EntityLifecycle.CanUse(EntityManager, edge))
            {
                continue;
            }

            var graphEdge = EntityManager.GetComponentData<GraphEdge>(edge);

            if (IsSamePair(graphEdge.A, graphEdge.B, a, b)
                && EntityLifecycle.CanUse(EntityManager, graphEdge.A)
                && EntityLifecycle.CanUse(EntityManager, graphEdge.B))
            {
                return true;
            }
        }

        return false;
    }

    private bool HasHardEdgeRequest(Entity a, Entity b)
    {
        using var query = EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<GraphCreateRequest>(),
            ComponentType.ReadOnly<HardEdgeTag>());
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var request = EntityManager.GetComponentData<GraphCreateRequest>(requests[i]);

            if (IsSamePair(request.A, request.B, a, b))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSamePair(Entity leftA, Entity leftB, Entity rightA, Entity rightB)
    {
        return (leftA == rightA && leftB == rightB)
            || (leftA == rightB && leftB == rightA);
    }

    private static void SortEntities(NativeArray<Entity> entities)
    {
        for (int i = 0; i < entities.Length - 1; i++)
        {
            var selected = i;

            for (int j = i + 1; j < entities.Length; j++)
            {
                if (CompareEntity(entities[j], entities[selected]) < 0)
                {
                    selected = j;
                }
            }

            if (selected != i)
            {
                var temp = entities[i];
                entities[i] = entities[selected];
                entities[selected] = temp;
            }
        }
    }

    private static int CompareEntity(Entity left, Entity right)
    {
        if (left.Index != right.Index)
        {
            return left.Index < right.Index ? -1 : 1;
        }

        if (left.Version != right.Version)
        {
            return left.Version < right.Version ? -1 : 1;
        }

        return 0;
    }
}

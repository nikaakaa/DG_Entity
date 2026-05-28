using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateBefore(typeof(RigidBodySourceGrantRequestSystem))]
public partial class GameplayRigidBodyRelationAdapterSystem : SystemBase
{
    private static readonly BodySourceGrantKey GrantKey = new BodySourceGrantKey { Value = 411001 };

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

        SubmitBodySourceGrants();
        SubmitPortEdges();
        ReleaseMissingGrants();
    }

    private void SubmitBodySourceGrants()
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<OwnedGameplayTag>());
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var source = entities[i];

            if (EntityLifecycle.CanUse(EntityManager, source))
            {
                SubmitGrantState(source);
            }
        }
    }

    private void SubmitPortEdges()
    {
        using var query = EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<OwnedGameplayTag>(),
            ComponentType.ReadOnly<GridPosition>(),
            ComponentType.ReadOnly<GridPresenceTag>());
        using var entities = query.ToEntityArray(Allocator.Temp);
        SortEntities(entities);

        for (int i = 0; i < entities.Length; i++)
        {
            var source = entities[i];

            if (!IsCandidate(source))
            {
                continue;
            }

            SubmitGrantState(source);
            TryCreateForDirection(source, new int2(1, 0), RigidBodyRelationTagIds.PortRight, RigidBodyRelationTagIds.PortLeft, entities);
            TryCreateForDirection(source, new int2(-1, 0), RigidBodyRelationTagIds.PortLeft, RigidBodyRelationTagIds.PortRight, entities);
            TryCreateForDirection(source, new int2(0, 1), RigidBodyRelationTagIds.PortUp, RigidBodyRelationTagIds.PortDown, entities);
            TryCreateForDirection(source, new int2(0, -1), RigidBodyRelationTagIds.PortDown, RigidBodyRelationTagIds.PortUp, entities);
        }
    }

    private void SubmitGrantState(Entity source)
    {
        var tagQuery = new GameplayTagViewQuery(EntityManager);

        if (!tagQuery.HasTag(source, RigidBodyRelationTagIds.BodySourceRigid))
        {
            return;
        }

        if (!HasGrantOrRequest(source))
        {
            new RelationCrud(EntityManager).GrantBodySource<RigidBodyScopeTag>(source, GrantKey);
        }
    }

    private void ReleaseMissingGrants()
    {
        using var grantQuery = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceGrant<RigidBodyScopeTag>>());
        using var grants = grantQuery.ToEntityArray(Allocator.Temp);
        var tagQuery = new GameplayTagViewQuery(EntityManager);

        for (int i = 0; i < grants.Length; i++)
        {
            var grant = EntityManager.GetComponentData<BodySourceGrant<RigidBodyScopeTag>>(grants[i]);

            if (grant.Key.Value != GrantKey.Value
                || HasPendingReleaseRequest(grant.Source)
                || tagQuery.HasTag(grant.Source, RigidBodyRelationTagIds.BodySourceRigid))
            {
                continue;
            }

            new RelationCrud(EntityManager).ReleaseBodySource<RigidBodyScopeTag>(grant.Source, GrantKey);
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

    private bool HasGrantOrRequest(Entity source)
    {
        return HasGrant(source) || HasPendingGrantRequest(source);
    }

    private bool HasGrant(Entity source)
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceGrant<RigidBodyScopeTag>>());
        using var grants = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < grants.Length; i++)
        {
            var grant = EntityManager.GetComponentData<BodySourceGrant<RigidBodyScopeTag>>(grants[i]);

            if (grant.Source == source && grant.Key.Value == GrantKey.Value)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasPendingGrantRequest(Entity source)
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceGrantRequest<RigidBodyScopeTag>>());
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var request = EntityManager.GetComponentData<BodySourceGrantRequest<RigidBodyScopeTag>>(requests[i]);

            if (request.Source == source && request.Key.Value == GrantKey.Value)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasPendingReleaseRequest(Entity source)
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceReleaseRequest<RigidBodyScopeTag>>());
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var request = EntityManager.GetComponentData<BodySourceReleaseRequest<RigidBodyScopeTag>>(requests[i]);

            if (request.Source == source && request.Key.Value == GrantKey.Value)
            {
                return true;
            }
        }

        return false;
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

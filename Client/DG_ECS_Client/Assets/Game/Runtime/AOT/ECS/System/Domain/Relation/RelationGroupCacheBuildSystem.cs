using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickEndSystemGroup))]
public partial class RelationGroupCacheBuildSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
        RequireForUpdate<RigidRelationGroupDirtyTag>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & (TickPipelineFlags.ActiveGameplay | TickPipelineFlags.Cleanup)) == 0)
        {
            return;
        }

        ClearRigidGroupCaches();
        BuildRigidGroupCaches();
        ClearDirtyTags();
    }

    private void ClearRigidGroupCaches()
    {
        var query = EntityManager.CreateEntityQuery(
            typeof(RelationGroup),
            typeof(RigidRelationGroupTag),
            typeof(RelationGroupMember));
        var groups = query.ToEntityArray(Allocator.Temp);

        if (groups.Length > 0)
        {
            EntityManager.DestroyEntity(groups);
        }

        groups.Dispose();
        query.Dispose();
    }

    private void BuildRigidGroupCaches()
    {
        var edgeQuery = EntityManager.CreateEntityQuery(typeof(RelationEdge), typeof(HardRelationTag));
        var edges = edgeQuery.ToEntityArray(Allocator.Temp);
        var visited = new NativeHashSet<Entity>(edges.Length, Allocator.Temp);
        var members = new NativeList<Entity>(Allocator.Temp);

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (visited.Contains(edge) || !IsAvailableRigidGroupEdge(edge))
            {
                continue;
            }

            members.Clear();
            CollectComponent(edge, visited, members, edges);

            if (members.Length > 1)
            {
                CreateRigidGroupCache(members);
            }
        }

        members.Dispose();
        visited.Dispose();
        edges.Dispose();
        edgeQuery.Dispose();
    }

    private void CollectComponent(
        Entity startEdge,
        NativeHashSet<Entity> visitedEdges,
        NativeList<Entity> members,
        NativeArray<Entity> allEdges)
    {
        var pending = new NativeList<Entity>(Allocator.Temp);
        pending.Add(startEdge);

        while (pending.Length > 0)
        {
            var edge = pending[pending.Length - 1];
            pending.RemoveAt(pending.Length - 1);

            if (visitedEdges.Contains(edge) || !IsAvailableRigidGroupEdge(edge))
            {
                continue;
            }

            visitedEdges.Add(edge);

            var relation = EntityManager.GetComponentData<RelationEdge>(edge);
            AddUniqueMember(members, relation.A);
            AddUniqueMember(members, relation.B);

            for (int i = 0; i < allEdges.Length; i++)
            {
                var candidate = allEdges[i];

                if (visitedEdges.Contains(candidate) || !IsAvailableRigidGroupEdge(candidate))
                {
                    continue;
                }

                var candidateRelation = EntityManager.GetComponentData<RelationEdge>(candidate);

                if (SharesEndpoint(relation, candidateRelation))
                {
                    pending.Add(candidate);
                }
            }
        }

        pending.Dispose();
    }

    private bool IsAvailableRigidGroupEdge(Entity edge)
    {
        if (!EntityLifecycle.CanUse(EntityManager, edge)
            || !EntityManager.HasComponent<RelationEdge>(edge)
            || !EntityManager.HasComponent<HardRelationTag>(edge))
        {
            return false;
        }

        var relation = EntityManager.GetComponentData<RelationEdge>(edge);
        return IsAvailableEndpoint(relation.A) && IsAvailableEndpoint(relation.B);
    }

    private bool IsAvailableEndpoint(Entity endpoint)
    {
        return EntityLifecycle.CanUse(EntityManager, endpoint);
    }

    private bool SharesEndpoint(RelationEdge a, RelationEdge b)
    {
        return a.A == b.A
            || a.A == b.B
            || a.B == b.A
            || a.B == b.B;
    }

    private void AddUniqueMember(NativeList<Entity> members, Entity member)
    {
        for (int i = 0; i < members.Length; i++)
        {
            if (members[i] == member)
            {
                return;
            }
        }

        members.Add(member);
    }

    private void CreateRigidGroupCache(NativeList<Entity> members)
    {
        var group = EntityManager.CreateEntity();
        EntityManager.AddComponentData(group, new RelationGroup());
        EntityManager.AddComponentData(group, new RigidRelationGroupTag());

        var buffer = EntityManager.AddBuffer<RelationGroupMember>(group);

        for (int i = 0; i < members.Length; i++)
        {
            buffer.Add(new RelationGroupMember
            {
                Member = members[i]
            });
        }
    }

    private void ClearDirtyTags()
    {
        var query = EntityManager.CreateEntityQuery(typeof(RigidRelationGroupDirtyTag));
        var dirtyTags = query.ToEntityArray(Allocator.Temp);

        if (dirtyTags.Length > 0)
        {
            EntityManager.DestroyEntity(dirtyTags);
        }

        dirtyTags.Dispose();
        query.Dispose();
    }
}

using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodyGraphDirtySystem<TScope, TEdgeTag> : SystemBase
    where TScope : unmanaged, IComponentData
    where TEdgeTag : unmanaged, IComponentData
{
    private EntityQuery tickQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        RequireForUpdate(tickQuery);
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & (TickPipelineFlags.ActiveGameplay | TickPipelineFlags.Cleanup)) == 0)
        {
            return;
        }

        if (HasGraphMismatch())
        {
            MarkBodyDirty();
        }
    }

    private bool HasGraphMismatch()
    {
        var sourceQuery = EntityManager.CreateEntityQuery(typeof(BodySourceTag<TScope>));
        var bodyQuery = EntityManager.CreateEntityQuery(typeof(BodyTag<TScope>), typeof(BodyMember));
        var edgeQuery = EntityManager.CreateEntityQuery(typeof(GraphEdge), typeof(TEdgeTag));
        var sources = sourceQuery.ToEntityArray(Allocator.Temp);
        var bodies = bodyQuery.ToEntityArray(Allocator.Temp);
        var edges = edgeQuery.ToEntityArray(Allocator.Temp);
        var sourceToIndex = BuildAvailableSourceIndex(sources);
        var hasMismatch = HasMissingMerge(edges, bodies, sourceToIndex)
            || HasStaleMultiMemberBody(bodies, edges, sourceToIndex);

        sourceToIndex.Dispose();
        edges.Dispose();
        bodies.Dispose();
        sources.Dispose();
        edgeQuery.Dispose();
        bodyQuery.Dispose();
        sourceQuery.Dispose();
        return hasMismatch;
    }

    private NativeHashMap<Entity, int> BuildAvailableSourceIndex(NativeArray<Entity> sources)
    {
        var sourceToIndex = new NativeHashMap<Entity, int>(MinimumCapacity(sources.Length), Allocator.Temp);

        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];

            if (EntityLifecycle.CanUse(EntityManager, source))
            {
                sourceToIndex.TryAdd(source, i);
            }
        }

        return sourceToIndex;
    }

    private bool HasMissingMerge(
        NativeArray<Entity> edges,
        NativeArray<Entity> bodies,
        NativeHashMap<Entity, int> sourceToIndex)
    {
        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!IsAvailableScopeEdge(edge))
            {
                continue;
            }

            var graphEdge = EntityManager.GetComponentData<GraphEdge>(edge);

            if (!sourceToIndex.ContainsKey(graphEdge.A)
                || !sourceToIndex.ContainsKey(graphEdge.B))
            {
                continue;
            }

            if (FindAvailableBodyContaining(bodies, graphEdge.A) != FindAvailableBodyContaining(bodies, graphEdge.B))
            {
                return true;
            }
        }

        return false;
    }

    private bool HasStaleMultiMemberBody(
        NativeArray<Entity> bodies,
        NativeArray<Entity> edges,
        NativeHashMap<Entity, int> sourceToIndex)
    {
        for (int i = 0; i < bodies.Length; i++)
        {
            var body = bodies[i];

            if (!EntityLifecycle.CanUse(EntityManager, body)
                || !EntityManager.HasBuffer<BodyMember>(body))
            {
                continue;
            }

            var buffer = EntityManager.GetBuffer<BodyMember>(body);

            if (buffer.Length <= 1)
            {
                continue;
            }

            if (!MembersAreConnectedByScopeEdges(buffer, edges, sourceToIndex))
            {
                return true;
            }
        }

        return false;
    }

    private bool MembersAreConnectedByScopeEdges(
        DynamicBuffer<BodyMember> members,
        NativeArray<Entity> edges,
        NativeHashMap<Entity, int> sourceToIndex)
    {
        var parents = new NativeArray<int>(members.Length, Allocator.Temp);
        var memberToLocalIndex = new NativeHashMap<Entity, int>(MinimumCapacity(members.Length), Allocator.Temp);

        for (int i = 0; i < members.Length; i++)
        {
            parents[i] = i;
            var member = members[i].Member;

            if (!EntityLifecycle.CanUse(EntityManager, member)
                || !sourceToIndex.ContainsKey(member))
            {
                memberToLocalIndex.Dispose();
                parents.Dispose();
                return false;
            }

            memberToLocalIndex.TryAdd(member, i);
        }

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!IsAvailableScopeEdge(edge))
            {
                continue;
            }

            var graphEdge = EntityManager.GetComponentData<GraphEdge>(edge);

            if (memberToLocalIndex.TryGetValue(graphEdge.A, out var aIndex)
                && memberToLocalIndex.TryGetValue(graphEdge.B, out var bIndex))
            {
                Union(parents, aIndex, bIndex);
            }
        }

        var root = FindRoot(parents, 0);

        for (int i = 1; i < parents.Length; i++)
        {
            if (FindRoot(parents, i) != root)
            {
                memberToLocalIndex.Dispose();
                parents.Dispose();
                return false;
            }
        }

        memberToLocalIndex.Dispose();
        parents.Dispose();
        return true;
    }

    private Entity FindAvailableBodyContaining(NativeArray<Entity> bodies, Entity member)
    {
        for (int i = 0; i < bodies.Length; i++)
        {
            var body = bodies[i];

            if (!EntityLifecycle.CanUse(EntityManager, body)
                || !EntityManager.HasBuffer<BodyMember>(body))
            {
                continue;
            }

            var buffer = EntityManager.GetBuffer<BodyMember>(body);

            for (int j = 0; j < buffer.Length; j++)
            {
                if (buffer[j].Member == member)
                {
                    return body;
                }
            }
        }

        return Entity.Null;
    }

    private bool IsAvailableScopeEdge(Entity edge)
    {
        if (!EntityLifecycle.CanUse(EntityManager, edge)
            || !EntityManager.HasComponent<GraphEdge>(edge)
            || !EntityManager.HasComponent<TEdgeTag>(edge))
        {
            return false;
        }

        var graphEdge = EntityManager.GetComponentData<GraphEdge>(edge);
        return EntityLifecycle.CanUse(EntityManager, graphEdge.A)
            && EntityLifecycle.CanUse(EntityManager, graphEdge.B);
    }

    private int FindRoot(NativeArray<int> parents, int index)
    {
        while (parents[index] != index)
        {
            index = parents[index];
        }

        return index;
    }

    private void Union(NativeArray<int> parents, int a, int b)
    {
        var rootA = FindRoot(parents, a);
        var rootB = FindRoot(parents, b);

        if (rootA != rootB)
        {
            parents[rootB] = rootA;
        }
    }

    private void MarkBodyDirty()
    {
        var query = EntityManager.CreateEntityQuery(typeof(BodyDirtyTag<TScope>));

        if (query.IsEmptyIgnoreFilter)
        {
            var dirty = EntityManager.CreateEntity();
            EntityManager.AddComponentData(dirty, new BodyDirtyTag<TScope>());
        }

        query.Dispose();
    }

    private int MinimumCapacity(int length)
    {
        return length > 0 ? length : 1;
    }
}

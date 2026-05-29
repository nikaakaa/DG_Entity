using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodyLifecycleSystem<TScope, TEdgeTag> : SystemBase
    where TScope : unmanaged, IComponentData
    where TEdgeTag : unmanaged, IComponentData
{
    private static readonly FixedString64Bytes BodyDestroyReason = new FixedString64Bytes("RelationBody");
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

        if (!HasDirtyTag())
        {
            return;
        }

        ReconcileBodies();
        MarkOwnerIndexDirty();
        ClearDirtyTags();
    }

    private bool HasDirtyTag()
    {
        var query = EntityManager.CreateEntityQuery(typeof(BodyDirtyTag<TScope>));
        var hasDirty = !query.IsEmptyIgnoreFilter;
        query.Dispose();
        return hasDirty;
    }

    private void ReconcileBodies()
    {
        var sourceQuery = EntityManager.CreateEntityQuery(typeof(BodySourceTag<TScope>));
        var bodyQuery = EntityManager.CreateEntityQuery(typeof(BodyTag<TScope>), typeof(BodyMember));
        var sources = sourceQuery.ToEntityArray(Allocator.Temp);
        var existingBodies = bodyQuery.ToEntityArray(Allocator.Temp);
        var usedBodies = new NativeHashSet<Entity>(MinimumCapacity(existingBodies.Length), Allocator.Temp);

        var availableSources = CollectAvailableSources(sources);
        var sourceToIndex = BuildSourceIndex(availableSources);
        var parents = BuildConnectedComponents(availableSources, sourceToIndex);
        var visitedRoots = new NativeHashSet<int>(MinimumCapacity(availableSources.Length), Allocator.Temp);

        for (int i = 0; i < availableSources.Length; i++)
        {
            var root = FindRoot(parents, i);

            if (visitedRoots.Contains(root))
            {
                continue;
            }

            visitedRoots.Add(root);

            var members = CollectMembersForRoot(availableSources, parents, root);
            var matchingBody = FindMatchingBody(existingBodies, usedBodies, members);

            if (matchingBody != Entity.Null)
            {
                usedBodies.Add(matchingBody);
                members.Dispose();
                continue;
            }

            var overlapCount = CountOverlappingBodies(existingBodies, usedBodies, members);
            var body = CreateBody(members);
            usedBodies.Add(body);

            TransientEventWriter.Create(EntityManager, new BodyCreatedEvent<TScope>
            {
                Body = body,
                MemberCount = members.Length
            });

            if (overlapCount > 0)
            {
                TransientEventWriter.Create(EntityManager, new BodyChangedEvent<TScope>
                {
                    Body = body,
                    MemberCount = members.Length
                });
            }

            if (overlapCount > 1)
            {
                TransientEventWriter.Create(EntityManager, new BodyMergedEvent<TScope>
                {
                    Body = body,
                    SourceBodyCount = overlapCount,
                    MemberCount = members.Length
                });
            }

            members.Dispose();
        }

        RetireUnusedBodies(existingBodies, usedBodies, sourceToIndex, parents);

        visitedRoots.Dispose();
        parents.Dispose();
        sourceToIndex.Dispose();
        availableSources.Dispose();
        usedBodies.Dispose();
        existingBodies.Dispose();
        sources.Dispose();
        bodyQuery.Dispose();
        sourceQuery.Dispose();
    }

    private NativeList<Entity> CollectAvailableSources(NativeArray<Entity> sources)
    {
        var availableSources = new NativeList<Entity>(Allocator.Temp);

        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];

            if (EntityLifecycle.CanUse(EntityManager, source))
            {
                availableSources.Add(source);
            }
        }

        return availableSources;
    }

    private NativeHashMap<Entity, int> BuildSourceIndex(NativeList<Entity> sources)
    {
        var sourceToIndex = new NativeHashMap<Entity, int>(MinimumCapacity(sources.Length), Allocator.Temp);

        for (int i = 0; i < sources.Length; i++)
        {
            sourceToIndex.TryAdd(sources[i], i);
        }

        return sourceToIndex;
    }

    private NativeArray<int> BuildConnectedComponents(
        NativeList<Entity> sources,
        NativeHashMap<Entity, int> sourceToIndex)
    {
        var parents = new NativeArray<int>(sources.Length, Allocator.Temp);

        for (int i = 0; i < parents.Length; i++)
        {
            parents[i] = i;
        }

        var edgeQuery = EntityManager.CreateEntityQuery(typeof(GraphEdge), typeof(TEdgeTag));
        var edges = edgeQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!IsAvailableScopeGraphEdge(edge))
            {
                continue;
            }

            var graphEdge = EntityManager.GetComponentData<GraphEdge>(edge);

            if (!sourceToIndex.TryGetValue(graphEdge.A, out var aIndex)
                || !sourceToIndex.TryGetValue(graphEdge.B, out var bIndex))
            {
                continue;
            }

            Union(parents, aIndex, bIndex);
        }

        edges.Dispose();
        edgeQuery.Dispose();
        return parents;
    }

    private bool IsAvailableScopeGraphEdge(Entity edge)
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

    private NativeList<Entity> CollectMembersForRoot(
        NativeList<Entity> sources,
        NativeArray<int> parents,
        int root)
    {
        var members = new NativeList<Entity>(Allocator.Temp);

        for (int i = 0; i < sources.Length; i++)
        {
            if (FindRoot(parents, i) == root)
            {
                members.Add(sources[i]);
            }
        }

        return members;
    }

    private Entity FindMatchingBody(
        NativeArray<Entity> existingBodies,
        NativeHashSet<Entity> usedBodies,
        NativeList<Entity> members)
    {
        for (int i = 0; i < existingBodies.Length; i++)
        {
            var body = existingBodies[i];

            if (usedBodies.Contains(body)
                || !EntityLifecycle.CanUse(EntityManager, body)
                || !HasSameMembers(body, members))
            {
                continue;
            }

            return body;
        }

        return Entity.Null;
    }

    private bool HasSameMembers(Entity body, NativeList<Entity> members)
    {
        if (!EntityManager.HasBuffer<BodyMember>(body))
        {
            return false;
        }

        var buffer = EntityManager.GetBuffer<BodyMember>(body);

        if (buffer.Length != members.Length)
        {
            return false;
        }

        for (int i = 0; i < members.Length; i++)
        {
            if (!BufferContains(buffer, members[i]))
            {
                return false;
            }
        }

        return true;
    }

    private bool BufferContains(DynamicBuffer<BodyMember> buffer, Entity member)
    {
        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Member == member)
            {
                return true;
            }
        }

        return false;
    }

    private int CountOverlappingBodies(
        NativeArray<Entity> existingBodies,
        NativeHashSet<Entity> usedBodies,
        NativeList<Entity> members)
    {
        var count = 0;

        for (int i = 0; i < existingBodies.Length; i++)
        {
            var body = existingBodies[i];

            if (usedBodies.Contains(body)
                || !EntityLifecycle.CanUse(EntityManager, body)
                || !EntityManager.HasBuffer<BodyMember>(body))
            {
                continue;
            }

            if (HasAnyMember(body, members))
            {
                count++;
            }
        }

        return count;
    }

    private bool HasAnyMember(Entity body, NativeList<Entity> members)
    {
        var buffer = EntityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < buffer.Length; i++)
        {
            for (int j = 0; j < members.Length; j++)
            {
                if (buffer[i].Member == members[j])
                {
                    return true;
                }
            }
        }

        return false;
    }

    private Entity CreateBody(NativeList<Entity> members)
    {
        var body = EntityManager.CreateEntity();
        EntityManager.AddComponentData(body, new BodyTag());
        EntityManager.AddComponentData(body, new BodyTag<TScope>());
        var buffer = EntityManager.AddBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            buffer.Add(new BodyMember
            {
                Member = members[i]
            });
        }

        return body;
    }

    private void RetireUnusedBodies(
        NativeArray<Entity> existingBodies,
        NativeHashSet<Entity> usedBodies,
        NativeHashMap<Entity, int> sourceToIndex,
        NativeArray<int> parents)
    {
        for (int i = 0; i < existingBodies.Length; i++)
        {
            var body = existingBodies[i];

            if (usedBodies.Contains(body) || !EntityManager.Exists(body))
            {
                continue;
            }

            var previousMemberCount = CountMembers(body);
            var newComponentCount = CountNewComponentsForBody(body, sourceToIndex, parents);

            if (previousMemberCount > 1 && newComponentCount > 1)
            {
                TransientEventWriter.Create(EntityManager, new BodySplitEvent<TScope>
                {
                    SourceBody = body,
                    NewBodyCount = newComponentCount
                });
            }

            if (CountAvailableMembers(body) == 0)
            {
                TransientEventWriter.Create(EntityManager, new BodyDestroyedEvent<TScope>
                {
                    Body = body
                });
            }

            RemoveBodyComponents(body);
            EntityLifecycle.TryRequestDestroy(EntityManager, body, BodyDestroyReason, out _);
        }
    }

    private int CountNewComponentsForBody(
        Entity body,
        NativeHashMap<Entity, int> sourceToIndex,
        NativeArray<int> parents)
    {
        if (!EntityManager.HasBuffer<BodyMember>(body))
        {
            return 0;
        }

        var roots = new NativeHashSet<int>(MinimumCapacity(parents.Length), Allocator.Temp);
        var buffer = EntityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (!sourceToIndex.TryGetValue(buffer[i].Member, out var sourceIndex))
            {
                continue;
            }

            roots.Add(FindRoot(parents, sourceIndex));
        }

        var count = roots.Count;
        roots.Dispose();
        return count;
    }

    private int CountAvailableMembers(Entity body)
    {
        if (!EntityManager.HasBuffer<BodyMember>(body))
        {
            return 0;
        }

        var count = 0;
        var buffer = EntityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < buffer.Length; i++)
        {
            var member = buffer[i].Member;

            if (EntityLifecycle.CanUse(EntityManager, member)
                && EntityManager.HasComponent<BodySourceTag<TScope>>(member))
            {
                count++;
            }
        }

        return count;
    }

    private int CountMembers(Entity body)
    {
        return EntityManager.HasBuffer<BodyMember>(body)
            ? EntityManager.GetBuffer<BodyMember>(body).Length
            : 0;
    }

    private void RemoveBodyComponents(Entity body)
    {
        if (EntityManager.HasComponent<BodyTag<TScope>>(body))
        {
            EntityManager.RemoveComponent<BodyTag<TScope>>(body);
        }

        if (EntityManager.HasComponent<BodyTag>(body))
        {
            EntityManager.RemoveComponent<BodyTag>(body);
        }

        if (EntityManager.HasBuffer<BodyMember>(body))
        {
            EntityManager.RemoveComponent<BodyMember>(body);
        }
    }

    private void Union(NativeArray<int> parents, int a, int b)
    {
        var aRoot = FindRoot(parents, a);
        var bRoot = FindRoot(parents, b);

        if (aRoot != bRoot)
        {
            parents[bRoot] = aRoot;
        }
    }

    private int FindRoot(NativeArray<int> parents, int index)
    {
        var root = index;

        while (parents[root] != root)
        {
            root = parents[root];
        }

        while (parents[index] != index)
        {
            var next = parents[index];
            parents[index] = root;
            index = next;
        }

        return root;
    }

    private void ClearDirtyTags()
    {
        var query = EntityManager.CreateEntityQuery(typeof(BodyDirtyTag<TScope>));
        var dirtyTags = query.ToEntityArray(Allocator.Temp);

        if (dirtyTags.Length > 0)
        {
            EntityManager.DestroyEntity(dirtyTags);
        }

        dirtyTags.Dispose();
        query.Dispose();
    }

    private void MarkOwnerIndexDirty()
    {
        var query = EntityManager.CreateEntityQuery(typeof(BodyMemberOwnerIndexDirtyTag<TScope>));

        if (query.IsEmptyIgnoreFilter)
        {
            var dirty = EntityManager.CreateEntity();
            EntityManager.AddComponentData(dirty, new BodyMemberOwnerIndexDirtyTag<TScope>());
        }

        query.Dispose();
    }

    private int MinimumCapacity(int length)
    {
        return length > 0 ? length : 1;
    }
}

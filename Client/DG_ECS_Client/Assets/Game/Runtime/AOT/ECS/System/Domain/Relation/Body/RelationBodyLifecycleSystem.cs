using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(RelationBodyDirtyFromDestroySystem))]
[UpdateAfter(typeof(RelationGroupCacheBuildSystem))]
public partial class RelationBodyLifecycleSystem : SystemBase
{
    private static readonly FixedString64Bytes BodyDestroyReason = new FixedString64Bytes("RelationBody");

    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & (TickPipelineFlags.ActiveGameplay | TickPipelineFlags.Cleanup)) == 0)
        {
            return;
        }

        if (!HasDirtyTag())
        {
            return;
        }

        ReconcileBodies();
        ClearDirtyTags();
    }

    private bool HasDirtyTag()
    {
        var query = EntityManager.CreateEntityQuery(typeof(BodyDirtyTag));
        var hasDirty = !query.IsEmptyIgnoreFilter;
        query.Dispose();
        return hasDirty;
    }

    private void ReconcileBodies()
    {
        var sourceQuery = EntityManager.CreateEntityQuery(typeof(BodySourceTag));
        var bodyQuery = EntityManager.CreateEntityQuery(typeof(BodyTag), typeof(BodyMember));
        var sources = sourceQuery.ToEntityArray(Allocator.Temp);
        var existingBodies = bodyQuery.ToEntityArray(Allocator.Temp);
        var usedBodies = new NativeHashSet<Entity>(existingBodies.Length, Allocator.Temp);

        var availableSources = CollectAvailableSources(sources);
        var sourceToIndex = BuildSourceIndex(availableSources);
        var parents = BuildConnectedComponents(availableSources, sourceToIndex);
        var visitedRoots = new NativeHashSet<int>(availableSources.Length, Allocator.Temp);

        for (int i = 0; i < availableSources.Length; i++)
        {
            var root = FindRoot(parents, i);

            if (visitedRoots.Contains(root))
            {
                continue;
            }

            visitedRoots.Add(root);

            var members = CollectMembersForRoot(availableSources, parents, root);
            var shouldBeHardBody = members.Length > 1;
            var matchingBody = FindMatchingBody(existingBodies, usedBodies, members, shouldBeHardBody);

            if (matchingBody != Entity.Null)
            {
                usedBodies.Add(matchingBody);
                members.Dispose();
                continue;
            }

            var overlapCount = CountOverlappingBodies(existingBodies, usedBodies, members);
            var body = CreateBody(members, shouldBeHardBody);
            usedBodies.Add(body);

            TransientEventWriter.Create(EntityManager, new BodyCreatedEvent
            {
                Body = body,
                MemberCount = members.Length
            });

            if (overlapCount > 0)
            {
                TransientEventWriter.Create(EntityManager, new BodyChangedEvent
                {
                    Body = body,
                    MemberCount = members.Length
                });
            }

            if (overlapCount > 1)
            {
                TransientEventWriter.Create(EntityManager, new BodyMergedEvent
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
        var sourceToIndex = new NativeHashMap<Entity, int>(sources.Length, Allocator.Temp);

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

        var edgeQuery = EntityManager.CreateEntityQuery(typeof(RelationEdge), typeof(HardRelationTag));
        var edges = edgeQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!IsAvailableHardRelationEdge(edge))
            {
                continue;
            }

            var relation = EntityManager.GetComponentData<RelationEdge>(edge);

            if (!sourceToIndex.TryGetValue(relation.A, out var aIndex)
                || !sourceToIndex.TryGetValue(relation.B, out var bIndex))
            {
                continue;
            }

            Union(parents, aIndex, bIndex);
        }

        edges.Dispose();
        edgeQuery.Dispose();
        return parents;
    }

    private bool IsAvailableHardRelationEdge(Entity edge)
    {
        if (!EntityLifecycle.CanUse(EntityManager, edge)
            || !EntityManager.HasComponent<RelationEdge>(edge)
            || !EntityManager.HasComponent<HardRelationTag>(edge))
        {
            return false;
        }

        var relation = EntityManager.GetComponentData<RelationEdge>(edge);
        return EntityLifecycle.CanUse(EntityManager, relation.A)
            && EntityLifecycle.CanUse(EntityManager, relation.B);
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
        NativeList<Entity> members,
        bool shouldBeHardBody)
    {
        for (int i = 0; i < existingBodies.Length; i++)
        {
            var body = existingBodies[i];

            if (usedBodies.Contains(body)
                || !EntityLifecycle.CanUse(EntityManager, body)
                || !HasBodyType(body, shouldBeHardBody)
                || !HasSameMembers(body, members))
            {
                continue;
            }

            return body;
        }

        return Entity.Null;
    }

    private bool HasBodyType(Entity body, bool shouldBeHardBody)
    {
        return shouldBeHardBody
            ? EntityManager.HasComponent<HardBodyTag>(body)
            : EntityManager.HasComponent<SingleEntityBodyTag>(body);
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

            if (usedBodies.Contains(body) || !EntityManager.HasBuffer<BodyMember>(body))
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

    private Entity CreateBody(NativeList<Entity> members, bool hardBody)
    {
        var body = EntityManager.CreateEntity();
        EntityManager.AddComponentData(body, new BodyTag());

        if (hardBody)
        {
            EntityManager.AddComponentData(body, new HardBodyTag());
        }
        else
        {
            EntityManager.AddComponentData(body, new SingleEntityBodyTag());
        }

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

            var newComponentCount = CountNewComponentsForBody(body, sourceToIndex, parents);

            if (EntityManager.HasComponent<HardBodyTag>(body) && newComponentCount > 1)
            {
                TransientEventWriter.Create(EntityManager, new BodySplitEvent
                {
                    SourceBody = body,
                    NewBodyCount = newComponentCount
                });
            }

            if (CountAvailableMembers(body) == 0)
            {
                TransientEventWriter.Create(EntityManager, new BodyDestroyedEvent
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

        var roots = new NativeHashSet<int>(parents.Length, Allocator.Temp);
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
                && EntityManager.HasComponent<BodySourceTag>(member))
            {
                count++;
            }
        }

        return count;
    }

    private void RemoveBodyComponents(Entity body)
    {
        if (EntityManager.HasComponent<BodyTag>(body))
        {
            EntityManager.RemoveComponent<BodyTag>(body);
        }

        if (EntityManager.HasComponent<SingleEntityBodyTag>(body))
        {
            EntityManager.RemoveComponent<SingleEntityBodyTag>(body);
        }

        if (EntityManager.HasComponent<HardBodyTag>(body))
        {
            EntityManager.RemoveComponent<HardBodyTag>(body);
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
        var query = EntityManager.CreateEntityQuery(typeof(BodyDirtyTag));
        var dirtyTags = query.ToEntityArray(Allocator.Temp);

        if (dirtyTags.Length > 0)
        {
            EntityManager.DestroyEntity(dirtyTags);
        }

        dirtyTags.Dispose();
        query.Dispose();
    }
}

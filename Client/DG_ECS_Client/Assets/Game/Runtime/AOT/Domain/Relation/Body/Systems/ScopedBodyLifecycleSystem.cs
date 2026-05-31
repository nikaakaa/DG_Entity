using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodyLifecycleSystem<TScope, TEdgeTag> : SystemBase
    where TScope : unmanaged, IComponentData
    where TEdgeTag : unmanaged, IComponentData
{
    private static readonly FixedString64Bytes BodyDestroyReason = new FixedString64Bytes("RelationBody");
    private EntityQuery tickQuery;
    private EntityQuery dirtyQuery;
    private EntityQuery sourceQuery;
    private EntityQuery bodyQuery;
    private EntityQuery ownerIndexDirtyQuery;
    private EntityQuery affectedSetQuery;
    private EntityQuery ownerAffectedSetQuery;
    private Entity ownerAffectedSetEntity;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        dirtyQuery = GetEntityQuery(typeof(BodyDirtyTag<TScope>));
        sourceQuery = GetEntityQuery(typeof(BodySourceTag<TScope>));
        bodyQuery = GetEntityQuery(typeof(BodyTag<TScope>), typeof(BodyMember));
        ownerIndexDirtyQuery = GetEntityQuery(typeof(BodyMemberOwnerIndexDirtyTag<TScope>));
        affectedSetQuery = GetEntityQuery(
            typeof(BodyAffectedSource<TScope>),
            typeof(BodyAffectedEndpoint<TScope>),
            typeof(BodyAffectedEdge<TScope>),
            typeof(BodyAffectedBody<TScope>));
        ownerAffectedSetQuery = GetEntityQuery(
            typeof(BodyMemberOwnerAffectedBody<TScope>),
            typeof(BodyMemberOwnerAffectedMember<TScope>));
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

        ownerAffectedSetEntity = Entity.Null;

        if (BodyAffectedSet.HasAny<TScope>(EntityManager, affectedSetQuery))
        {
            ReconcileAffectedBodies();
        }
        else
        {
            ReconcileBodies();
        }

        MarkOwnerIndexDirty();
        ClearDirtyTags();
        BodyAffectedSet.Clear<TScope>(EntityManager, affectedSetQuery);
    }

    private bool HasDirtyTag()
    {
        return !dirtyQuery.IsEmptyIgnoreFilter;
    }

    private void ReconcileBodies()
    {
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
    }

    private void ReconcileAffectedBodies()
    {
        var affectedBodies = new HashSet<Entity>();
        var candidateSources = new List<Entity>();
        var candidateSet = new HashSet<Entity>();

        CollectAffectedInputs(affectedBodies, candidateSources, candidateSet);
        ExpandCandidatesByScopeEdges(affectedBodies, candidateSources, candidateSet);
        var components = BuildLocalConnectedComponents(candidateSources);
        SortComponentsForBodyReuse(components);
        var oldBodies = CopyExistingBodies(affectedBodies);
        var usedBodies = new HashSet<Entity>();
        var splitCounts = CountSplitComponents(oldBodies, components);

        foreach (var pair in splitCounts)
        {
            if (pair.Value > 1)
            {
                TransientEventWriter.Create(EntityManager, new BodySplitEvent<TScope>
                {
                    SourceBody = pair.Key,
                    NewBodyCount = pair.Value
                });
            }
        }

        for (int i = 0; i < components.Count; i++)
        {
            var members = components[i];
            var overlapCount = CountOverlappingBodies(oldBodies, members);
            var body = ChooseReusableBody(oldBodies, usedBodies, members);

            if (body == Entity.Null)
            {
                body = CreateBody(members);
                TransientEventWriter.Create(EntityManager, new BodyCreatedEvent<TScope>
                {
                    Body = body,
                    MemberCount = members.Count
                });
            }
            else
            {
                var changed = !HasSameMembers(body, members);
                PatchBody(body, members);
                usedBodies.Add(body);

                if (changed)
                {
                    TransientEventWriter.Create(EntityManager, new BodyChangedEvent<TScope>
                    {
                        Body = body,
                        MemberCount = members.Count
                    });
                }
            }

            if (overlapCount > 1)
            {
                TransientEventWriter.Create(EntityManager, new BodyMergedEvent<TScope>
                {
                    Body = body,
                    SourceBodyCount = overlapCount,
                    MemberCount = members.Count
                });
            }
        }

        RetireUnusedAffectedBodies(oldBodies, usedBodies);
    }

    private void CollectAffectedInputs(
        HashSet<Entity> affectedBodies,
        List<Entity> candidateSources,
        HashSet<Entity> candidateSet)
    {
        using var affectedSets = affectedSetQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < affectedSets.Length; i++)
        {
            var affectedSet = affectedSets[i];

            if (EntityManager.HasBuffer<BodyAffectedBody<TScope>>(affectedSet))
            {
                var bodies = EntityManager.GetBuffer<BodyAffectedBody<TScope>>(affectedSet);

                for (int j = 0; j < bodies.Length; j++)
                {
                    TryAddAffectedBody(bodies[j].Body, affectedBodies, candidateSources, candidateSet);
                }
            }

            if (EntityManager.HasBuffer<BodyAffectedSource<TScope>>(affectedSet))
            {
                var sources = EntityManager.GetBuffer<BodyAffectedSource<TScope>>(affectedSet);

                for (int j = 0; j < sources.Length; j++)
                {
                    TryAddCandidateSource(sources[j].Source, candidateSources, candidateSet);
                    TryAddAffectedOwnerBody(sources[j].Source, affectedBodies, candidateSources, candidateSet);
                }
            }

            if (EntityManager.HasBuffer<BodyAffectedEndpoint<TScope>>(affectedSet))
            {
                var endpoints = EntityManager.GetBuffer<BodyAffectedEndpoint<TScope>>(affectedSet);

                for (int j = 0; j < endpoints.Length; j++)
                {
                    TryAddCandidateSource(endpoints[j].Endpoint, candidateSources, candidateSet);
                    TryAddAffectedOwnerBody(endpoints[j].Endpoint, affectedBodies, candidateSources, candidateSet);
                }
            }

            if (EntityManager.HasBuffer<BodyAffectedEdge<TScope>>(affectedSet))
            {
                var edges = EntityManager.GetBuffer<BodyAffectedEdge<TScope>>(affectedSet);

                for (int j = 0; j < edges.Length; j++)
                {
                    TryAddAffectedEdge(edges[j].Edge, affectedBodies, candidateSources, candidateSet);
                }
            }
        }
    }

    private void TryAddAffectedEdge(
        Entity edge,
        HashSet<Entity> affectedBodies,
        List<Entity> candidateSources,
        HashSet<Entity> candidateSet)
    {
        if (edge == Entity.Null
            || !EntityManager.Exists(edge)
            || !EntityManager.HasComponent<GraphEdge>(edge))
        {
            return;
        }

        var graphEdge = EntityManager.GetComponentData<GraphEdge>(edge);
        TryAddCandidateSource(graphEdge.A, candidateSources, candidateSet);
        TryAddCandidateSource(graphEdge.B, candidateSources, candidateSet);
        TryAddAffectedOwnerBody(graphEdge.A, affectedBodies, candidateSources, candidateSet);
        TryAddAffectedOwnerBody(graphEdge.B, affectedBodies, candidateSources, candidateSet);
    }

    private void ExpandCandidatesByScopeEdges(
        HashSet<Entity> affectedBodies,
        List<Entity> candidateSources,
        HashSet<Entity> candidateSet)
    {
        for (int index = 0; index < candidateSources.Count; index++)
        {
            var source = candidateSources[index];

            if (!EntityManager.HasBuffer<GraphIncidentEdge>(source))
            {
                continue;
            }

            var incidentEdges = EntityManager.GetBuffer<GraphIncidentEdge>(source);

            for (int i = 0; i < incidentEdges.Length; i++)
            {
                if (!TryGetScopeNeighbor(source, incidentEdges[i].Edge, out var neighbor))
                {
                    continue;
                }

                TryAddCandidateSource(neighbor, candidateSources, candidateSet);
                TryAddAffectedOwnerBody(neighbor, affectedBodies, candidateSources, candidateSet);
            }
        }
    }

    private bool TryAddAffectedOwnerBody(
        Entity source,
        HashSet<Entity> affectedBodies,
        List<Entity> candidateSources,
        HashSet<Entity> candidateSet)
    {
        if (!EntityManager.Exists(source))
        {
            return false;
        }

        if (EntityManager.HasComponent<BodyMemberOwner<TScope>>(source))
        {
            var owner = EntityManager.GetComponentData<BodyMemberOwner<TScope>>(source);
            return TryAddAffectedBody(owner.Body, affectedBodies, candidateSources, candidateSet);
        }

        return TryAddAffectedBody(FindBodyContainingMember(source), affectedBodies, candidateSources, candidateSet);
    }

    private Entity FindBodyContainingMember(Entity member)
    {
        using var bodies = bodyQuery.ToEntityArray(Allocator.Temp);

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

    private bool TryAddAffectedBody(
        Entity body,
        HashSet<Entity> affectedBodies,
        List<Entity> candidateSources,
        HashSet<Entity> candidateSet)
    {
        if (body == Entity.Null
            || !EntityManager.Exists(body)
            || !EntityManager.HasComponent<BodyTag<TScope>>(body)
            || !EntityManager.HasBuffer<BodyMember>(body))
        {
            return false;
        }

        var added = affectedBodies.Add(body);
        var members = EntityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            TryAddCandidateSource(members[i].Member, candidateSources, candidateSet);
        }

        return added;
    }

    private bool TryAddCandidateSource(Entity source, List<Entity> candidateSources, HashSet<Entity> candidateSet)
    {
        if (!EntityLifecycle.CanUse(EntityManager, source)
            || !EntityManager.HasComponent<BodySourceTag<TScope>>(source)
            || candidateSet.Contains(source))
        {
            return false;
        }

        candidateSet.Add(source);
        candidateSources.Add(source);
        return true;
    }

    private List<List<Entity>> BuildLocalConnectedComponents(List<Entity> sources)
    {
        var components = new List<List<Entity>>();

        if (sources.Count == 0)
        {
            return components;
        }

        var parents = new int[sources.Count];
        var sourceToIndex = new Dictionary<Entity, int>();

        for (int i = 0; i < sources.Count; i++)
        {
            parents[i] = i;
            sourceToIndex[sources[i]] = i;
        }

        for (int i = 0; i < sources.Count; i++)
        {
            var sourceIndex = i;

            if (!EntityManager.HasBuffer<GraphIncidentEdge>(sources[i]))
            {
                continue;
            }

            var incidentEdges = EntityManager.GetBuffer<GraphIncidentEdge>(sources[i]);

            for (int j = 0; j < incidentEdges.Length; j++)
            {
                if (TryGetScopeNeighbor(sources[i], incidentEdges[j].Edge, out var neighbor)
                    && sourceToIndex.TryGetValue(neighbor, out var neighborIndex))
                {
                    Union(parents, sourceIndex, neighborIndex);
                }
            }
        }

        var rootToComponent = new Dictionary<int, List<Entity>>();

        for (int i = 0; i < sources.Count; i++)
        {
            var root = FindRoot(parents, i);

            if (!rootToComponent.TryGetValue(root, out var component))
            {
                component = new List<Entity>();
                rootToComponent.Add(root, component);
                components.Add(component);
            }

            component.Add(sources[i]);
        }

        return components;
    }

    private void SortComponentsForBodyReuse(List<List<Entity>> components)
    {
        components.Sort((a, b) =>
        {
            var countCompare = b.Count.CompareTo(a.Count);

            if (countCompare != 0)
            {
                return countCompare;
            }

            return MinEntityIndex(a).CompareTo(MinEntityIndex(b));
        });
    }

    private int MinEntityIndex(List<Entity> members)
    {
        var min = int.MaxValue;

        for (int i = 0; i < members.Count; i++)
        {
            if (members[i].Index < min)
            {
                min = members[i].Index;
            }
        }

        return min;
    }

    private List<Entity> CopyExistingBodies(HashSet<Entity> affectedBodies)
    {
        var bodies = new List<Entity>();

        foreach (var body in affectedBodies)
        {
            if (EntityManager.Exists(body) && EntityManager.HasComponent<BodyTag<TScope>>(body))
            {
                bodies.Add(body);
            }
        }

        return bodies;
    }

    private Dictionary<Entity, int> CountSplitComponents(List<Entity> oldBodies, List<List<Entity>> components)
    {
        var counts = new Dictionary<Entity, int>();

        for (int i = 0; i < oldBodies.Count; i++)
        {
            var body = oldBodies[i];

            for (int j = 0; j < components.Count; j++)
            {
                if (HasAnyMember(body, components[j]))
                {
                    if (!counts.ContainsKey(body))
                    {
                        counts[body] = 0;
                    }

                    counts[body]++;
                }
            }
        }

        return counts;
    }

    private Entity ChooseReusableBody(List<Entity> oldBodies, HashSet<Entity> usedBodies, List<Entity> members)
    {
        var selected = Entity.Null;
        var selectedOverlap = 0;

        for (int i = 0; i < oldBodies.Count; i++)
        {
            var body = oldBodies[i];

            if (usedBodies.Contains(body) || !EntityLifecycle.CanUse(EntityManager, body))
            {
                continue;
            }

            var overlap = CountBodyOverlap(body, members);

            if (overlap <= 0)
            {
                continue;
            }

            if (selected == Entity.Null
                || overlap > selectedOverlap
                || (overlap == selectedOverlap && CompareEntity(body, selected) < 0))
            {
                selected = body;
                selectedOverlap = overlap;
            }
        }

        return selected;
    }

    private int CountOverlappingBodies(List<Entity> oldBodies, List<Entity> members)
    {
        var count = 0;

        for (int i = 0; i < oldBodies.Count; i++)
        {
            if (EntityManager.Exists(oldBodies[i])
                && HasAnyMember(oldBodies[i], members))
            {
                count++;
            }
        }

        return count;
    }

    private int CountBodyOverlap(Entity body, List<Entity> members)
    {
        if (!EntityManager.HasBuffer<BodyMember>(body))
        {
            return 0;
        }

        var count = 0;
        var buffer = EntityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < buffer.Length; i++)
        {
            for (int j = 0; j < members.Count; j++)
            {
                if (buffer[i].Member == members[j])
                {
                    count++;
                    break;
                }
            }
        }

        return count;
    }

    private bool HasAnyMember(Entity body, List<Entity> members)
    {
        return CountBodyOverlap(body, members) > 0;
    }

    private bool HasSameMembers(Entity body, List<Entity> members)
    {
        if (!EntityManager.HasBuffer<BodyMember>(body))
        {
            return false;
        }

        var buffer = EntityManager.GetBuffer<BodyMember>(body);

        if (buffer.Length != members.Count)
        {
            return false;
        }

        for (int i = 0; i < members.Count; i++)
        {
            if (!BufferContains(buffer, members[i]))
            {
                return false;
            }
        }

        return true;
    }

    private Entity CreateBody(List<Entity> members)
    {
        var body = EntityManager.CreateEntity();
        EntityManager.AddComponentData(body, new BodyTag());
        EntityManager.AddComponentData(body, new BodyTag<TScope>());
        var buffer = EntityManager.AddBuffer<BodyMember>(body);

        for (int i = 0; i < members.Count; i++)
        {
            buffer.Add(new BodyMember
            {
                Member = members[i]
            });
        }

        MarkOwnerAffectedBody(body);
        MarkOwnerAffectedMembers(members);
        return body;
    }

    private void PatchBody(Entity body, List<Entity> members)
    {
        MarkOwnerAffectedBody(body);
        MarkOwnerAffectedMembers(body);

        if (!EntityManager.HasComponent<BodyTag>(body))
        {
            EntityManager.AddComponentData(body, new BodyTag());
        }

        if (!EntityManager.HasComponent<BodyTag<TScope>>(body))
        {
            EntityManager.AddComponentData(body, new BodyTag<TScope>());
        }

        var buffer = EntityManager.HasBuffer<BodyMember>(body)
            ? EntityManager.GetBuffer<BodyMember>(body)
            : EntityManager.AddBuffer<BodyMember>(body);

        buffer.Clear();

        for (int i = 0; i < members.Count; i++)
        {
            buffer.Add(new BodyMember
            {
                Member = members[i]
            });
        }

        MarkOwnerAffectedMembers(members);
    }

    private void RetireUnusedAffectedBodies(List<Entity> oldBodies, HashSet<Entity> usedBodies)
    {
        for (int i = 0; i < oldBodies.Count; i++)
        {
            var body = oldBodies[i];

            if (usedBodies.Contains(body) || !EntityManager.Exists(body))
            {
                continue;
            }

            MarkOwnerAffectedBody(body);
            MarkOwnerAffectedMembers(body);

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

        for (int i = 0; i < sources.Length; i++)
        {
            var sourceIndex = i;

            if (!EntityManager.HasBuffer<GraphIncidentEdge>(sources[i]))
            {
                continue;
            }

            var incidentEdges = EntityManager.GetBuffer<GraphIncidentEdge>(sources[i]);

            for (int j = 0; j < incidentEdges.Length; j++)
            {
                if (TryGetScopeNeighbor(sources[i], incidentEdges[j].Edge, out var neighbor)
                    && sourceToIndex.TryGetValue(neighbor, out var neighborIndex))
                {
                    Union(parents, sourceIndex, neighborIndex);
                }
            }
        }

        return parents;
    }

    private bool TryGetScopeNeighbor(Entity source, Entity edge, out Entity neighbor)
    {
        neighbor = Entity.Null;

        if (!EntityLifecycle.CanUse(EntityManager, edge)
            || !EntityManager.HasComponent<GraphEdge>(edge)
            || !EntityManager.HasComponent<TEdgeTag>(edge))
        {
            return false;
        }

        var graphEdge = EntityManager.GetComponentData<GraphEdge>(edge);

        if (!EntityLifecycle.CanUse(EntityManager, graphEdge.A)
            || !EntityLifecycle.CanUse(EntityManager, graphEdge.B))
        {
            return false;
        }

        if (graphEdge.A == source)
        {
            neighbor = graphEdge.B;
        }
        else if (graphEdge.B == source)
        {
            neighbor = graphEdge.A;
        }
        else
        {
            return false;
        }

        return EntityLifecycle.CanUse(EntityManager, neighbor)
            && EntityManager.HasComponent<BodySourceTag<TScope>>(neighbor);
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

    private void Union(int[] parents, int a, int b)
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

    private int FindRoot(int[] parents, int index)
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

    private int CompareEntity(Entity a, Entity b)
    {
        var indexCompare = a.Index.CompareTo(b.Index);

        if (indexCompare != 0)
        {
            return indexCompare;
        }

        return a.Version.CompareTo(b.Version);
    }

    private void ClearDirtyTags()
    {
        var dirtyTags = dirtyQuery.ToEntityArray(Allocator.Temp);

        if (dirtyTags.Length > 0)
        {
            EntityManager.DestroyEntity(dirtyTags);
        }

        dirtyTags.Dispose();
    }

    private void MarkOwnerIndexDirty()
    {
        if (ownerIndexDirtyQuery.IsEmptyIgnoreFilter)
        {
            var dirty = EntityManager.CreateEntity();
            EntityManager.AddComponentData(dirty, new BodyMemberOwnerIndexDirtyTag<TScope>());
        }
    }

    private void MarkOwnerAffectedBody(Entity body)
    {
        if (body == Entity.Null)
        {
            return;
        }

        BodyMemberOwnerAffectedSet.AddBody<TScope>(EntityManager, GetOwnerAffectedSet(), body);
    }

    private void MarkOwnerAffectedMember(Entity member)
    {
        if (member == Entity.Null)
        {
            return;
        }

        BodyMemberOwnerAffectedSet.AddMember<TScope>(EntityManager, GetOwnerAffectedSet(), member);
    }

    private Entity GetOwnerAffectedSet()
    {
        if (ownerAffectedSetEntity == Entity.Null)
        {
            ownerAffectedSetEntity = BodyMemberOwnerAffectedSet.GetOrCreate<TScope>(EntityManager, ownerAffectedSetQuery);
        }

        return ownerAffectedSetEntity;
    }

    private void MarkOwnerAffectedMembers(Entity body)
    {
        if (body == Entity.Null
            || !EntityManager.Exists(body)
            || !EntityManager.HasBuffer<BodyMember>(body))
        {
            return;
        }

        var buffer = EntityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < buffer.Length; i++)
        {
            MarkOwnerAffectedMember(buffer[i].Member);
        }
    }

    private void MarkOwnerAffectedMembers(List<Entity> members)
    {
        for (int i = 0; i < members.Count; i++)
        {
            MarkOwnerAffectedMember(members[i]);
        }
    }

    private void MarkOwnerAffectedMembers(NativeList<Entity> members)
    {
        for (int i = 0; i < members.Length; i++)
        {
            MarkOwnerAffectedMember(members[i]);
        }
    }

    private int MinimumCapacity(int length)
    {
        return length > 0 ? length : 1;
    }
}

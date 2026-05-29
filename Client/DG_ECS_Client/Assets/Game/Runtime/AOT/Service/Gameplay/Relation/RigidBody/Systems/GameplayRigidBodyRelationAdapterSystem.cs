using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateBefore(typeof(RigidBodySourceGrantRequestSystem))]
public partial class GameplayRigidBodyRelationAdapterSystem : SystemBase
{
    private static readonly BodySourceGrantKey GrantKey = new BodySourceGrantKey { Value = 411001 };
    private const byte PortRight = 1 << 0;
    private const byte PortLeft = 1 << 1;
    private const byte PortUp = 1 << 2;
    private const byte PortDown = 1 << 3;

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

        var frame = CollectFrame();

        try
        {
            SubmitBodySourceGrants(ref frame);
            SubmitPortEdges(ref frame);
            ReleaseMissingGrants(ref frame);
        }
        finally
        {
            frame.Dispose();
        }
    }

    private AdapterFrame CollectFrame()
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<OwnedGameplayTag>());
        using var entities = query.ToEntityArray(Allocator.Temp);
        var frame = new AdapterFrame(CalculateFrameCapacity(entities.Length));

        for (int i = 0; i < entities.Length; i++)
        {
            var entity = entities[i];
            var tags = EntityManager.GetBuffer<OwnedGameplayTag>(entity);
            var portMask = ReadPortMask(tags, out var hasRigidSource);

            if (hasRigidSource && frame.RigidSources.Add(entity))
            {
                frame.RigidSourceOrder.Add(entity);
            }

            if (!EntityLifecycle.CanUse(EntityManager, entity)
                || !EntityManager.HasComponent<GridPosition>(entity)
                || !EntityManager.HasComponent<GridPresenceTag>(entity))
            {
                continue;
            }

            frame.Candidates.Add(new CandidateRecord
            {
                Entity = entity,
                Cell = GridSpatialIndexKeys.ToCellKey(EntityManager.GetComponentData<GridPosition>(entity).Value),
                PortMask = portMask
            });
        }

        SortEntities(frame.RigidSourceOrder);
        SortCandidates(frame.Candidates);

        for (int i = 0; i < frame.Candidates.Length; i++)
        {
            frame.CellCandidates.Add(frame.Candidates[i].Cell, i);
        }

        CollectAdapterGrants(ref frame);
        CollectPendingGrantRequests(ref frame);
        CollectPendingReleaseRequests(ref frame);
        CollectHardEdgePairs(ref frame);
        CollectPendingHardEdgePairs(ref frame);
        return frame;
    }

    private int CalculateFrameCapacity(int ownedTagCount)
    {
        var capacity = ownedTagCount;

        using (var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceGrant<RigidBodyScopeTag>>()))
        {
            capacity += query.CalculateEntityCount();
        }

        using (var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceGrantRequest<RigidBodyScopeTag>>()))
        {
            capacity += query.CalculateEntityCount();
        }

        using (var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceReleaseRequest<RigidBodyScopeTag>>()))
        {
            capacity += query.CalculateEntityCount();
        }

        using (var query = EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<GraphEdge>(),
            ComponentType.ReadOnly<HardEdgeTag>()))
        {
            capacity += query.CalculateEntityCount();
        }

        using (var query = EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<GraphCreateRequest>(),
            ComponentType.ReadOnly<HardEdgeTag>()))
        {
            capacity += query.CalculateEntityCount();
        }

        return math.max(16, capacity + ownedTagCount * 4);
    }

    private void SubmitBodySourceGrants(ref AdapterFrame frame)
    {
        var crud = new RelationCrud(EntityManager);

        for (int i = 0; i < frame.RigidSourceOrder.Length; i++)
        {
            var source = frame.RigidSourceOrder[i];

            if (!EntityLifecycle.CanUse(EntityManager, source)
                || frame.AdapterGrants.Contains(source)
                || frame.PendingGrantRequests.Contains(source))
            {
                continue;
            }

            crud.GrantBodySource<RigidBodyScopeTag>(source, GrantKey);
            frame.PendingGrantRequests.Add(source);
        }
    }

    private void SubmitPortEdges(ref AdapterFrame frame)
    {
        var crud = new RelationCrud(EntityManager);

        for (int i = 0; i < frame.Candidates.Length; i++)
        {
            var source = frame.Candidates[i];

            TryCreateForDirection(ref frame, crud, source, new int2(1, 0), PortRight, PortLeft);
            TryCreateForDirection(ref frame, crud, source, new int2(-1, 0), PortLeft, PortRight);
            TryCreateForDirection(ref frame, crud, source, new int2(0, 1), PortUp, PortDown);
            TryCreateForDirection(ref frame, crud, source, new int2(0, -1), PortDown, PortUp);
        }
    }

    private void ReleaseMissingGrants(ref AdapterFrame frame)
    {
        var crud = new RelationCrud(EntityManager);

        for (int i = 0; i < frame.AdapterGrantOrder.Length; i++)
        {
            var source = frame.AdapterGrantOrder[i];

            if (frame.PendingReleaseRequests.Contains(source)
                || frame.RigidSources.Contains(source))
            {
                continue;
            }

            crud.ReleaseBodySource<RigidBodyScopeTag>(source, GrantKey);
            frame.PendingReleaseRequests.Add(source);
        }
    }

    private void TryCreateForDirection(
        ref AdapterFrame frame,
        RelationCrud crud,
        CandidateRecord source,
        int2 offset,
        byte sourcePort,
        byte targetPort)
    {
        if ((source.PortMask & sourcePort) == 0)
        {
            return;
        }

        var targetCell = GridSpatialIndexKeys.ToCellKey(source.Cell.Value + offset);
        var selected = Entity.Null;

        if (!frame.CellCandidates.TryGetFirstValue(targetCell, out var candidateIndex, out var iterator))
        {
            return;
        }

        do
        {
            var target = frame.Candidates[candidateIndex];

            if (target.Entity == source.Entity
                || CompareEntity(source.Entity, target.Entity) > 0
                || (target.PortMask & targetPort) == 0)
            {
                continue;
            }

            var pair = EntityPairKey.Create(source.Entity, target.Entity);

            if (frame.HardEdgePairs.Contains(pair))
            {
                continue;
            }

            if (selected == Entity.Null || CompareEntity(target.Entity, selected) < 0)
            {
                selected = target.Entity;
            }
        }
        while (frame.CellCandidates.TryGetNextValue(out candidateIndex, ref iterator));

        if (selected == Entity.Null)
        {
            return;
        }

        var selectedPair = EntityPairKey.Create(source.Entity, selected);
        crud.CreateEdge(source.Entity, selected).WithEdgeTag<HardEdgeTag>();
        frame.HardEdgePairs.Add(selectedPair);
    }

    private void CollectAdapterGrants(ref AdapterFrame frame)
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceGrant<RigidBodyScopeTag>>());
        using var grants = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < grants.Length; i++)
        {
            var grant = EntityManager.GetComponentData<BodySourceGrant<RigidBodyScopeTag>>(grants[i]);

            if (grant.Key.Value == GrantKey.Value)
            {
                frame.AdapterGrants.Add(grant.Source);
                frame.AdapterGrantOrder.Add(grant.Source);
            }
        }

        SortEntities(frame.AdapterGrantOrder);
    }

    private void CollectPendingGrantRequests(ref AdapterFrame frame)
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceGrantRequest<RigidBodyScopeTag>>());
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var request = EntityManager.GetComponentData<BodySourceGrantRequest<RigidBodyScopeTag>>(requests[i]);

            if (request.Key.Value == GrantKey.Value)
            {
                frame.PendingGrantRequests.Add(request.Source);
            }
        }
    }

    private void CollectPendingReleaseRequests(ref AdapterFrame frame)
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceReleaseRequest<RigidBodyScopeTag>>());
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var request = EntityManager.GetComponentData<BodySourceReleaseRequest<RigidBodyScopeTag>>(requests[i]);

            if (request.Key.Value == GrantKey.Value)
            {
                frame.PendingReleaseRequests.Add(request.Source);
            }
        }
    }

    private void CollectHardEdgePairs(ref AdapterFrame frame)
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

            if (EntityLifecycle.CanUse(EntityManager, graphEdge.A)
                && EntityLifecycle.CanUse(EntityManager, graphEdge.B))
            {
                frame.HardEdgePairs.Add(EntityPairKey.Create(graphEdge.A, graphEdge.B));
            }
        }
    }

    private void CollectPendingHardEdgePairs(ref AdapterFrame frame)
    {
        using var query = EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<GraphCreateRequest>(),
            ComponentType.ReadOnly<HardEdgeTag>());
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var request = EntityManager.GetComponentData<GraphCreateRequest>(requests[i]);
            frame.HardEdgePairs.Add(EntityPairKey.Create(request.A, request.B));
        }
    }

    private static byte ReadPortMask(DynamicBuffer<OwnedGameplayTag> tags, out bool hasRigidSource)
    {
        var mask = (byte)0;
        hasRigidSource = false;

        for (int i = 0; i < tags.Length; i++)
        {
            if (tags[i].Count <= 0)
            {
                continue;
            }

            var tag = tags[i].Tag;

            if (tag.Value == RigidBodyRelationTagIds.BodySourceRigid.Value)
            {
                hasRigidSource = true;
            }
            else if (tag.Value == RigidBodyRelationTagIds.PortRight.Value)
            {
                mask |= PortRight;
            }
            else if (tag.Value == RigidBodyRelationTagIds.PortLeft.Value)
            {
                mask |= PortLeft;
            }
            else if (tag.Value == RigidBodyRelationTagIds.PortUp.Value)
            {
                mask |= PortUp;
            }
            else if (tag.Value == RigidBodyRelationTagIds.PortDown.Value)
            {
                mask |= PortDown;
            }
        }

        return mask;
    }

    private static void SortEntities(NativeList<Entity> entities)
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

    private static void SortCandidates(NativeList<CandidateRecord> candidates)
    {
        for (int i = 0; i < candidates.Length - 1; i++)
        {
            var selected = i;

            for (int j = i + 1; j < candidates.Length; j++)
            {
                if (CompareEntity(candidates[j].Entity, candidates[selected].Entity) < 0)
                {
                    selected = j;
                }
            }

            if (selected != i)
            {
                var temp = candidates[i];
                candidates[i] = candidates[selected];
                candidates[selected] = temp;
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

    private struct CandidateRecord
    {
        public Entity Entity;
        public GridCellKey Cell;
        public byte PortMask;
    }

    private struct EntityPairKey : System.IEquatable<EntityPairKey>
    {
        public Entity A;
        public Entity B;

        public static EntityPairKey Create(Entity a, Entity b)
        {
            return CompareEntity(a, b) <= 0
                ? new EntityPairKey { A = a, B = b }
                : new EntityPairKey { A = b, B = a };
        }

        public bool Equals(EntityPairKey other)
        {
            return A == other.A && B == other.B;
        }

        public override bool Equals(object obj)
        {
            return obj is EntityPairKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return unchecked((int)math.hash(new int4(A.Index, A.Version, B.Index, B.Version)));
        }
    }

    private struct AdapterFrame : System.IDisposable
    {
        public NativeList<CandidateRecord> Candidates;
        public NativeParallelMultiHashMap<GridCellKey, int> CellCandidates;
        public NativeHashSet<Entity> RigidSources;
        public NativeList<Entity> RigidSourceOrder;
        public NativeHashSet<Entity> AdapterGrants;
        public NativeList<Entity> AdapterGrantOrder;
        public NativeHashSet<Entity> PendingGrantRequests;
        public NativeHashSet<Entity> PendingReleaseRequests;
        public NativeHashSet<EntityPairKey> HardEdgePairs;

        public AdapterFrame(int capacity)
        {
            Candidates = new NativeList<CandidateRecord>(capacity, Allocator.Temp);
            CellCandidates = new NativeParallelMultiHashMap<GridCellKey, int>(capacity, Allocator.Temp);
            RigidSources = new NativeHashSet<Entity>(capacity, Allocator.Temp);
            RigidSourceOrder = new NativeList<Entity>(capacity, Allocator.Temp);
            AdapterGrants = new NativeHashSet<Entity>(capacity, Allocator.Temp);
            AdapterGrantOrder = new NativeList<Entity>(capacity, Allocator.Temp);
            PendingGrantRequests = new NativeHashSet<Entity>(capacity, Allocator.Temp);
            PendingReleaseRequests = new NativeHashSet<Entity>(capacity, Allocator.Temp);
            HardEdgePairs = new NativeHashSet<EntityPairKey>(capacity, Allocator.Temp);
        }

        public void Dispose()
        {
            Candidates.Dispose();
            CellCandidates.Dispose();
            RigidSources.Dispose();
            RigidSourceOrder.Dispose();
            AdapterGrants.Dispose();
            AdapterGrantOrder.Dispose();
            PendingGrantRequests.Dispose();
            PendingReleaseRequests.Dispose();
            HardEdgePairs.Dispose();
        }
    }
}

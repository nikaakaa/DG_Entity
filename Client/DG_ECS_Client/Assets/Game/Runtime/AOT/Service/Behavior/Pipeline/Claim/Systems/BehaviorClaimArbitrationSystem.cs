using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorClaimCandidateBuildSystemGroup))]
[UpdateBefore(typeof(BehaviorRequestResultLifecycleSystem))]
public partial class BehaviorClaimArbitrationSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        var tick = ReadSimulationTick();
        using var claims = CollectClaims(tick);

        if (claims.Length == 0)
        {
            return;
        }

        using var winners = SelectWinners(claims);
        using var requests = CollectRequests(claims);

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];

            if (TryGetRejectedCandidate(requestEntity, claims, winners, out var rejectedCandidate))
            {
                RejectRequest(requestEntity, tick, rejectedCandidate);
                continue;
            }

            AcceptRequest(requestEntity, claims, tick);
        }
    }

    private NativeList<ArbitrationClaim> CollectClaims(uint tick)
    {
        var claims = new NativeList<ArbitrationClaim>(Allocator.Temp);
        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorClaimCandidateGenerated),
            typeof(BehaviorClaimCandidate));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
                || EntityManager.HasComponent<BehaviorClaimArbitrated>(requestEntity)
                || !BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
            {
                continue;
            }

            var generated = EntityManager.GetComponentData<BehaviorClaimCandidateGenerated>(requestEntity);

            if (generated.Tick != tick)
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);
            var candidates = EntityManager.GetBuffer<BehaviorClaimCandidate>(requestEntity);

            for (int j = 0; j < candidates.Length; j++)
            {
                var candidate = candidates[j];
                claims.Add(new ArbitrationClaim
                {
                    RequestEntity = requestEntity,
                    Request = request,
                    Candidate = candidate,
                    StableSortKey = ReadStableSortKey(request, candidate)
                });
            }
        }

        return claims;
    }

    private NativeList<ResourceWinner> SelectWinners(NativeList<ArbitrationClaim> claims)
    {
        var winners = new NativeList<ResourceWinner>(Allocator.Temp);

        for (int i = 0; i < claims.Length; i++)
        {
            var winnerIndex = FindWinner(winners, claims[i].Candidate);

            if (winnerIndex < 0)
            {
                winners.Add(new ResourceWinner
                {
                    Candidate = claims[i].Candidate,
                    ClaimIndex = i
                });
                continue;
            }

            if (IsBetterClaim(claims[i], claims[winners[winnerIndex].ClaimIndex]))
            {
                winners[winnerIndex] = new ResourceWinner
                {
                    Candidate = claims[i].Candidate,
                    ClaimIndex = i
                };
            }
        }

        return winners;
    }

    private NativeList<Entity> CollectRequests(NativeList<ArbitrationClaim> claims)
    {
        var requests = new NativeList<Entity>(Allocator.Temp);

        for (int i = 0; i < claims.Length; i++)
        {
            AddUniqueEntity(requests, claims[i].RequestEntity);
        }

        return requests;
    }

    private static bool TryGetRejectedCandidate(
        Entity requestEntity,
        NativeList<ArbitrationClaim> claims,
        NativeList<ResourceWinner> winners,
        out BehaviorClaimCandidate rejectedCandidate)
    {
        for (int i = 0; i < claims.Length; i++)
        {
            if (claims[i].RequestEntity != requestEntity)
            {
                continue;
            }

            var winnerIndex = FindWinner(winners, claims[i].Candidate);

            if (winnerIndex < 0)
            {
                continue;
            }

            var winningClaim = claims[winners[winnerIndex].ClaimIndex];

            if (winningClaim.RequestEntity != claims[i].RequestEntity)
            {
                rejectedCandidate = claims[i].Candidate;
                return true;
            }
        }

        rejectedCandidate = default;
        return false;
    }

    private void AcceptRequest(Entity requestEntity, NativeList<ArbitrationClaim> claims, uint tick)
    {
        var accepted = EnsureAcceptedBuffer(requestEntity);
        accepted.Clear();

        for (int i = 0; i < claims.Length; i++)
        {
            if (claims[i].RequestEntity != requestEntity)
            {
                continue;
            }

            var candidate = claims[i].Candidate;
            accepted.Add(new BehaviorAcceptedClaimIntent
            {
                RequestId = claims[i].Request.RequestId,
                ResourceKind = candidate.ResourceKind,
                ResourceEntity = candidate.ResourceEntity,
                ResourceCell = candidate.ResourceCell,
                Priority = candidate.Priority,
                CreatedTick = candidate.CreatedTick,
                StableSortKey = claims[i].StableSortKey,
                ArbitrationTick = tick
            });
        }

        var acceptedCount = accepted.Length;
        var firstAccepted = acceptedCount > 0 ? accepted[0] : default;
        EntityManager.AddComponentData(requestEntity, new BehaviorClaimArbitrated
        {
            Tick = tick,
            Accepted = 1
        });
        BehaviorTraceWriter.Append(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.ClaimArbitration,
            BehaviorTraceKind.Winner,
            detail: new FixedString64Bytes($"Accepted:{acceptedCount}"),
            targetEntity: acceptedCount > 0 ? firstAccepted.ResourceEntity : Entity.Null,
            cell: acceptedCount > 0 ? firstAccepted.ResourceCell : default);
    }

    private void RejectRequest(Entity requestEntity, uint tick, BehaviorClaimCandidate rejectedCandidate)
    {
        if (EntityManager.HasBuffer<BehaviorAcceptedClaimIntent>(requestEntity))
        {
            EntityManager.GetBuffer<BehaviorAcceptedClaimIntent>(requestEntity).Clear();
        }

        if (!EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
        {
            BehaviorRequestTerminalWriter.TryMark(
                EntityManager,
                requestEntity,
                tick,
                BehaviorResultKind.Rejected,
                BehaviorRequestTerminalReason.ArbitrationFailed,
                BuildRejectedDetail(rejectedCandidate));
        }

        BehaviorTraceWriter.Append(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.ClaimArbitration,
            BehaviorTraceKind.Loser,
            BehaviorRequestTerminalReason.ArbitrationFailed,
            BuildRejectedDetail(rejectedCandidate),
            rejectedCandidate.ResourceEntity,
            rejectedCandidate.ResourceCell);
        EntityManager.AddComponentData(requestEntity, new BehaviorClaimArbitrated
        {
            Tick = tick,
            Accepted = 0
        });
    }

    private DynamicBuffer<BehaviorAcceptedClaimIntent> EnsureAcceptedBuffer(Entity requestEntity)
    {
        if (!EntityManager.HasBuffer<BehaviorAcceptedClaimIntent>(requestEntity))
        {
            EntityManager.AddBuffer<BehaviorAcceptedClaimIntent>(requestEntity);
        }

        return EntityManager.GetBuffer<BehaviorAcceptedClaimIntent>(requestEntity);
    }

    private ulong ReadStableSortKey(BehaviorRequest request, BehaviorClaimCandidate candidate)
    {
        if (TryReadStableEntityId(request.Actor, out var stableId))
        {
            return stableId;
        }

        if (TryReadStableEntityId(request.Owner, out stableId))
        {
            return stableId;
        }

        if (TryReadStableEntityId(request.Anchor, out stableId))
        {
            return stableId;
        }

        return candidate.StableSortKey;
    }

    private bool TryReadStableEntityId(Entity entity, out ulong stableId)
    {
        if (entity != Entity.Null
            && EntityManager.HasComponent<StableEntityId>(entity))
        {
            stableId = EntityManager.GetComponentData<StableEntityId>(entity).Value;
            return true;
        }

        stableId = 0;
        return false;
    }

    private static int FindWinner(NativeList<ResourceWinner> winners, BehaviorClaimCandidate candidate)
    {
        for (int i = 0; i < winners.Length; i++)
        {
            if (IsSameResource(winners[i].Candidate, candidate))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool IsBetterClaim(ArbitrationClaim left, ArbitrationClaim right)
    {
        if (left.Candidate.Priority != right.Candidate.Priority)
        {
            return left.Candidate.Priority > right.Candidate.Priority;
        }

        if (left.StableSortKey != right.StableSortKey)
        {
            return left.StableSortKey < right.StableSortKey;
        }

        if (left.Request.RequestId.RuntimeId.Value != right.Request.RequestId.RuntimeId.Value)
        {
            return left.Request.RequestId.RuntimeId.Value < right.Request.RequestId.RuntimeId.Value;
        }

        if (left.Request.RequestId.LocalSequence != right.Request.RequestId.LocalSequence)
        {
            return left.Request.RequestId.LocalSequence < right.Request.RequestId.LocalSequence;
        }

        return false;
    }

    private static bool IsSameResource(BehaviorClaimCandidate left, BehaviorClaimCandidate right)
    {
        return left.ResourceKind == right.ResourceKind
            && left.ResourceEntity == right.ResourceEntity
            && math.all(left.ResourceCell == right.ResourceCell);
    }

    private static FixedString64Bytes BuildRejectedDetail(BehaviorClaimCandidate candidate)
    {
        if (candidate.ResourceKind == BehaviorClaimResourceKind.CurrentGridCell)
        {
            return new FixedString64Bytes($"ResourceKey:{candidate.ResourceKind}:{candidate.ResourceCell.x},{candidate.ResourceCell.y}");
        }

        return new FixedString64Bytes($"ResourceKey:{candidate.ResourceKind}:{candidate.ResourceEntity.Index}:{candidate.ResourceEntity.Version}");
    }

    private static void AddUniqueEntity(NativeList<Entity> entities, Entity entity)
    {
        if (!ContainsEntity(entities, entity))
        {
            entities.Add(entity);
        }
    }

    private static bool ContainsEntity(NativeList<Entity> entities, Entity entity)
    {
        for (int i = 0; i < entities.Length; i++)
        {
            if (entities[i] == entity)
            {
                return true;
            }
        }

        return false;
    }

    private uint ReadSimulationTick()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }

    private struct ArbitrationClaim
    {
        public Entity RequestEntity;
        public BehaviorRequest Request;
        public BehaviorClaimCandidate Candidate;
        public ulong StableSortKey;
    }

    private struct ResourceWinner
    {
        public BehaviorClaimCandidate Candidate;
        public int ClaimIndex;
    }
}

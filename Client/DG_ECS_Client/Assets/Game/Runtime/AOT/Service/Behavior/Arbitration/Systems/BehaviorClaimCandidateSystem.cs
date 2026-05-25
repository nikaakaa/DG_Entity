using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorClaimCandidateBuildSystemGroup))]
public partial class BehaviorClaimCandidateSystem : SystemBase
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

        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorResolveResult));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);
        var tick = ReadSimulationTick();

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (EntityManager.HasComponent<BehaviorClaimCandidateGenerated>(requestEntity)
                || EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
                || !BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
            {
                continue;
            }

            var resolveResult = EntityManager.GetComponentData<BehaviorResolveResult>(requestEntity);

            if (resolveResult.Status != BehaviorResolveStatus.Succeeded)
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);
            var candidates = EnsureCandidates(requestEntity);

            AddBodyCandidates(requestEntity, request, candidates);
            AddMemberCandidates(requestEntity, request, candidates);
            AddEdgeCandidates(requestEntity, request, candidates);

            if (candidates.Length == 0)
            {
                SetClaimFailed(requestEntity, tick);
                continue;
            }

            EntityManager.AddComponentData(requestEntity, new BehaviorClaimCandidateGenerated
            {
                Tick = tick
            });
        }
    }

    private DynamicBuffer<BehaviorClaimCandidate> EnsureCandidates(Entity requestEntity)
    {
        if (!EntityManager.HasBuffer<BehaviorClaimCandidate>(requestEntity))
        {
            EntityManager.AddBuffer<BehaviorClaimCandidate>(requestEntity);
        }

        return EntityManager.GetBuffer<BehaviorClaimCandidate>(requestEntity);
    }

    private void AddBodyCandidates(
        Entity requestEntity,
        BehaviorRequest request,
        DynamicBuffer<BehaviorClaimCandidate> candidates)
    {
        if (!EntityManager.HasBuffer<BehaviorResolvedBody>(requestEntity))
        {
            return;
        }

        var bodies = EntityManager.GetBuffer<BehaviorResolvedBody>(requestEntity);

        for (int i = 0; i < bodies.Length; i++)
        {
            var body = bodies[i].Body;

            if (!EntityLifecycle.CanUse(EntityManager, body))
            {
                continue;
            }

            AddCandidate(request, candidates, BehaviorClaimResourceKind.ActionSlot, body, default);
            AddCandidate(request, candidates, BehaviorClaimResourceKind.MotionSlot, body, default);
        }
    }

    private void AddMemberCandidates(
        Entity requestEntity,
        BehaviorRequest request,
        DynamicBuffer<BehaviorClaimCandidate> candidates)
    {
        if (!EntityManager.HasBuffer<BehaviorResolvedMember>(requestEntity))
        {
            return;
        }

        var members = EntityManager.GetBuffer<BehaviorResolvedMember>(requestEntity);

        for (int i = 0; i < members.Length; i++)
        {
            var member = members[i].Member;

            if (!EntityLifecycle.CanUse(EntityManager, member))
            {
                continue;
            }

            if (EntityManager.HasComponent<GridPosition>(member))
            {
                var cell = EntityManager.GetComponentData<GridPosition>(member).Value;
                AddCandidate(request, candidates, BehaviorClaimResourceKind.CurrentGridCell, Entity.Null, cell);
            }

            AddCandidate(request, candidates, BehaviorClaimResourceKind.RotationSlot, member, default);
        }
    }

    private void AddEdgeCandidates(
        Entity requestEntity,
        BehaviorRequest request,
        DynamicBuffer<BehaviorClaimCandidate> candidates)
    {
        if (!EntityManager.HasBuffer<BehaviorResolvedEdge>(requestEntity))
        {
            return;
        }

        var edges = EntityManager.GetBuffer<BehaviorResolvedEdge>(requestEntity);

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i].Edge;

            if (!EntityLifecycle.CanUse(EntityManager, edge))
            {
                continue;
            }

            AddCandidate(request, candidates, BehaviorClaimResourceKind.TagWrite, edge, default);
        }
    }

    private void AddCandidate(
        BehaviorRequest request,
        DynamicBuffer<BehaviorClaimCandidate> candidates,
        BehaviorClaimResourceKind kind,
        Entity resourceEntity,
        int2 resourceCell)
    {
        if (HasCandidate(candidates, kind, resourceEntity, resourceCell))
        {
            return;
        }

        candidates.Add(new BehaviorClaimCandidate
        {
            RequestId = request.RequestId,
            ResourceKind = kind,
            ResourceEntity = resourceEntity,
            ResourceCell = resourceCell,
            Priority = request.Priority,
            CreatedTick = request.CreatedTick,
            StableSortKey = ReadStableSortKey(resourceEntity, request)
        });
    }

    private static bool HasCandidate(
        DynamicBuffer<BehaviorClaimCandidate> candidates,
        BehaviorClaimResourceKind kind,
        Entity resourceEntity,
        int2 resourceCell)
    {
        for (int i = 0; i < candidates.Length; i++)
        {
            var candidate = candidates[i];

            if (candidate.ResourceKind == kind
                && candidate.ResourceEntity == resourceEntity
                && math.all(candidate.ResourceCell == resourceCell))
            {
                return true;
            }
        }

        return false;
    }

    private ulong ReadStableSortKey(Entity resourceEntity, BehaviorRequest request)
    {
        if (resourceEntity != Entity.Null
            && EntityManager.HasComponent<StableEntityId>(resourceEntity))
        {
            return EntityManager.GetComponentData<StableEntityId>(resourceEntity).Value;
        }

        return 0;
    }

    private void SetClaimFailed(Entity requestEntity, uint tick)
    {
        var terminal = new BehaviorRequestTerminal
        {
            ResultKind = BehaviorResultKind.Rejected,
            Reason = BehaviorRequestTerminalReason.ClaimFailed,
            Detail = new FixedString64Bytes("NoClaimCandidate"),
            ResultEmitted = 0,
            TerminalTick = tick
        };

        EntityManager.AddComponentData(requestEntity, terminal);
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
}

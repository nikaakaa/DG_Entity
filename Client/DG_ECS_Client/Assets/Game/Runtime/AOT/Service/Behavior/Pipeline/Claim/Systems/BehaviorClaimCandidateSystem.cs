using Unity.Collections;
using Unity.Entities;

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

            if (!EntityManager.HasBuffer<BehaviorClaimCandidate>(requestEntity))
            {
                EntityManager.AddComponentData(requestEntity, new BehaviorClaimCandidateGenerated
                {
                    Tick = tick
                });
                BehaviorTraceWriter.Append(
                    EntityManager,
                    requestEntity,
                    tick,
                    BehaviorTraceStage.ClaimCandidate,
                    BehaviorTraceKind.ClaimSkipped,
                    detail: new FixedString64Bytes("NoClaimBuffer"));
                continue;
            }

            var candidates = EntityManager.GetBuffer<BehaviorClaimCandidate>(requestEntity);
            var candidateCount = candidates.Length;
            var firstCandidate = candidateCount > 0 ? candidates[0] : default;

            if (candidateCount == 0)
            {
                SetClaimFailed(requestEntity, tick);
                continue;
            }

            EntityManager.AddComponentData(requestEntity, new BehaviorClaimCandidateGenerated
            {
                Tick = tick
            });
            BehaviorTraceWriter.Append(
                EntityManager,
                requestEntity,
                tick,
                BehaviorTraceStage.ClaimCandidate,
                BehaviorTraceKind.CandidateDeclared,
                detail: new FixedString64Bytes($"Candidates:{candidateCount}"),
                targetEntity: firstCandidate.ResourceEntity,
                cell: firstCandidate.ResourceCell);
        }
    }

    private void SetClaimFailed(Entity requestEntity, uint tick)
    {
        BehaviorRequestTerminalWriter.TrySet(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.ClaimCandidate,
            BehaviorTraceKind.Failed,
            BehaviorResultKind.Rejected,
            BehaviorRequestTerminalReason.ClaimFailed,
            new FixedString64Bytes("NoClaimCandidate"));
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

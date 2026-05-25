using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorCommitSystemGroup))]
public partial class BehaviorGridPositionCommitSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.Commit) == 0)
        {
            return;
        }

        var tick = ReadSimulationTick();
        using var requestQuery = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorConsequencePlan),
            typeof(BehaviorGridDisplacementEffect));
        using var requestEntities = requestQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
                || EntityManager.HasComponent<BehaviorCommitApplied>(requestEntity)
                || !BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
            {
                continue;
            }

            var plans = EntityManager.GetBuffer<BehaviorConsequencePlan>(requestEntity);

            if (!TryGetAcceptedPlan(plans, tick, out var plan, out var planIndex))
            {
                FailRequest(requestEntity, tick, "AmbiguousRequestPlan");
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (!AreSameRequest(request.RequestId, plan.RequestId)
                || !HasAcceptedIntent(requestEntity, plan.RequestId)
                || !CanCommitPlan(requestEntity, plan.PlanId, out var effectCount))
            {
                FailRequest(requestEntity, tick, "CommitFailed");
                continue;
            }

            ApplyPlan(requestEntity, plan.PlanId);
            plan.Status = BehaviorConsequencePlanStatus.Applied;
            plans[planIndex] = plan;
            EntityManager.AddComponentData(requestEntity, new BehaviorCommitApplied
            {
                PlanId = plan.PlanId,
                Tick = tick,
                EffectCount = effectCount
            });
            EntityManager.AddComponentData(requestEntity, new BehaviorRequestTerminal
            {
                ResultKind = BehaviorResultKind.Succeeded,
                Reason = BehaviorRequestTerminalReason.None,
                Detail = default,
                ResultEmitted = 0,
                TerminalTick = tick
            });
        }
    }

    private bool TryGetAcceptedPlan(
        DynamicBuffer<BehaviorConsequencePlan> plans,
        uint tick,
        out BehaviorConsequencePlan acceptedPlan,
        out int acceptedPlanIndex)
    {
        acceptedPlan = default;
        acceptedPlanIndex = -1;

        for (int i = 0; i < plans.Length; i++)
        {
            var plan = plans[i];

            if (plan.CreatedTick != tick
                || plan.PlanKind != BehaviorConsequencePlanKind.GridDisplacement
                || plan.Status != BehaviorConsequencePlanStatus.Accepted)
            {
                continue;
            }

            if (acceptedPlanIndex >= 0)
            {
                acceptedPlan = default;
                acceptedPlanIndex = -1;
                return false;
            }

            acceptedPlan = plan;
            acceptedPlanIndex = i;
        }

        return acceptedPlanIndex >= 0;
    }

    private bool CanCommitPlan(Entity requestEntity, BehaviorConsequencePlanId planId, out int effectCount)
    {
        effectCount = 0;
        var effects = EntityManager.GetBuffer<BehaviorGridDisplacementEffect>(requestEntity);

        for (int i = 0; i < effects.Length; i++)
        {
            var effect = effects[i];

            if (!AreSamePlan(effect.PlanId, planId))
            {
                continue;
            }

            effectCount++;

            if (!CanCommitTarget(effect.Target)
                || !IsCurrentCell(effect.Target, effect.FromCell))
            {
                return false;
            }
        }

        return effectCount > 0;
    }

    private void ApplyPlan(Entity requestEntity, BehaviorConsequencePlanId planId)
    {
        var effects = EntityManager.GetBuffer<BehaviorGridDisplacementEffect>(requestEntity);

        for (int i = 0; i < effects.Length; i++)
        {
            var effect = effects[i];

            if (AreSamePlan(effect.PlanId, planId))
            {
                EntityManager.SetComponentData(effect.Target, new GridPosition { Value = effect.ToCell });
            }
        }
    }

    private bool HasAcceptedIntent(Entity requestEntity, BehaviorRequestId requestId)
    {
        if (!EntityManager.HasBuffer<BehaviorAcceptedClaimIntent>(requestEntity))
        {
            return false;
        }

        var accepted = EntityManager.GetBuffer<BehaviorAcceptedClaimIntent>(requestEntity);

        for (int i = 0; i < accepted.Length; i++)
        {
            if (AreSameRequest(accepted[i].RequestId, requestId))
            {
                return true;
            }
        }

        return false;
    }

    private bool CanCommitTarget(Entity target)
    {
        return EntityLifecycle.CanUse(EntityManager, target)
            && EntityManager.HasComponent<GridPosition>(target);
    }

    private bool IsCurrentCell(Entity target, int2 fromCell)
    {
        return math.all(EntityManager.GetComponentData<GridPosition>(target).Value == fromCell);
    }

    private void FailRequest(Entity requestEntity, uint tick, string detail)
    {
        if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
        {
            return;
        }

        EntityManager.AddComponentData(requestEntity, new BehaviorRequestTerminal
        {
            ResultKind = BehaviorResultKind.Failed,
            Reason = BehaviorRequestTerminalReason.CommitFailed,
            Detail = new FixedString64Bytes(detail),
            ResultEmitted = 0,
            TerminalTick = tick
        });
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

    private static bool AreSamePlan(BehaviorConsequencePlanId left, BehaviorConsequencePlanId right)
    {
        return AreSameRequest(left.RequestId, right.RequestId)
            && left.LocalSequence == right.LocalSequence;
    }

    private static bool AreSameRequest(BehaviorRequestId left, BehaviorRequestId right)
    {
        return left.RuntimeId.Value == right.RuntimeId.Value
            && left.LocalSequence == right.LocalSequence;
    }
}

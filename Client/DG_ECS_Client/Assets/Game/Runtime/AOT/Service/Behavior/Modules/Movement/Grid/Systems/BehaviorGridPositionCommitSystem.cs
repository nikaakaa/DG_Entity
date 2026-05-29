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
            typeof(BehaviorConsequencePlanArbitrated),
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
                FailRequestWithMultipleAcceptedPlanPropagation(requestEntity, tick);
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);
            var arbitrated = EntityManager.GetComponentData<BehaviorConsequencePlanArbitrated>(requestEntity);

            if (!AreSameRequest(request.RequestId, plan.RequestId)
                || arbitrated.Tick != tick
                || !CanCommitPlan(requestEntity, plan.PlanId, out var effectCount))
            {
                FailRequestWithPlanPropagation(requestEntity, tick, "CommitFailed", plan.PlanId);
                continue;
            }

            plan.Status = BehaviorConsequencePlanStatus.Applied;
            plans[planIndex] = plan;
            ApplyPlan(requestEntity, plan.PlanId);
            EntityManager.AddComponentData(requestEntity, new BehaviorCommitApplied
            {
                PlanId = plan.PlanId,
                Tick = tick,
                EffectCount = effectCount
            });
            BehaviorTraceWriter.Append(
                EntityManager,
                requestEntity,
                tick,
                BehaviorTraceStage.Commit,
                BehaviorTraceKind.Applied,
                detail: new FixedString64Bytes($"Effects:{effectCount}"),
                planId: plan.PlanId);
            BehaviorRequestTerminalWriter.TryMark(
                EntityManager,
                requestEntity,
                tick,
                BehaviorResultClasses.Succeeded,
                BehaviorResultReasons.None,
                default);
            BehaviorPlanSourcePropagator.Propagate(
                EntityManager,
                requestEntity,
                plan.PlanId,
                tick,
                BehaviorTraceStage.Commit,
                BehaviorTraceKind.Applied,
                BehaviorResultClasses.Succeeded,
                BehaviorResultReasons.None,
                default);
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
                || plan.PlanKindId.Value != BehaviorMovementGridPlanStaticIds.GridDisplacementPlan.Value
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
        var appliedAny = false;

        for (int i = 0; i < effects.Length; i++)
        {
            var effect = effects[i];

            if (AreSamePlan(effect.PlanId, planId))
            {
                EntityManager.SetComponentData(effect.Target, new GridPosition { Value = effect.ToCell });
                appliedAny = true;
            }
        }

        if (appliedAny)
        {
            GridSpatialIndexDirty.Mark(EntityManager);
        }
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

    private void FailRequestWithMultipleAcceptedPlanPropagation(Entity requestEntity, uint tick)
    {
        var detail = new FixedString64Bytes("AmbiguousRequestPlan");
        var acceptedPlanIds = new NativeList<BehaviorConsequencePlanId>(Allocator.Temp);
        var plans = EntityManager.GetBuffer<BehaviorConsequencePlan>(requestEntity);

        for (int i = 0; i < plans.Length; i++)
        {
            var plan = plans[i];

            if (plan.CreatedTick == tick
                && plan.PlanKindId.Value == BehaviorMovementGridPlanStaticIds.GridDisplacementPlan.Value
                && plan.Status == BehaviorConsequencePlanStatus.Accepted)
            {
                acceptedPlanIds.Add(plan.PlanId);
            }
        }

        BehaviorRequestTerminalWriter.TrySet(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.Commit,
            BehaviorTraceKind.Failed,
            BehaviorResultClasses.Failed,
            BehaviorResultReasons.CommitFailed,
            detail);

        for (int i = 0; i < acceptedPlanIds.Length; i++)
        {
            BehaviorPlanSourcePropagator.Propagate(
                EntityManager,
                requestEntity,
                acceptedPlanIds[i],
                tick,
                BehaviorTraceStage.Commit,
                BehaviorTraceKind.Failed,
                BehaviorResultClasses.Failed,
                BehaviorResultReasons.CommitFailed,
                detail);
        }

        acceptedPlanIds.Dispose();
    }

    private void FailRequestWithPlanPropagation(
        Entity requestEntity,
        uint tick,
        string detail,
        BehaviorConsequencePlanId planId)
    {
        var detailString = new FixedString64Bytes(detail);

        BehaviorRequestTerminalWriter.TrySet(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.Commit,
            BehaviorTraceKind.Failed,
            BehaviorResultClasses.Failed,
            BehaviorResultReasons.CommitFailed,
            detailString,
            planId: planId);

        BehaviorPlanSourcePropagator.Propagate(
            EntityManager,
            requestEntity,
            planId,
            tick,
            BehaviorTraceStage.Commit,
            BehaviorTraceKind.Failed,
            BehaviorResultClasses.Failed,
            BehaviorResultReasons.CommitFailed,
            detailString);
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

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorPlanArbitrationSystemGroup))]
public partial class BehaviorPlanArbitrationSystem : SystemBase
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
        using var plans = CollectPlans(tick);

        if (plans.Length == 0)
        {
            return;
        }

        using var rejected = SelectRejectedPlans(plans);
        MarkPlans(plans, rejected, tick);
    }

    private NativeList<PlanRecord> CollectPlans(uint tick)
    {
        var records = new NativeList<PlanRecord>(Allocator.Temp);
        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorConsequencePlanGenerated),
            typeof(BehaviorConsequencePlan),
            typeof(BehaviorGridDisplacementEffect),
            typeof(BehaviorPlanConflictKey));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
                || EntityManager.HasComponent<BehaviorConsequencePlanArbitrated>(requestEntity)
                || !BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
            {
                continue;
            }

            var generated = EntityManager.GetComponentData<BehaviorConsequencePlanGenerated>(requestEntity);

            if (generated.Tick != tick)
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);
            var plans = EntityManager.GetBuffer<BehaviorConsequencePlan>(requestEntity);
            var effects = EntityManager.GetBuffer<BehaviorGridDisplacementEffect>(requestEntity);

            for (int j = 0; j < plans.Length; j++)
            {
                var plan = plans[j];

                if (plan.CreatedTick == tick
                    && plan.Status == BehaviorConsequencePlanStatus.Proposed
                    && plan.PlanKind == BehaviorConsequencePlanKind.GridDisplacement
                    && AreSameRequest(plan.RequestId, request.RequestId)
                    && CountEffects(effects, plan.PlanId) > 0)
                {
                    records.Add(new PlanRecord
                    {
                        RequestEntity = requestEntity,
                        Request = request,
                        Plan = plan,
                        PlanIndex = j
                    });
                }
            }
        }

        return records;
    }

    private NativeList<RejectedPlan> SelectRejectedPlans(NativeList<PlanRecord> plans)
    {
        var rejected = new NativeList<RejectedPlan>(Allocator.Temp);

        RejectMultiplePlansForRequest(plans, rejected);

        for (int i = 0; i < plans.Length; i++)
        {
            if (IsRejected(rejected, plans[i]))
            {
                continue;
            }

            for (int j = i + 1; j < plans.Length; j++)
            {
                if (IsRejected(rejected, plans[j]))
                {
                    continue;
                }

                if (!TryFindConflict(plans[i], plans[j], out var kind, out var target, out var cell))
                {
                    continue;
                }

                var winner = IsBetterPlan(plans[i], plans[j]) ? plans[i] : plans[j];
                var loser = winner.RequestEntity == plans[i].RequestEntity ? plans[j] : plans[i];
                rejected.Add(new RejectedPlan
                {
                    Record = loser,
                    Detail = new BehaviorPlanArbitrationLoserDetail
                    {
                        PlanId = loser.Plan.PlanId,
                        ConflictKind = kind,
                        ConflictingTarget = target,
                        ConflictingCell = cell
                    }
                });
            }
        }

        return rejected;
    }

    private void RejectMultiplePlansForRequest(NativeList<PlanRecord> plans, NativeList<RejectedPlan> rejected)
    {
        for (int i = 0; i < plans.Length; i++)
        {
            var count = 0;

            for (int j = 0; j < plans.Length; j++)
            {
                if (plans[j].RequestEntity == plans[i].RequestEntity)
                {
                    count++;
                }
            }

            if (count > 1 && !IsRejected(rejected, plans[i]))
            {
                rejected.Add(new RejectedPlan
                {
                    Record = plans[i],
                    Detail = new BehaviorPlanArbitrationLoserDetail
                    {
                        PlanId = plans[i].Plan.PlanId,
                        ConflictKind = BehaviorPlanConflictKind.MultiplePlansForRequest
                    }
                });
            }
        }
    }

    private void MarkPlans(NativeList<PlanRecord> plans, NativeList<RejectedPlan> rejected, uint tick)
    {
        for (int i = 0; i < plans.Length; i++)
        {
            var record = plans[i];
            var planBuffer = EntityManager.GetBuffer<BehaviorConsequencePlan>(record.RequestEntity);
            var plan = planBuffer[record.PlanIndex];

            if (TryGetRejected(rejected, record, out var detail))
            {
                plan.Status = BehaviorConsequencePlanStatus.Rejected;
                planBuffer[record.PlanIndex] = plan;
                RejectRequest(record.RequestEntity, tick, detail);
                PropagateTerminalToPlanSources(
                    record.RequestEntity,
                    record.Plan.PlanId,
                    tick,
                    BehaviorResultKind.Rejected,
                    BehaviorRequestTerminalReason.PlanRejected,
                    BuildRejectedDetail(detail));
            }
            else
            {
                plan.Status = BehaviorConsequencePlanStatus.Accepted;
                planBuffer[record.PlanIndex] = plan;
            }

            if (!EntityManager.HasComponent<BehaviorConsequencePlanArbitrated>(record.RequestEntity))
            {
                EntityManager.AddComponentData(record.RequestEntity, new BehaviorConsequencePlanArbitrated { Tick = tick });
            }
        }
    }

    private bool TryFindConflict(
        PlanRecord left,
        PlanRecord right,
        out BehaviorPlanConflictKind kind,
        out Entity target,
        out int2 cell)
    {
        var leftKeys = EntityManager.GetBuffer<BehaviorPlanConflictKey>(left.RequestEntity);
        var rightKeys = EntityManager.GetBuffer<BehaviorPlanConflictKey>(right.RequestEntity);

        for (int i = 0; i < leftKeys.Length; i++)
        {
            var leftKey = leftKeys[i];

            if (!AreSamePlan(leftKey.PlanId, left.Plan.PlanId))
            {
                continue;
            }

            for (int j = 0; j < rightKeys.Length; j++)
            {
                var rightKey = rightKeys[j];

                if (!AreSamePlan(rightKey.PlanId, right.Plan.PlanId)
                    || !AreSameConflictKey(leftKey, rightKey))
                {
                    continue;
                }

                kind = ToConflictKind(leftKey.KeyKind);
                target = leftKey.TargetEntity;
                cell = leftKey.TargetCell;
                return true;
            }
        }

        kind = BehaviorPlanConflictKind.None;
        target = Entity.Null;
        cell = default;
        return false;
    }

    private void RejectRequest(Entity requestEntity, uint tick, BehaviorPlanArbitrationLoserDetail detail)
    {
        if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
        {
            return;
        }

        EntityManager.AddComponentData(requestEntity, new BehaviorRequestTerminal
        {
            ResultKind = BehaviorResultKind.Rejected,
            Reason = BehaviorRequestTerminalReason.PlanRejected,
            Detail = BuildRejectedDetail(detail),
            ResultEmitted = 0,
            TerminalTick = tick
        });
    }

    private void PropagateTerminalToPlanSources(
        Entity requestEntity,
        BehaviorConsequencePlanId planId,
        uint tick,
        BehaviorResultKind resultKind,
        BehaviorRequestTerminalReason reason,
        FixedString64Bytes detail)
    {
        if (!EntityManager.HasBuffer<BehaviorConsequencePlanSource>(requestEntity))
        {
            return;
        }

        var sources = EntityManager.GetBuffer<BehaviorConsequencePlanSource>(requestEntity);
        var requests = new NativeList<Entity>(Allocator.Temp);

        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];

            if (source.Tick == tick && AreSamePlan(source.PlanId, planId))
            {
                AddUnique(requests, source.SourceRequestEntity);
            }
        }

        for (int i = 0; i < requests.Length; i++)
        {
            TerminalRequest(requests[i], tick, resultKind, reason, detail);
        }

        requests.Dispose();
    }

    private void TerminalRequest(
        Entity requestEntity,
        uint tick,
        BehaviorResultKind resultKind,
        BehaviorRequestTerminalReason reason,
        FixedString64Bytes detail)
    {
        if (!EntityLifecycle.CanUse(EntityManager, requestEntity)
            || EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
        {
            return;
        }

        EntityManager.AddComponentData(requestEntity, new BehaviorRequestTerminal
        {
            ResultKind = resultKind,
            Reason = reason,
            Detail = detail,
            ResultEmitted = 0,
            TerminalTick = tick
        });
    }

    private FixedString64Bytes BuildRejectedDetail(BehaviorPlanArbitrationLoserDetail detail)
    {
        switch (detail.ConflictKind)
        {
            case BehaviorPlanConflictKind.MultiplePlansForRequest:
                return new FixedString64Bytes("PlanConflict:Request");
            case BehaviorPlanConflictKind.WriteGridPosition:
                return new FixedString64Bytes($"PlanConflict:WriteGridPosition:{detail.ConflictingTarget.Index}:{detail.ConflictingTarget.Version}");
            case BehaviorPlanConflictKind.OccupyGridCell:
                return new FixedString64Bytes($"PlanConflict:Cell:{detail.ConflictingCell.x},{detail.ConflictingCell.y}");
            case BehaviorPlanConflictKind.MoveTarget:
                return new FixedString64Bytes($"PlanConflict:MoveTarget:{detail.ConflictingTarget.Index}:{detail.ConflictingTarget.Version}");
            default:
                return new FixedString64Bytes("PlanConflict");
        }
    }

    private static bool IsBetterPlan(PlanRecord left, PlanRecord right)
    {
        if (left.Plan.Priority != right.Plan.Priority)
        {
            return left.Plan.Priority > right.Plan.Priority;
        }

        if (left.Plan.StableSortKey != right.Plan.StableSortKey)
        {
            return left.Plan.StableSortKey < right.Plan.StableSortKey;
        }

        if (left.Request.RequestId.RuntimeId.Value != right.Request.RequestId.RuntimeId.Value)
        {
            return left.Request.RequestId.RuntimeId.Value < right.Request.RequestId.RuntimeId.Value;
        }

        if (left.Request.RequestId.LocalSequence != right.Request.RequestId.LocalSequence)
        {
            return left.Request.RequestId.LocalSequence < right.Request.RequestId.LocalSequence;
        }

        return left.Plan.PlanId.LocalSequence < right.Plan.PlanId.LocalSequence;
    }

    private static bool IsRejected(NativeList<RejectedPlan> rejected, PlanRecord record)
    {
        return TryGetRejected(rejected, record, out _);
    }

    private static bool TryGetRejected(
        NativeList<RejectedPlan> rejected,
        PlanRecord record,
        out BehaviorPlanArbitrationLoserDetail detail)
    {
        for (int i = 0; i < rejected.Length; i++)
        {
            if (rejected[i].Record.RequestEntity == record.RequestEntity
                && AreSamePlan(rejected[i].Record.Plan.PlanId, record.Plan.PlanId))
            {
                detail = rejected[i].Detail;
                return true;
            }
        }

        detail = default;
        return false;
    }

    private static int CountEffects(
        DynamicBuffer<BehaviorGridDisplacementEffect> effects,
        BehaviorConsequencePlanId planId)
    {
        var count = 0;

        for (int i = 0; i < effects.Length; i++)
        {
            if (AreSamePlan(effects[i].PlanId, planId))
            {
                count++;
            }
        }

        return count;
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

    private static bool AreSameConflictKey(BehaviorPlanConflictKey left, BehaviorPlanConflictKey right)
    {
        if (left.KeyKind != right.KeyKind)
        {
            return false;
        }

        switch (left.KeyKind)
        {
            case BehaviorPlanConflictKeyKind.WriteGridPosition:
            case BehaviorPlanConflictKeyKind.MoveTarget:
                return left.TargetEntity == right.TargetEntity;
            case BehaviorPlanConflictKeyKind.OccupyGridCell:
                return math.all(left.TargetCell == right.TargetCell);
            default:
                return false;
        }
    }

    private static BehaviorPlanConflictKind ToConflictKind(BehaviorPlanConflictKeyKind keyKind)
    {
        switch (keyKind)
        {
            case BehaviorPlanConflictKeyKind.WriteGridPosition:
                return BehaviorPlanConflictKind.WriteGridPosition;
            case BehaviorPlanConflictKeyKind.OccupyGridCell:
                return BehaviorPlanConflictKind.OccupyGridCell;
            case BehaviorPlanConflictKeyKind.MoveTarget:
                return BehaviorPlanConflictKind.MoveTarget;
            default:
                return BehaviorPlanConflictKind.None;
        }
    }

    private static bool AreSameRequest(BehaviorRequestId left, BehaviorRequestId right)
    {
        return left.RuntimeId.Value == right.RuntimeId.Value
            && left.LocalSequence == right.LocalSequence;
    }

    private static void AddUnique(NativeList<Entity> requests, Entity requestEntity)
    {
        for (int i = 0; i < requests.Length; i++)
        {
            if (requests[i] == requestEntity)
            {
                return;
            }
        }

        requests.Add(requestEntity);
    }

    private struct PlanRecord
    {
        public Entity RequestEntity;
        public BehaviorRequest Request;
        public BehaviorConsequencePlan Plan;
        public int PlanIndex;
    }

    private struct RejectedPlan
    {
        public PlanRecord Record;
        public BehaviorPlanArbitrationLoserDetail Detail;
    }
}

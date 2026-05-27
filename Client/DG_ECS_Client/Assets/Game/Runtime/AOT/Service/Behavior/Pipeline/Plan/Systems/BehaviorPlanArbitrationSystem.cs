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
        using var inputs = new NativeList<BehaviorPlanArbitrationInput>(Allocator.Temp);
        using var conflictKeys = new NativeList<BehaviorPlanArbitrationConflictKey>(Allocator.Temp);
        CollectPlanInputs(tick, inputs, conflictKeys);

        if (inputs.Length == 0)
        {
            return;
        }

        using var decisions = BehaviorPlanArbitrationDecider.Decide(inputs.AsArray(), conflictKeys.AsArray(), Allocator.Temp);
        ApplyDecisions(inputs, decisions, tick);
    }

    private void CollectPlanInputs(
        uint tick,
        NativeList<BehaviorPlanArbitrationInput> inputs,
        NativeList<BehaviorPlanArbitrationConflictKey> conflictKeys)
    {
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
                    AddPlanInput(new PlanRecord
                    {
                        RequestEntity = requestEntity,
                        Request = request,
                        Plan = plan,
                        PlanIndex = j
                    }, inputs, conflictKeys);
                }
            }
        }
    }

    private void AddPlanInput(
        PlanRecord record,
        NativeList<BehaviorPlanArbitrationInput> inputs,
        NativeList<BehaviorPlanArbitrationConflictKey> conflictKeys)
    {
        var inputIndex = inputs.Length;
        inputs.Add(new BehaviorPlanArbitrationInput
        {
            RequestEntity = record.RequestEntity,
            RequestId = record.Request.RequestId,
            PlanId = record.Plan.PlanId,
            PlanIndex = record.PlanIndex,
            Priority = record.Plan.Priority,
            StableSortKey = record.Plan.StableSortKey
        });

        var keys = EntityManager.GetBuffer<BehaviorPlanConflictKey>(record.RequestEntity);

        for (int i = 0; i < keys.Length; i++)
        {
            var key = keys[i];

            if (!AreSamePlan(key.PlanId, record.Plan.PlanId))
            {
                continue;
            }

            conflictKeys.Add(new BehaviorPlanArbitrationConflictKey
            {
                InputIndex = inputIndex,
                PlanId = key.PlanId,
                KeyKind = key.KeyKind,
                TargetEntity = key.TargetEntity,
                TargetCell = key.TargetCell
            });
        }
    }

    private void ApplyDecisions(
        NativeList<BehaviorPlanArbitrationInput> inputs,
        NativeList<BehaviorPlanArbitrationDecision> decisions,
        uint tick)
    {
        for (int i = 0; i < decisions.Length; i++)
        {
            var decision = decisions[i];
            var input = inputs[decision.InputIndex];
            var planBuffer = EntityManager.GetBuffer<BehaviorConsequencePlan>(input.RequestEntity);
            var plan = planBuffer[input.PlanIndex];
            plan.Status = decision.Status;
            planBuffer[input.PlanIndex] = plan;

            if (decision.Status == BehaviorConsequencePlanStatus.Rejected)
            {
                BehaviorTraceWriter.Append(
                    EntityManager,
                    input.RequestEntity,
                    tick,
                    BehaviorTraceStage.PlanArbitration,
                    BehaviorTraceKind.PlanRejected,
                    BehaviorRequestTerminalReason.PlanRejected,
                    BuildRejectedDetail(decision.Detail),
                    decision.Detail.ConflictingTarget,
                    decision.Detail.ConflictingCell,
                    decision.Detail.PlanId);
                RejectRequest(input.RequestEntity, tick, decision.Detail);
                PropagateTerminalToPlanSources(
                    input.RequestEntity,
                    input.PlanId,
                    tick,
                    BehaviorResultKind.Rejected,
                    BehaviorRequestTerminalReason.PlanRejected,
                    BuildRejectedDetail(decision.Detail));
            }
            else
            {
                BehaviorTraceWriter.Append(
                    EntityManager,
                    input.RequestEntity,
                    tick,
                    BehaviorTraceStage.PlanArbitration,
                    BehaviorTraceKind.PlanAccepted,
                    detail: new FixedString64Bytes("Accepted"),
                    planId: input.PlanId);
            }

            if (!EntityManager.HasComponent<BehaviorConsequencePlanArbitrated>(input.RequestEntity))
            {
                EntityManager.AddComponentData(input.RequestEntity, new BehaviorConsequencePlanArbitrated { Tick = tick });
            }
        }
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

        BehaviorTraceWriter.Append(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.PlanArbitration,
            BehaviorTraceKind.PlanRejected,
            reason,
            detail);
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
}

public static class BehaviorPlanArbitrationDecider
{
    public static NativeList<BehaviorPlanArbitrationDecision> Decide(
        NativeArray<BehaviorPlanArbitrationInput> inputs,
        NativeArray<BehaviorPlanArbitrationConflictKey> conflictKeys,
        Allocator allocator)
    {
        var rejected = new NativeList<RejectedPlan>(Allocator.Temp);
        RejectMultiplePlansForRequest(inputs, rejected);

        for (int i = 0; i < inputs.Length; i++)
        {
            if (IsRejected(rejected, i))
            {
                continue;
            }

            for (int j = i + 1; j < inputs.Length; j++)
            {
                if (IsRejected(rejected, j))
                {
                    continue;
                }

                if (!TryFindConflict(inputs, conflictKeys, i, j, out var kind, out var target, out var cell))
                {
                    continue;
                }

                var winnerIndex = IsBetterPlan(inputs[i], inputs[j]) ? i : j;
                var loserIndex = winnerIndex == i ? j : i;
                rejected.Add(new RejectedPlan
                {
                    InputIndex = loserIndex,
                    Detail = new BehaviorPlanArbitrationLoserDetail
                    {
                        PlanId = inputs[loserIndex].PlanId,
                        ConflictKind = kind,
                        ConflictingTarget = target,
                        ConflictingCell = cell
                    }
                });
            }
        }

        var decisions = new NativeList<BehaviorPlanArbitrationDecision>(inputs.Length, allocator);

        for (int i = 0; i < inputs.Length; i++)
        {
            if (TryGetRejected(rejected, i, out var detail))
            {
                decisions.Add(new BehaviorPlanArbitrationDecision
                {
                    InputIndex = i,
                    Status = BehaviorConsequencePlanStatus.Rejected,
                    Detail = detail
                });
            }
            else
            {
                decisions.Add(new BehaviorPlanArbitrationDecision
                {
                    InputIndex = i,
                    Status = BehaviorConsequencePlanStatus.Accepted
                });
            }
        }

        rejected.Dispose();
        return decisions;
    }

    private static void RejectMultiplePlansForRequest(
        NativeArray<BehaviorPlanArbitrationInput> inputs,
        NativeList<RejectedPlan> rejected)
    {
        for (int i = 0; i < inputs.Length; i++)
        {
            var count = 0;

            for (int j = 0; j < inputs.Length; j++)
            {
                if (inputs[j].RequestEntity == inputs[i].RequestEntity)
                {
                    count++;
                }
            }

            if (count > 1 && !IsRejected(rejected, i))
            {
                rejected.Add(new RejectedPlan
                {
                    InputIndex = i,
                    Detail = new BehaviorPlanArbitrationLoserDetail
                    {
                        PlanId = inputs[i].PlanId,
                        ConflictKind = BehaviorPlanConflictKind.MultiplePlansForRequest
                    }
                });
            }
        }
    }

    private static bool TryFindConflict(
        NativeArray<BehaviorPlanArbitrationInput> inputs,
        NativeArray<BehaviorPlanArbitrationConflictKey> conflictKeys,
        int leftIndex,
        int rightIndex,
        out BehaviorPlanConflictKind kind,
        out Entity target,
        out int2 cell)
    {
        for (int i = 0; i < conflictKeys.Length; i++)
        {
            var leftKey = conflictKeys[i];

            if (leftKey.InputIndex != leftIndex
                || !AreSamePlan(leftKey.PlanId, inputs[leftIndex].PlanId))
            {
                continue;
            }

            for (int j = 0; j < conflictKeys.Length; j++)
            {
                var rightKey = conflictKeys[j];

                if (rightKey.InputIndex != rightIndex
                    || !AreSamePlan(rightKey.PlanId, inputs[rightIndex].PlanId)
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

    private static bool IsBetterPlan(BehaviorPlanArbitrationInput left, BehaviorPlanArbitrationInput right)
    {
        if (left.Priority != right.Priority)
        {
            return left.Priority > right.Priority;
        }

        if (left.StableSortKey != right.StableSortKey)
        {
            return left.StableSortKey < right.StableSortKey;
        }

        if (left.RequestId.RuntimeId.Value != right.RequestId.RuntimeId.Value)
        {
            return left.RequestId.RuntimeId.Value < right.RequestId.RuntimeId.Value;
        }

        if (left.RequestId.LocalSequence != right.RequestId.LocalSequence)
        {
            return left.RequestId.LocalSequence < right.RequestId.LocalSequence;
        }

        return left.PlanId.LocalSequence < right.PlanId.LocalSequence;
    }

    private static bool IsRejected(NativeList<RejectedPlan> rejected, int inputIndex)
    {
        return TryGetRejected(rejected, inputIndex, out _);
    }

    private static bool TryGetRejected(
        NativeList<RejectedPlan> rejected,
        int inputIndex,
        out BehaviorPlanArbitrationLoserDetail detail)
    {
        for (int i = 0; i < rejected.Length; i++)
        {
            if (rejected[i].InputIndex == inputIndex)
            {
                detail = rejected[i].Detail;
                return true;
            }
        }

        detail = default;
        return false;
    }

    private static bool AreSamePlan(BehaviorConsequencePlanId left, BehaviorConsequencePlanId right)
    {
        return AreSameRequest(left.RequestId, right.RequestId)
            && left.LocalSequence == right.LocalSequence;
    }

    private static bool AreSameConflictKey(
        BehaviorPlanArbitrationConflictKey left,
        BehaviorPlanArbitrationConflictKey right)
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

    private struct RejectedPlan
    {
        public int InputIndex;
        public BehaviorPlanArbitrationLoserDetail Detail;
    }
}

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(PresentationMaterializationSystem))]
public partial class BehaviorPresentationBodyMotionBridgeSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        if (!SystemAPI.TryGetSingleton<PresentationBodyAnimationTimingConfig>(out var config))
        {
            return;
        }

        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();
        var tick = ReadSimulationTick();

        if ((tickEvent.Flags & TickPipelineFlags.Commit) != 0)
        {
            ProjectCommittedTranslate(tick, config);
        }

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) != 0)
        {
            ProjectBlockedRebound(tick, config);
        }
    }

    private void ProjectCommittedTranslate(uint tick, PresentationBodyAnimationTimingConfig config)
    {
        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorCommitApplied),
            typeof(BehaviorConsequencePlan),
            typeof(BehaviorGridDisplacementEffect));
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var applied = EntityManager.GetComponentData<BehaviorCommitApplied>(requestEntity);

            if (applied.Tick != tick
                || HasBridgeEmitted(requestEntity, tick, applied.PlanId, Entity.Null, PresentationBodyMotionKind.Translate))
            {
                continue;
            }

            if (!TryGetAppliedPlan(requestEntity, applied.PlanId, tick, out var plan)
                || !TryCreateTranslateCue(requestEntity, applied.PlanId, plan, config, tick))
            {
                continue;
            }

            SetBridgeEmitted(requestEntity, tick, applied.PlanId, Entity.Null, PresentationBodyMotionKind.Translate);
        }
    }

    private bool TryCreateTranslateCue(
        Entity requestEntity,
        BehaviorConsequencePlanId planId,
        BehaviorConsequencePlan plan,
        PresentationBodyAnimationTimingConfig config,
        uint tick)
    {
        var effects = EntityManager.GetBuffer<BehaviorGridDisplacementEffect>(requestEntity);
        var selectedEffects = new NativeList<BehaviorGridDisplacementEffect>(Allocator.Temp);

        for (var i = 0; i < effects.Length; i++)
        {
            var effect = effects[i];

            if (!AreSamePlan(effect.PlanId, planId))
            {
                continue;
            }

            if (!EntityLifecycle.CanUse(EntityManager, effect.Target)
                || !EntityManager.HasComponent<BehaviorPresentationNodeView>(effect.Target))
            {
                selectedEffects.Dispose();
                return false;
            }

            selectedEffects.Add(effect);

        }

        if (selectedEffects.Length == 0)
        {
            selectedEffects.Dispose();
            return false;
        }

        using var emittedDirections = new NativeList<int2>(Allocator.Temp);
        var emittedAny = false;

        for (var i = 0; i < selectedEffects.Length; i++)
        {
            var direction = selectedEffects[i].ToCell - selectedEffects[i].FromCell;

            if (ContainsDirection(emittedDirections.AsArray(), direction))
            {
                continue;
            }

            emittedDirections.Add(direction);
            emittedAny |= TryCreateTranslateCueForDirection(requestEntity, planId, plan, config, tick, selectedEffects.AsArray(), direction);
        }

        selectedEffects.Dispose();
        return emittedAny;
    }

    private bool TryCreateTranslateCueForDirection(
        Entity requestEntity,
        BehaviorConsequencePlanId planId,
        BehaviorConsequencePlan plan,
        PresentationBodyAnimationTimingConfig config,
        uint tick,
        NativeArray<BehaviorGridDisplacementEffect> selectedEffects,
        int2 direction)
    {
        var first = true;
        var fromOrigin = int2.zero;
        var toOrigin = int2.zero;

        for (var i = 0; i < selectedEffects.Length; i++)
        {
            var effect = selectedEffects[i];

            if (!math.all(effect.ToCell - effect.FromCell == direction))
            {
                continue;
            }

            if (first)
            {
                fromOrigin = effect.FromCell;
                toOrigin = effect.ToCell;
                first = false;
            }
            else
            {
                fromOrigin = math.min(fromOrigin, effect.FromCell);
                toOrigin = math.min(toOrigin, effect.ToCell);
            }
        }

        if (first)
        {
            return false;
        }

        var requestId = EntityManager.HasComponent<BehaviorRequest>(requestEntity)
            ? EntityManager.GetComponentData<BehaviorRequest>(requestEntity).RequestId
            : plan.RequestId;
        var startTick = plan.CreatedTick;
        var endTick = startTick + math.max(1u, config.TranslateDurationTicks);
        var cueEntity = TransientEventWriter.Create(EntityManager, new PresentationBodyMotionCue
        {
            SourceBody = Entity.Null,
            SourceRequest = requestEntity,
            SourceRequestId = requestId,
            PlanId = planId,
            MotionKind = PresentationBodyMotionKind.Translate,
            Direction = direction,
            FromOrigin = fromOrigin,
            ToOrigin = toOrigin,
            StartTick = startTick,
            EndTick = endTick
        });
        EntityManager.AddComponentData(cueEntity, new PresentationCueTag());
        var members = EntityManager.AddBuffer<PresentationBodyMotionMember>(cueEntity);

        for (var i = 0; i < selectedEffects.Length; i++)
        {
            var effect = selectedEffects[i];

            if (!math.all(effect.ToCell - effect.FromCell == direction))
            {
                continue;
            }

            members.Add(new PresentationBodyMotionMember
            {
                SourceEntity = effect.Target,
                PresentationEntity = Entity.Null,
                FromCell = effect.FromCell,
                ToCell = effect.ToCell
            });
        }

        return true;
    }

    private void ProjectBlockedRebound(uint tick, PresentationBodyAnimationTimingConfig config)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorMovementSolveOutcome));
        using var bodies = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < bodies.Length; i++)
        {
            var body = bodies[i];
            var outcome = EntityManager.GetComponentData<BehaviorMovementSolveOutcome>(body);

            if (outcome.Tick != tick
                || !IsReboundStatus(outcome.Status)
                || HasBridgeEmitted(body, tick, default, body, PresentationBodyMotionKind.Rebound))
            {
                continue;
            }

            if (!TryCreateReboundCue(body, outcome, config, tick))
            {
                continue;
            }

            SetBridgeEmitted(body, tick, default, body, PresentationBodyMotionKind.Rebound);
        }
    }

    private bool TryCreateReboundCue(
        Entity body,
        BehaviorMovementSolveOutcome outcome,
        PresentationBodyAnimationTimingConfig config,
        uint tick)
    {
        if (!EntityManager.HasBuffer<BodyMember>(body))
        {
            return false;
        }

        var bodyMembers = EntityManager.GetBuffer<BodyMember>(body);
        var selectedMembers = new NativeList<Entity>(Allocator.Temp);

        if (bodyMembers.Length == 0)
        {
            selectedMembers.Dispose();
            return false;
        }

        var first = true;
        var origin = int2.zero;

        for (var i = 0; i < bodyMembers.Length; i++)
        {
            var source = bodyMembers[i].Member;

            if (!EntityLifecycle.CanUse(EntityManager, source)
                || !EntityManager.HasComponent<GridPosition>(source)
                || !EntityManager.HasComponent<BehaviorPresentationNodeView>(source))
            {
                selectedMembers.Dispose();
                return false;
            }

            var cell = EntityManager.GetComponentData<GridPosition>(source).Value;
            origin = first ? cell : math.min(origin, cell);
            selectedMembers.Add(source);
            first = false;
        }

        var cueEntity = TransientEventWriter.Create(EntityManager, new PresentationBodyMotionCue
        {
            SourceBody = body,
            SourceRequest = outcome.RepresentativeRequestEntity,
            SourceRequestId = outcome.RepresentativeRequestId,
            PlanId = default,
            MotionKind = PresentationBodyMotionKind.Rebound,
            Direction = outcome.Direction,
            FromOrigin = origin,
            ToOrigin = origin,
            StartTick = tick,
            EndTick = tick + math.max(1u, config.ReboundDurationTicks)
        });
        EntityManager.AddComponentData(cueEntity, new PresentationCueTag());
        var members = EntityManager.AddBuffer<PresentationBodyMotionMember>(cueEntity);

        for (var i = 0; i < selectedMembers.Length; i++)
        {
            var source = selectedMembers[i];
            var cell = EntityManager.GetComponentData<GridPosition>(source).Value;
            members.Add(new PresentationBodyMotionMember
            {
                SourceEntity = source,
                PresentationEntity = Entity.Null,
                FromCell = cell,
                ToCell = cell
            });
        }

        selectedMembers.Dispose();
        return true;
    }

    private bool TryGetAppliedPlan(
        Entity requestEntity,
        BehaviorConsequencePlanId planId,
        uint tick,
        out BehaviorConsequencePlan appliedPlan)
    {
        appliedPlan = default;
        var plans = EntityManager.GetBuffer<BehaviorConsequencePlan>(requestEntity);

        for (var i = 0; i < plans.Length; i++)
        {
            var plan = plans[i];

            if (plan.CreatedTick == tick
                && plan.Status == BehaviorConsequencePlanStatus.Applied
                && plan.PlanKindId.Value == BehaviorMovementGridPlanStaticIds.GridDisplacementPlan.Value
                && AreSamePlan(plan.PlanId, planId))
            {
                appliedPlan = plan;
                return true;
            }
        }

        return false;
    }

    private bool HasBridgeEmitted(
        Entity entity,
        uint tick,
        BehaviorConsequencePlanId planId,
        Entity sourceBody,
        PresentationBodyMotionKind motionKind)
    {
        if (!EntityManager.HasComponent<BehaviorPresentationBodyMotionBridgeEmitted>(entity))
        {
            return false;
        }

        var emitted = EntityManager.GetComponentData<BehaviorPresentationBodyMotionBridgeEmitted>(entity);
        return emitted.Tick == tick
            && emitted.MotionKind == motionKind
            && emitted.SourceBody == sourceBody
            && AreSamePlan(emitted.PlanId, planId);
    }

    private void SetBridgeEmitted(
        Entity entity,
        uint tick,
        BehaviorConsequencePlanId planId,
        Entity sourceBody,
        PresentationBodyMotionKind motionKind)
    {
        var emitted = new BehaviorPresentationBodyMotionBridgeEmitted
        {
            Tick = tick,
            PlanId = planId,
            SourceBody = sourceBody,
            MotionKind = motionKind
        };

        if (EntityManager.HasComponent<BehaviorPresentationBodyMotionBridgeEmitted>(entity))
        {
            EntityManager.SetComponentData(entity, emitted);
            return;
        }

        EntityManager.AddComponentData(entity, emitted);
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

    private static bool IsReboundStatus(BehaviorMovementSolveOutcomeStatus status)
    {
        return status == BehaviorMovementSolveOutcomeStatus.BlockedByObstacle
            || status == BehaviorMovementSolveOutcomeStatus.BlockedByPushable;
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

    private static bool ContainsDirection(NativeArray<int2> directions, int2 direction)
    {
        for (var i = 0; i < directions.Length; i++)
        {
            if (math.all(directions[i] == direction))
            {
                return true;
            }
        }

        return false;
    }
}

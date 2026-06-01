using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateAfter(typeof(PresentationMaterializationSystem))]
public partial class BehaviorPresentationBodyMotionBridgeSystem : SystemBase
{
    private const string LogPrefix = "[DEBUG-body-motion-bridge]";
    private static readonly bool EnableVerboseLogs = true;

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
        Log("update tick=" + tick
            + " flags=" + tickEvent.Flags
            + " commit=" + ((tickEvent.Flags & TickPipelineFlags.Commit) != 0 ? 1 : 0)
            + " behaviorVm=" + ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) != 0 ? 1 : 0));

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
        Log("commit scan tick=" + tick + " requests=" + requests.Length);

        for (var i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var applied = EntityManager.GetComponentData<BehaviorCommitApplied>(requestEntity);

            Log("commit request[" + i + "] request=" + FormatEntity(requestEntity)
                + " plan=" + FormatPlanId(applied.PlanId)
                + " appliedTick=" + applied.Tick
                + " bridgeAlreadyEmitted=" + (HasBridgeEmitted(requestEntity, tick, applied.PlanId, Entity.Null, PresentationBodyMotionKind.Translate) ? 1 : 0));

            if (applied.Tick != tick
                || HasBridgeEmitted(requestEntity, tick, applied.PlanId, Entity.Null, PresentationBodyMotionKind.Translate))
            {
                continue;
            }

            if (!TryGetAppliedPlan(requestEntity, applied.PlanId, tick, out var plan))
            {
                Log("commit request skipped reason=missing-applied-plan request=" + FormatEntity(requestEntity));
                continue;
            }

            if (!TryCreateTranslateCue(requestEntity, applied.PlanId, plan, config, tick))
            {
                Log("commit request skipped reason=no-translate-cue request=" + FormatEntity(requestEntity)
                    + " plan=" + FormatPlanId(applied.PlanId));
                continue;
            }

            Log("commit request emitted request=" + FormatEntity(requestEntity)
                + " plan=" + FormatPlanId(applied.PlanId));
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
        Log("translate collect request=" + FormatEntity(requestEntity)
            + " plan=" + FormatPlanId(planId)
            + " effects=" + effects.Length);

        for (var i = 0; i < effects.Length; i++)
        {
            var effect = effects[i];

            if (!AreSamePlan(effect.PlanId, planId))
            {
                Log("translate skip effect[" + i + "] reason=plan-mismatch request=" + FormatEntity(requestEntity)
                    + " target=" + FormatEntity(effect.Target)
                    + " effectPlan=" + FormatPlanId(effect.PlanId));
                continue;
            }

            if (!EntityLifecycle.CanUse(EntityManager, effect.Target)
                || !EntityManager.HasComponent<BehaviorPresentationNodeView>(effect.Target))
            {
                Log("translate reject effect[" + i + "] reason=missing-presentation target=" + FormatEntity(effect.Target)
                    + " from=" + FormatInt2(effect.FromCell)
                    + " to=" + FormatInt2(effect.ToCell));
                selectedEffects.Dispose();
                return false;
            }

            Log("translate accept effect[" + i + "] target=" + FormatEntity(effect.Target)
                + " from=" + FormatInt2(effect.FromCell)
                + " to=" + FormatInt2(effect.ToCell)
                + " direction=" + FormatInt2(effect.ToCell - effect.FromCell));
            selectedEffects.Add(effect);

        }

        if (selectedEffects.Length == 0)
        {
            Log("translate collect empty request=" + FormatEntity(requestEntity)
                + " plan=" + FormatPlanId(planId));
            selectedEffects.Dispose();
            return false;
        }

        using var emittedDirections = new NativeList<int2>(Allocator.Temp);
        var emittedAny = false;
        Log("translate split request=" + FormatEntity(requestEntity)
            + " plan=" + FormatPlanId(planId)
            + " selected=" + selectedEffects.Length);

        for (var i = 0; i < selectedEffects.Length; i++)
        {
            var direction = selectedEffects[i].ToCell - selectedEffects[i].FromCell;

            if (ContainsDirection(emittedDirections.AsArray(), direction))
            {
                continue;
            }

            emittedDirections.Add(direction);
            Log("translate direction group request=" + FormatEntity(requestEntity)
                + " plan=" + FormatPlanId(planId)
                + " direction=" + FormatInt2(direction));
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
        var memberCount = 0;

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
                memberCount = 1;
            }
            else
            {
                fromOrigin = math.min(fromOrigin, effect.FromCell);
                toOrigin = math.min(toOrigin, effect.ToCell);
                memberCount++;
            }
        }

        if (first)
        {
            Log("translate direction empty request=" + FormatEntity(requestEntity)
                + " plan=" + FormatPlanId(planId)
                + " direction=" + FormatInt2(direction));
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

        Log("translate cue created cue=" + FormatEntity(cueEntity)
            + " request=" + FormatEntity(requestEntity)
            + " plan=" + FormatPlanId(planId)
            + " direction=" + FormatInt2(direction)
            + " members=" + members.Length
            + " countedMembers=" + memberCount
            + " fromOrigin=" + FormatInt2(fromOrigin)
            + " toOrigin=" + FormatInt2(toOrigin)
            + " startTick=" + startTick
            + " endTick=" + endTick);

        return true;
    }

    private void ProjectBlockedRebound(uint tick, PresentationBodyAnimationTimingConfig config)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorMovementSolveOutcome));
        using var bodies = query.ToEntityArray(Allocator.Temp);
        Log("rebound scan tick=" + tick + " bodies=" + bodies.Length);

        for (var i = 0; i < bodies.Length; i++)
        {
            var body = bodies[i];
            var outcome = EntityManager.GetComponentData<BehaviorMovementSolveOutcome>(body);
            Log("rebound body[" + i + "] body=" + FormatEntity(body)
                + " request=" + FormatEntity(outcome.RepresentativeRequestEntity)
                + " status=" + outcome.Status
                + " direction=" + FormatInt2(outcome.Direction)
                + " tick=" + outcome.Tick);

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
            Log("rebound skip body=" + FormatEntity(body) + " reason=no-body-member-buffer");
            return false;
        }

        var bodyMembers = EntityManager.GetBuffer<BodyMember>(body);
        var selectedMembers = new NativeList<Entity>(Allocator.Temp);

        if (bodyMembers.Length == 0)
        {
            Log("rebound skip body=" + FormatEntity(body) + " reason=empty-body-member-buffer");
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
                Log("rebound reject source=" + FormatEntity(source)
                    + " reason=missing-source-or-presentation");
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

        Log("rebound cue created cue=" + FormatEntity(cueEntity)
            + " body=" + FormatEntity(body)
            + " members=" + members.Length
            + " origin=" + FormatInt2(origin)
            + " direction=" + FormatInt2(outcome.Direction)
            + " startTick=" + tick
            + " endTick=" + (tick + math.max(1u, config.ReboundDurationTicks)));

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

    private static string FormatEntity(Entity entity)
    {
        return entity == Entity.Null ? "Entity.Null" : entity.Index + ":" + entity.Version;
    }

    private static string FormatInt2(int2 value)
    {
        return "(" + value.x + "," + value.y + ")";
    }

    private static string FormatPlanId(BehaviorConsequencePlanId planId)
    {
        return planId.RequestId.RuntimeId.Value + ":" + planId.RequestId.LocalSequence + "/" + planId.LocalSequence;
    }

    private static void Log(string message)
    {
        if (EnableVerboseLogs)
        {
            Debug.Log(LogPrefix + " " + message);
        }
    }
}

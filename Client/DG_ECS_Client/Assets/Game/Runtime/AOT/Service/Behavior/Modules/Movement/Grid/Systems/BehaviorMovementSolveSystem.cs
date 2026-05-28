using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorConsequenceRuleSystemGroup))]
public partial class BehaviorMovementSolveSystem : SystemBase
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
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorMovementReductionGenerated), typeof(BehaviorMovementReduction));
        using var subjectBodies = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < subjectBodies.Length; i++)
        {
            var subjectBody = subjectBodies[i];

            if (!CanSolve(subjectBody, tick))
            {
                continue;
            }

            var reductions = EntityManager.GetBuffer<BehaviorMovementReduction>(subjectBody);

            for (int j = 0; j < reductions.Length; j++)
            {
                var reduction = reductions[j];

                if (reduction.Tick != tick)
                {
                    continue;
                }

                SolveReduction(subjectBody, reduction, tick);
                break;
            }
        }
    }

    private bool CanSolve(Entity subjectBody, uint tick)
    {
        if (!EntityLifecycle.CanUse(EntityManager, subjectBody))
        {
            return false;
        }

        if (!EntityManager.HasComponent<BehaviorMovementSolveOutcomeGenerated>(subjectBody))
        {
            return true;
        }

        return EntityManager.GetComponentData<BehaviorMovementSolveOutcomeGenerated>(subjectBody).Tick != tick;
    }

    private void SolveReduction(Entity subjectBody, BehaviorMovementReduction reduction, uint tick)
    {
        using var members = new NativeList<Entity>(Allocator.Temp);
        using var memberSnapshots = new NativeList<BehaviorMovementSolveMemberSnapshot>(Allocator.Temp);
        using var blockerSnapshots = new NativeList<BehaviorMovementSolveBlockerSnapshot>(Allocator.Temp);
        using var pushableBlockers = new NativeList<BehaviorMovementSolveBlocker>(Allocator.Temp);
        var input = CollectSolveInput(subjectBody, reduction, tick, members, memberSnapshots, blockerSnapshots);
        var decision = BehaviorMovementSolveDecider.Decide(
            input,
            memberSnapshots.AsArray(),
            blockerSnapshots.AsArray(),
            tick,
            pushableBlockers);

        if (decision.Status == BehaviorMovementSolveOutcomeStatus.BlockedByPushable)
        {
            WriteBlockerBuffer(subjectBody, pushableBlockers);
        }

        SetOutcome(subjectBody, reduction, decision.Status, decision.TraceTargetBlocker, tick);

        if (decision.TerminalDetail != BehaviorMovementSolveTerminalDetail.None)
        {
            TerminalSources(
                subjectBody,
                tick,
                ToTerminalResultKind(decision.Status),
                ToTraceReason(decision.Status),
                ToTerminalDetail(decision.TerminalDetail));
        }
    }

    private BehaviorMovementSolveInput CollectSolveInput(
        Entity subjectBody,
        BehaviorMovementReduction reduction,
        uint tick,
        NativeList<Entity> members,
        NativeList<BehaviorMovementSolveMemberSnapshot> memberSnapshots,
        NativeList<BehaviorMovementSolveBlockerSnapshot> blockerSnapshots)
    {
        var input = new BehaviorMovementSolveInput
        {
            SubjectBody = subjectBody,
            Reduction = reduction,
            CanTranslate = 1,
            HasGridSpatialIndex = 1
        };

        if (reduction.Status != BehaviorMovementReductionStatus.Resolved
            || math.all(reduction.Direction == int2.zero)
            || reduction.Strength <= 0)
        {
            return input;
        }

        if (!TryCollectMembers(subjectBody, members))
        {
            return input;
        }

        input.HasResolvedBody = 1;
        var movementQuery = new MovementCapabilityQuery(EntityManager);
        input.CanTranslate = movementQuery.CanTranslate(subjectBody) ? (byte)1 : (byte)0;

        if (input.CanTranslate == 0)
        {
            return input;
        }

        for (int i = 0; i < members.Length; i++)
        {
            var member = members[i];
            var isAvailable = EntityLifecycle.CanUse(EntityManager, member);
            var hasGridPosition = isAvailable && EntityManager.HasComponent<GridPosition>(member);
            var fromCell = hasGridPosition
                ? EntityManager.GetComponentData<GridPosition>(member).Value
                : default;

            memberSnapshots.Add(new BehaviorMovementSolveMemberSnapshot
            {
                Member = member,
                FromCell = fromCell,
                ToCell = fromCell + reduction.Direction,
                IsAvailable = isAvailable ? (byte)1 : (byte)0,
                HasGridPosition = hasGridPosition ? (byte)1 : (byte)0
            });
        }

        if (HasMissingMemberGridPosition(memberSnapshots))
        {
            return input;
        }

        var spatialIndex = World.GetExistingSystemManaged<GridSpatialIndexBuildSystem>();

        if (spatialIndex == null)
        {
            input.HasGridSpatialIndex = 0;
            return input;
        }

        for (int i = 0; i < memberSnapshots.Length; i++)
        {
            var member = memberSnapshots[i];

            if (!TryFindExternalBlockerAt(spatialIndex, member.ToCell, members, out var blocker))
            {
                input.HasGridSpatialIndex = 0;
                return input;
            }

            if (blocker == Entity.Null)
            {
                continue;
            }

            var blockerBody = ResolveBlockerBody(blocker);
            blockerSnapshots.Add(new BehaviorMovementSolveBlockerSnapshot
            {
                Blocker = blocker,
                BlockerBody = blockerBody,
                Cell = member.ToCell,
                CanBePushed = movementQuery.CanBePushed(blocker, blockerBody) ? (byte)1 : (byte)0
            });
        }

        return input;
    }

    private Entity ResolveBlockerBody(Entity blocker)
    {
        if (EntityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(blocker))
        {
            var owner = EntityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(blocker);

            if (owner.Body != Entity.Null && EntityLifecycle.CanUse(EntityManager, owner.Body))
            {
                return owner.Body;
            }
        }

        return blocker;
    }

    private void WriteBlockerBuffer(Entity subjectBody, NativeList<BehaviorMovementSolveBlocker> blockers)
    {
        var buffer = EntityManager.HasBuffer<BehaviorMovementSolveBlocker>(subjectBody)
            ? EntityManager.GetBuffer<BehaviorMovementSolveBlocker>(subjectBody)
            : EntityManager.AddBuffer<BehaviorMovementSolveBlocker>(subjectBody);
        buffer.Clear();

        for (int i = 0; i < blockers.Length; i++)
        {
            buffer.Add(blockers[i]);
        }
    }

    private bool TryCollectMembers(Entity subjectBody, NativeList<Entity> members)
    {
        if (!EntityLifecycle.CanUse(EntityManager, subjectBody)
            || !EntityManager.HasBuffer<BodyMember>(subjectBody))
        {
            return false;
        }

        var bodyMembers = EntityManager.GetBuffer<BodyMember>(subjectBody);

        for (int i = 0; i < bodyMembers.Length; i++)
        {
            AddUnique(members, bodyMembers[i].Member);
        }

        if (members.Length > 0)
        {
            return true;
        }

        return false;
    }

    private bool TryFindExternalBlockerAt(
        GridSpatialIndexBuildSystem spatialIndex,
        int2 cell,
        NativeList<Entity> members,
        out Entity blocker)
    {
        blocker = Entity.Null;

        if (spatialIndex == null)
        {
            return false;
        }

        using var blockers = spatialIndex.GetBlockersAt(cell, Allocator.Temp);

        for (int i = 0; i < blockers.Length; i++)
        {
            var candidate = blockers[i].Entity;

            if (Contains(members, candidate)
                || !EntityLifecycle.CanUse(EntityManager, candidate)
                || !EntityManager.HasComponent<GridPosition>(candidate))
            {
                continue;
            }

            if (math.all(EntityManager.GetComponentData<GridPosition>(candidate).Value == cell))
            {
                blocker = candidate;
                return true;
            }
        }

        return true;
    }

    private static bool HasMissingMemberGridPosition(NativeList<BehaviorMovementSolveMemberSnapshot> members)
    {
        for (int i = 0; i < members.Length; i++)
        {
            if (members[i].IsAvailable == 0 || members[i].HasGridPosition == 0)
            {
                return true;
            }
        }

        return false;
    }

    private void SetOutcome(
        Entity subjectBody,
        BehaviorMovementReduction reduction,
        BehaviorMovementSolveOutcomeStatus status,
        Entity traceTargetBlocker,
        uint tick)
    {
        var outcome = new BehaviorMovementSolveOutcome
        {
            SubjectBody = subjectBody,
            Status = status,
            Direction = reduction.Direction,
            Tick = tick,
            RepresentativeRequestId = reduction.RepresentativeRequestId,
            RepresentativeRequestEntity = reduction.RepresentativeRequestEntity,
            Priority = reduction.Priority,
            StableSortKey = reduction.StableSortKey
        };

        if (EntityManager.HasComponent<BehaviorMovementSolveOutcome>(subjectBody))
        {
            EntityManager.SetComponentData(subjectBody, outcome);
        }
        else
        {
            EntityManager.AddComponentData(subjectBody, outcome);
        }

        if (status != BehaviorMovementSolveOutcomeStatus.BlockedByPushable
            && EntityManager.HasBuffer<BehaviorMovementSolveBlocker>(subjectBody))
        {
            EntityManager.GetBuffer<BehaviorMovementSolveBlocker>(subjectBody).Clear();
        }

        BehaviorTraceWriter.Append(
            EntityManager,
            reduction.RepresentativeRequestEntity,
            tick,
            BehaviorTraceStage.MovementSolve,
            ToTraceKind(status),
            ToTraceReason(status),
            new FixedString64Bytes(status.ToString()),
            traceTargetBlocker,
            reduction.Direction);

        if (EntityManager.HasComponent<BehaviorMovementSolveOutcomeGenerated>(subjectBody))
        {
            EntityManager.SetComponentData(subjectBody, new BehaviorMovementSolveOutcomeGenerated { Tick = tick });
        }
        else
        {
            EntityManager.AddComponentData(subjectBody, new BehaviorMovementSolveOutcomeGenerated { Tick = tick });
        }
    }

    private void TerminalSources(
        Entity subjectBody,
        uint tick,
        BehaviorResultKind resultKind,
        BehaviorRequestTerminalReason reason,
        string detail)
    {
        if (!EntityManager.HasBuffer<BehaviorMovementReductionSource>(subjectBody))
        {
            return;
        }

        var sources = EntityManager.GetBuffer<BehaviorMovementReductionSource>(subjectBody);
        var requests = new NativeList<Entity>(Allocator.Temp);

        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];

            if (source.Tick == tick)
            {
                requests.Add(source.RequestEntity);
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
        string detail)
    {
        BehaviorRequestTerminalWriter.TrySet(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.MovementSolve,
            resultKind == BehaviorResultKind.Blocked ? BehaviorTraceKind.Blocked : BehaviorTraceKind.Failed,
            resultKind,
            reason,
            new FixedString64Bytes(detail));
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

    private static BehaviorTraceKind ToTraceKind(BehaviorMovementSolveOutcomeStatus status)
    {
        switch (status)
        {
            case BehaviorMovementSolveOutcomeStatus.CanMove:
                return BehaviorTraceKind.Resolved;
            case BehaviorMovementSolveOutcomeStatus.BlockedByObstacle:
            case BehaviorMovementSolveOutcomeStatus.BlockedByPushable:
                return BehaviorTraceKind.Blocked;
            case BehaviorMovementSolveOutcomeStatus.Neutralized:
                return BehaviorTraceKind.Neutralized;
            case BehaviorMovementSolveOutcomeStatus.Unresolved:
                return BehaviorTraceKind.Unresolved;
            default:
                return BehaviorTraceKind.Failed;
        }
    }

    private static BehaviorRequestTerminalReason ToTraceReason(BehaviorMovementSolveOutcomeStatus status)
    {
        switch (status)
        {
            case BehaviorMovementSolveOutcomeStatus.BlockedByObstacle:
            case BehaviorMovementSolveOutcomeStatus.BlockedByPushable:
            case BehaviorMovementSolveOutcomeStatus.Neutralized:
                return BehaviorRequestTerminalReason.ConsequenceBlocked;
            case BehaviorMovementSolveOutcomeStatus.Unresolved:
            case BehaviorMovementSolveOutcomeStatus.Invalid:
                return BehaviorRequestTerminalReason.ConsequenceFailed;
            default:
                return BehaviorRequestTerminalReason.None;
        }
    }

    private static BehaviorResultKind ToTerminalResultKind(BehaviorMovementSolveOutcomeStatus status)
    {
        switch (status)
        {
            case BehaviorMovementSolveOutcomeStatus.BlockedByObstacle:
            case BehaviorMovementSolveOutcomeStatus.BlockedByPushable:
            case BehaviorMovementSolveOutcomeStatus.Neutralized:
                return BehaviorResultKind.Blocked;
            default:
                return BehaviorResultKind.Failed;
        }
    }

    private static string ToTerminalDetail(BehaviorMovementSolveTerminalDetail detail)
    {
        switch (detail)
        {
            case BehaviorMovementSolveTerminalDetail.InvalidMovementReduction:
                return "InvalidMovementReduction";
            case BehaviorMovementSolveTerminalDetail.MissingResolvedBody:
                return "MissingResolvedBody";
            case BehaviorMovementSolveTerminalDetail.TranslationLocked:
                return "TranslationLocked";
            case BehaviorMovementSolveTerminalDetail.MissingMemberGridPosition:
                return "MissingMemberGridPosition";
            case BehaviorMovementSolveTerminalDetail.MissingGridSpatialIndex:
                return "MissingGridSpatialIndex";
            case BehaviorMovementSolveTerminalDetail.ExternalGridBlocker:
                return "ExternalGridBlocker";
            default:
                return string.Empty;
        }
    }

    private static void AddUnique(NativeList<Entity> members, Entity member)
    {
        if (!Contains(members, member))
        {
            members.Add(member);
        }
    }

    private static bool Contains(NativeList<Entity> members, Entity member)
    {
        for (int i = 0; i < members.Length; i++)
        {
            if (members[i] == member)
            {
                return true;
            }
        }

        return false;
    }
}

public static class BehaviorMovementSolveDecider
{
    public static BehaviorMovementSolveDecision Decide(
        BehaviorMovementSolveInput input,
        NativeArray<BehaviorMovementSolveMemberSnapshot> members,
        NativeArray<BehaviorMovementSolveBlockerSnapshot> blockers,
        uint tick,
        NativeList<BehaviorMovementSolveBlocker> pushableBlockers)
    {
        pushableBlockers.Clear();
        var reduction = input.Reduction;

        if (reduction.Status == BehaviorMovementReductionStatus.Neutralized)
        {
            return Decision(BehaviorMovementSolveOutcomeStatus.Neutralized);
        }

        if (reduction.Status == BehaviorMovementReductionStatus.Unresolved)
        {
            return Decision(BehaviorMovementSolveOutcomeStatus.Unresolved);
        }

        if (reduction.Status != BehaviorMovementReductionStatus.Resolved
            || math.all(reduction.Direction == int2.zero)
            || reduction.Strength <= 0)
        {
            return Decision(
                BehaviorMovementSolveOutcomeStatus.Invalid,
                BehaviorMovementSolveTerminalDetail.InvalidMovementReduction);
        }

        if (input.HasResolvedBody == 0)
        {
            return Decision(
                BehaviorMovementSolveOutcomeStatus.Invalid,
                BehaviorMovementSolveTerminalDetail.MissingResolvedBody);
        }

        if (input.CanTranslate == 0)
        {
            return Decision(
                BehaviorMovementSolveOutcomeStatus.BlockedByObstacle,
                BehaviorMovementSolveTerminalDetail.TranslationLocked);
        }

        for (int i = 0; i < members.Length; i++)
        {
            if (members[i].IsAvailable == 0 || members[i].HasGridPosition == 0)
            {
                return Decision(
                    BehaviorMovementSolveOutcomeStatus.Invalid,
                    BehaviorMovementSolveTerminalDetail.MissingMemberGridPosition);
            }
        }

        if (input.HasGridSpatialIndex == 0)
        {
            return Decision(
                BehaviorMovementSolveOutcomeStatus.Invalid,
                BehaviorMovementSolveTerminalDetail.MissingGridSpatialIndex);
        }

        for (int i = 0; i < blockers.Length; i++)
        {
            var blocker = blockers[i];

            if (blocker.Blocker == Entity.Null)
            {
                continue;
            }

            if (blocker.CanBePushed == 0)
            {
                return Decision(
                    BehaviorMovementSolveOutcomeStatus.BlockedByObstacle,
                    BehaviorMovementSolveTerminalDetail.ExternalGridBlocker,
                    blocker.Blocker);
            }

            if (ContainsBlockerBody(pushableBlockers, blocker.BlockerBody))
            {
                continue;
            }

            pushableBlockers.Add(new BehaviorMovementSolveBlocker
            {
                Blocker = blocker.Blocker,
                BlockerBody = blocker.BlockerBody,
                Cell = blocker.Cell,
                Tick = tick
            });
        }

        return pushableBlockers.Length > 0
            ? Decision(BehaviorMovementSolveOutcomeStatus.BlockedByPushable, traceTargetBlocker: pushableBlockers[0].Blocker)
            : Decision(BehaviorMovementSolveOutcomeStatus.CanMove);
    }

    private static BehaviorMovementSolveDecision Decision(
        BehaviorMovementSolveOutcomeStatus status,
        BehaviorMovementSolveTerminalDetail terminalDetail = BehaviorMovementSolveTerminalDetail.None,
        Entity traceTargetBlocker = default)
    {
        return new BehaviorMovementSolveDecision
        {
            Status = status,
            TerminalDetail = terminalDetail,
            TraceTargetBlocker = traceTargetBlocker
        };
    }

    private static bool ContainsBlockerBody(NativeList<BehaviorMovementSolveBlocker> blockers, Entity body)
    {
        for (int i = 0; i < blockers.Length; i++)
        {
            if (blockers[i].BlockerBody == body)
            {
                return true;
            }
        }

        return false;
    }
}

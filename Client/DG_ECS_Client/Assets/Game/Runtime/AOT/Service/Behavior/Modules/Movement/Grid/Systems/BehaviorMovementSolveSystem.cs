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
        if (reduction.Status == BehaviorMovementReductionStatus.Neutralized)
        {
            SetOutcome(subjectBody, reduction, BehaviorMovementSolveOutcomeStatus.Neutralized, Entity.Null, tick);
            return;
        }

        if (reduction.Status == BehaviorMovementReductionStatus.Unresolved)
        {
            SetOutcome(subjectBody, reduction, BehaviorMovementSolveOutcomeStatus.Unresolved, Entity.Null, tick);
            return;
        }

        if (reduction.Status != BehaviorMovementReductionStatus.Resolved
            || math.all(reduction.Direction == int2.zero)
            || reduction.Strength <= 0)
        {
            SetOutcome(subjectBody, reduction, BehaviorMovementSolveOutcomeStatus.Invalid, Entity.Null, tick);
            TerminalSources(subjectBody, tick, BehaviorResultKind.Failed, BehaviorRequestTerminalReason.ConsequenceFailed, "InvalidMovementReduction");
            return;
        }

        if (!TryCollectMembers(subjectBody, out var members))
        {
            SetOutcome(subjectBody, reduction, BehaviorMovementSolveOutcomeStatus.Invalid, Entity.Null, tick);
            TerminalSources(subjectBody, tick, BehaviorResultKind.Failed, BehaviorRequestTerminalReason.ConsequenceFailed, "MissingResolvedBody");
            return;
        }

        var movementQuery = new MovementCapabilityQuery(EntityManager);

        if (!movementQuery.CanTranslate(subjectBody))
        {
            members.Dispose();
            SetOutcome(subjectBody, reduction, BehaviorMovementSolveOutcomeStatus.BlockedByObstacle, Entity.Null, tick);
            TerminalSources(subjectBody, tick, BehaviorResultKind.Blocked, BehaviorRequestTerminalReason.ConsequenceBlocked, "TranslationLocked");
            return;
        }

        var fromCells = new NativeList<int2>(Allocator.Temp);
        var toCells = new NativeList<int2>(Allocator.Temp);

        for (int i = 0; i < members.Length; i++)
        {
            var member = members[i];

            if (!EntityLifecycle.CanUse(EntityManager, member)
                || !EntityManager.HasComponent<GridPosition>(member))
            {
                members.Dispose();
                fromCells.Dispose();
                toCells.Dispose();
                SetOutcome(subjectBody, reduction, BehaviorMovementSolveOutcomeStatus.Invalid, Entity.Null, tick);
                TerminalSources(subjectBody, tick, BehaviorResultKind.Failed, BehaviorRequestTerminalReason.ConsequenceFailed, "MissingMemberGridPosition");
                return;
            }

            var fromCell = EntityManager.GetComponentData<GridPosition>(member).Value;
            fromCells.Add(fromCell);
            toCells.Add(fromCell + reduction.Direction);
        }

        var pushableBlockers = new NativeList<BehaviorMovementSolveBlocker>(Allocator.Temp);
        var seenBlockerBodies = new NativeList<Entity>(Allocator.Temp);

        for (int i = 0; i < members.Length; i++)
        {
            if (!TryFindExternalBlockerAt(toCells[i], members, out var blocker))
            {
                members.Dispose();
                fromCells.Dispose();
                toCells.Dispose();
                pushableBlockers.Dispose();
                seenBlockerBodies.Dispose();
                SetOutcome(subjectBody, reduction, BehaviorMovementSolveOutcomeStatus.Invalid, Entity.Null, tick);
                TerminalSources(subjectBody, tick, BehaviorResultKind.Failed, BehaviorRequestTerminalReason.ConsequenceFailed, "MissingGridSpatialIndex");
                return;
            }

            if (blocker == Entity.Null)
            {
                continue;
            }

            var blockerBody = ResolveBlockerBody(blocker);

            if (!movementQuery.CanBePushed(blocker, blockerBody))
            {
                members.Dispose();
                fromCells.Dispose();
                toCells.Dispose();
                pushableBlockers.Dispose();
                seenBlockerBodies.Dispose();
                SetOutcome(subjectBody, reduction, BehaviorMovementSolveOutcomeStatus.BlockedByObstacle, blocker, tick);
                TerminalSources(subjectBody, tick, BehaviorResultKind.Blocked, BehaviorRequestTerminalReason.ConsequenceBlocked, "ExternalGridBlocker");
                return;
            }

            if (Contains(seenBlockerBodies, blockerBody))
            {
                continue;
            }

            seenBlockerBodies.Add(blockerBody);
            pushableBlockers.Add(new BehaviorMovementSolveBlocker
            {
                Blocker = blocker,
                BlockerBody = blockerBody,
                Cell = toCells[i],
                Tick = tick
            });
        }

        if (pushableBlockers.Length > 0)
        {
            SetOutcome(subjectBody, reduction, BehaviorMovementSolveOutcomeStatus.BlockedByPushable, pushableBlockers[0].Blocker, tick);
            WriteBlockerBuffer(subjectBody, pushableBlockers);
        }
        else
        {
            SetOutcome(subjectBody, reduction, BehaviorMovementSolveOutcomeStatus.CanMove, Entity.Null, tick);
        }

        members.Dispose();
        fromCells.Dispose();
        toCells.Dispose();
        pushableBlockers.Dispose();
        seenBlockerBodies.Dispose();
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

    private bool TryCollectMembers(Entity subjectBody, out NativeList<Entity> members)
    {
        members = new NativeList<Entity>(Allocator.Temp);

        if (!EntityLifecycle.CanUse(EntityManager, subjectBody)
            || !EntityManager.HasBuffer<BodyMember>(subjectBody))
        {
            members.Dispose();
            members = default;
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

        members.Dispose();
        members = default;
        return false;
    }

    private bool TryFindExternalBlockerAt(int2 cell, NativeList<Entity> members, out Entity blocker)
    {
        blocker = Entity.Null;
        var spatialIndex = World.GetExistingSystemManaged<GridSpatialIndexBuildSystem>();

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

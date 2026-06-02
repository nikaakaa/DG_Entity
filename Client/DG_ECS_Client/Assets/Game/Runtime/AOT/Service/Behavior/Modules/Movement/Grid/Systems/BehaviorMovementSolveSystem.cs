using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

[UpdateInGroup(typeof(BehaviorConsequenceRuleSystemGroup))]
public partial class BehaviorMovementSolveSystem : SystemBase
{
    private const string LogPrefix = "[DEBUG-move-solve]";
    private static readonly bool EnableVerboseLogs = false;
    private EntityQuery tickQuery;
    private EntityQuery simulationTickQuery;
    private EntityQuery reductionQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        simulationTickQuery = GetEntityQuery(typeof(SimulationTick));
        reductionQuery = GetEntityQuery(typeof(BehaviorMovementReductionGenerated), typeof(BehaviorMovementReduction));
        RequireForUpdate(tickQuery);
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        var tick = ReadSimulationTick();
        using var subjectBodies = reductionQuery.ToEntityArray(Allocator.Temp);
        using var currentReductions = new NativeList<BehaviorMovementSolveReductionSnapshot>(Allocator.Temp);
        using var coMovingClearCache = new NativeList<BehaviorMovementCoMovingClearCacheEntry>(Allocator.Temp);
        CollectCurrentReductions(subjectBodies, tick, currentReductions);

        for (int i = 0; i < subjectBodies.Length; i++)
        {
            var subjectBody = subjectBodies[i];

            if (!CanSolve(subjectBody, tick))
            {
                continue;
            }

            if (!TryFindCurrentReduction(currentReductions.AsArray(), subjectBody, out var reduction))
            {
                ClearStaleReductionState(subjectBody);
                continue;
            }

            SolveReduction(subjectBody, reduction, tick, currentReductions.AsArray(), coMovingClearCache);
        }
    }

    private void CollectCurrentReductions(
        NativeArray<Entity> subjectBodies,
        uint tick,
        NativeList<BehaviorMovementSolveReductionSnapshot> reductions)
    {
        for (int i = 0; i < subjectBodies.Length; i++)
        {
            var subjectBody = subjectBodies[i];

            if (!EntityLifecycle.CanUse(EntityManager, subjectBody)
                || !EntityManager.HasBuffer<BehaviorMovementReduction>(subjectBody))
            {
                continue;
            }

            var buffer = EntityManager.GetBuffer<BehaviorMovementReduction>(subjectBody);

            for (int j = 0; j < buffer.Length; j++)
            {
                if (buffer[j].Tick != tick)
                {
                    continue;
                }

                reductions.Add(new BehaviorMovementSolveReductionSnapshot
                {
                    SubjectBody = subjectBody,
                    Reduction = buffer[j]
                });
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

    private void ClearStaleReductionState(Entity subjectBody)
    {
        if (!EntityLifecycle.CanUse(EntityManager, subjectBody))
        {
            return;
        }

        if (EntityManager.HasBuffer<BehaviorMovementReduction>(subjectBody))
        {
            EntityManager.RemoveComponent(subjectBody, ComponentType.ReadWrite<BehaviorMovementReduction>());
        }

        if (EntityManager.HasBuffer<BehaviorMovementReductionSource>(subjectBody))
        {
            EntityManager.RemoveComponent(subjectBody, ComponentType.ReadWrite<BehaviorMovementReductionSource>());
        }
    }

    private void SolveReduction(
        Entity subjectBody,
        BehaviorMovementReduction reduction,
        uint tick,
        NativeArray<BehaviorMovementSolveReductionSnapshot> currentReductions,
        NativeList<BehaviorMovementCoMovingClearCacheEntry> coMovingClearCache)
    {
        using var members = new NativeList<Entity>(Allocator.Temp);
        using var memberSnapshots = new NativeList<BehaviorMovementSolveMemberSnapshot>(Allocator.TempJob);
        using var blockerSnapshots = new NativeList<BehaviorMovementSolveBlockerSnapshot>(Allocator.TempJob);
        using var pushableBlockers = new NativeList<BehaviorMovementSolveBlocker>(Allocator.TempJob);
        var input = CollectSolveInput(subjectBody, reduction, tick, members, memberSnapshots, blockerSnapshots, currentReductions, coMovingClearCache);
        Log("collect tick=" + tick
            + " body=" + FormatEntity(subjectBody)
            + " request=" + FormatEntity(reduction.RepresentativeRequestEntity)
            + " direction=" + FormatInt2(reduction.Direction)
            + " status=" + reduction.Status
            + " members=" + memberSnapshots.Length
            + " blockers=" + blockerSnapshots.Length
            + " hasBody=" + input.HasResolvedBody
            + " canTranslate=" + input.CanTranslate
            + " hasIndex=" + input.HasGridSpatialIndex);

        var decision = BehaviorMovementSolveDecider.Decide(
            input,
            memberSnapshots.AsArray(),
            blockerSnapshots.AsArray(),
            tick,
            pushableBlockers);
        Log("decision tick=" + tick
            + " body=" + FormatEntity(subjectBody)
            + " request=" + FormatEntity(reduction.RepresentativeRequestEntity)
            + " direction=" + FormatInt2(reduction.Direction)
            + " status=" + decision.Status
            + " terminal=" + decision.TerminalDetail
            + " traceBlocker=" + FormatEntity(decision.TraceTargetBlocker)
            + " pushableCount=" + pushableBlockers.Length);

        if (decision.Status == BehaviorMovementSolveOutcomeStatus.BlockedByPushable)
        {
            WriteBlockerBuffer(subjectBody, pushableBlockers);
        }

        SetOutcome(subjectBody, reduction, decision.Status, decision.TraceTargetBlocker, tick);

        if (decision.TerminalDetail != BehaviorMovementSolveTerminalDetail.None)
        {
            if (ShouldTerminalSources(subjectBody, decision, tick))
            {
                TerminalSources(
                    subjectBody,
                    tick,
                    ToTerminalResultClassId(decision.Status),
                    ToTraceReason(decision.Status),
                    ToTerminalDetail(decision.TerminalDetail));
            }
        }
    }

    private bool ShouldTerminalSources(
        Entity subjectBody,
        BehaviorMovementSolveDecision decision,
        uint tick)
    {
        if (decision.Status != BehaviorMovementSolveOutcomeStatus.BlockedByObstacle
            || decision.TerminalDetail != BehaviorMovementSolveTerminalDetail.ExternalGridBlocker)
        {
            return true;
        }

        if (!EntityManager.HasBuffer<BehaviorMovementReductionSource>(subjectBody))
        {
            return true;
        }

        var sources = EntityManager.GetBuffer<BehaviorMovementReductionSource>(subjectBody);
        var hasForcedAdjacencySource = false;
        var hasNonForcedAdjacencySource = false;

        for (int i = 0; i < sources.Length; i++)
        {
            if (sources[i].Tick != tick)
            {
                continue;
            }

            if (sources[i].SourceKind == BehaviorMovementContributionSourceKind.ForcedAdjacencyConstraint)
            {
                hasForcedAdjacencySource = true;
            }
            else
            {
                hasNonForcedAdjacencySource = true;
            }
        }

        if (hasForcedAdjacencySource && !hasNonForcedAdjacencySource)
        {
            Log("skip terminal for forced-adjacency-dependent blocked body=" + FormatEntity(subjectBody)
                + " blocker=" + FormatEntity(decision.TraceTargetBlocker));
            return false;
        }

        return true;
    }

    private BehaviorMovementSolveInput CollectSolveInput(
        Entity subjectBody,
        BehaviorMovementReduction reduction,
        uint tick,
        NativeList<Entity> members,
        NativeList<BehaviorMovementSolveMemberSnapshot> memberSnapshots,
        NativeList<BehaviorMovementSolveBlockerSnapshot> blockerSnapshots,
        NativeArray<BehaviorMovementSolveReductionSnapshot> currentReductions,
        NativeList<BehaviorMovementCoMovingClearCacheEntry> coMovingClearCache)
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
            Log("collect skipped invalid reduction body=" + FormatEntity(subjectBody)
                + " request=" + FormatEntity(reduction.RepresentativeRequestEntity)
                + " status=" + reduction.Status
                + " direction=" + FormatInt2(reduction.Direction)
                + " strength=" + reduction.Strength);
            return input;
        }

        if (!TryCollectMembers(subjectBody, members))
        {
            Log("collect missing body members body=" + FormatEntity(subjectBody));
            return input;
        }

        input.HasResolvedBody = 1;
        var movementQuery = new MovementCapabilityQuery(EntityManager);
        input.CanTranslate = movementQuery.CanTranslate(subjectBody) ? (byte)1 : (byte)0;

        if (input.CanTranslate == 0)
        {
            Log("collect translation locked body=" + FormatEntity(subjectBody));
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
            Log("member body=" + FormatEntity(subjectBody)
                + " member=" + FormatEntity(member)
                + " from=" + FormatInt2(fromCell)
                + " to=" + FormatInt2(fromCell + reduction.Direction)
                + " available=" + (isAvailable ? 1 : 0)
                + " hasGrid=" + (hasGridPosition ? 1 : 0));
        }

        if (HasMissingMemberGridPosition(memberSnapshots))
        {
            Log("collect missing member grid body=" + FormatEntity(subjectBody));
            return input;
        }

        var spatialIndex = World.GetExistingSystemManaged<GridSpatialIndexBuildSystem>();

        if (spatialIndex == null)
        {
            input.HasGridSpatialIndex = 0;
            Log("collect missing spatial index body=" + FormatEntity(subjectBody));
            return input;
        }

        for (int i = 0; i < memberSnapshots.Length; i++)
        {
            var member = memberSnapshots[i];
            Log("check target body=" + FormatEntity(subjectBody)
                + " member=" + FormatEntity(member.Member)
                + " cell=" + FormatInt2(member.ToCell));

            if (!TryFindExternalBlockerAt(spatialIndex, member.ToCell, members, reduction, tick, currentReductions, coMovingClearCache, out var blocker))
            {
                input.HasGridSpatialIndex = 0;
                Log("check target missing spatial query body=" + FormatEntity(subjectBody)
                    + " cell=" + FormatInt2(member.ToCell));
                return input;
            }

            if (blocker == Entity.Null)
            {
                Log("target clear body=" + FormatEntity(subjectBody)
                    + " member=" + FormatEntity(member.Member)
                    + " cell=" + FormatInt2(member.ToCell));
                continue;
            }

            var blockerBody = ResolveBlockerBody(blocker);
            var canBePushed = movementQuery.CanBePushed(blocker, blockerBody) ? (byte)1 : (byte)0;
            Log("target blocker body=" + FormatEntity(subjectBody)
                + " member=" + FormatEntity(member.Member)
                + " cell=" + FormatInt2(member.ToCell)
                + " blocker=" + FormatEntity(blocker)
                + " blockerBody=" + FormatEntity(blockerBody)
                + " canPush=" + canBePushed);
            blockerSnapshots.Add(new BehaviorMovementSolveBlockerSnapshot
            {
                Blocker = blocker,
                BlockerBody = blockerBody,
                Cell = member.ToCell,
                CanBePushed = canBePushed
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
        Log("write pushable blockers body=" + FormatEntity(subjectBody)
            + " count=" + blockers.Length);

        for (int i = 0; i < blockers.Length; i++)
        {
            Log("pushable blocker[" + i + "] body=" + FormatEntity(subjectBody)
                + " blocker=" + FormatEntity(blockers[i].Blocker)
                + " blockerBody=" + FormatEntity(blockers[i].BlockerBody)
                + " cell=" + FormatInt2(blockers[i].Cell)
                + " tick=" + blockers[i].Tick);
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
        BehaviorMovementReduction activeReduction,
        uint tick,
        NativeArray<BehaviorMovementSolveReductionSnapshot> currentReductions,
        NativeList<BehaviorMovementCoMovingClearCacheEntry> coMovingClearCache,
        out Entity blocker)
    {
        blocker = Entity.Null;

        if (spatialIndex == null)
        {
            Log("spatial blocker query missing index cell=" + FormatInt2(cell)
                + " activeBody=" + FormatEntity(activeReduction.SubjectBody));
            return false;
        }

        if (!spatialIndex.HasAnyBlocker(cell))
        {
            return true;
        }

        using var blockers = spatialIndex.GetBlockersAt(cell, Allocator.Temp);
        Log("spatial blocker query cell=" + FormatInt2(cell)
            + " activeBody=" + FormatEntity(activeReduction.SubjectBody)
            + " candidates=" + blockers.Length);

        for (int i = 0; i < blockers.Length; i++)
        {
            var candidate = blockers[i].Entity;

            if (Contains(members, candidate)
                || !EntityLifecycle.CanUse(EntityManager, candidate)
                || !EntityManager.HasComponent<GridPosition>(candidate))
            {
                Log("spatial candidate skipped cell=" + FormatInt2(cell)
                    + " candidate=" + FormatEntity(candidate));
                continue;
            }

            if (math.all(EntityManager.GetComponentData<GridPosition>(candidate).Value == cell))
            {
                var blockerBody = ResolveBlockerBody(candidate);
                using var visitedBodies = new NativeList<Entity>(Allocator.Temp);
                Log("spatial candidate occupies cell=" + FormatInt2(cell)
                    + " candidate=" + FormatEntity(candidate)
                    + " blockerBody=" + FormatEntity(blockerBody));

                if (IsVacatedByCoMovingBody(spatialIndex, candidate, blockerBody, activeReduction, cell, tick, visitedBodies, currentReductions, coMovingClearCache))
                {
                    Log("spatial candidate vacated by co-moving body candidate=" + FormatEntity(candidate)
                        + " blockerBody=" + FormatEntity(blockerBody)
                        + " cell=" + FormatInt2(cell));
                    continue;
                }

                Log("spatial candidate blocks candidate=" + FormatEntity(candidate)
                    + " blockerBody=" + FormatEntity(blockerBody)
                    + " cell=" + FormatInt2(cell));
                blocker = candidate;
                return true;
            }
        }

        return true;
    }

    private bool IsVacatedByCoMovingBody(
        GridSpatialIndexBuildSystem spatialIndex,
        Entity blocker,
        Entity blockerBody,
        BehaviorMovementReduction activeReduction,
        int2 targetCell,
        uint tick,
        NativeList<Entity> visitedBodies,
        NativeArray<BehaviorMovementSolveReductionSnapshot> currentReductions,
        NativeList<BehaviorMovementCoMovingClearCacheEntry> coMovingClearCache)
    {
        if (blockerBody == Entity.Null
            || blockerBody == activeReduction.SubjectBody
            || !EntityLifecycle.CanUse(EntityManager, blockerBody)
            || Contains(visitedBodies, blockerBody))
        {
            if (blockerBody != Entity.Null
                && blockerBody != activeReduction.SubjectBody
                && EntityLifecycle.CanUse(EntityManager, blockerBody)
                && Contains(visitedBodies, blockerBody)
                && TryGetCoMovingReduction(blockerBody, activeReduction, currentReductions, out var cycleReduction)
                && !BodyWillOccupyCellAfterMove(blockerBody, cycleReduction.Direction, targetCell)
                && CountMovingBodiesTargetingCell(currentReductions, targetCell) == 1)
            {
                Log("co-moving cycle assumes vacated blocker=" + FormatEntity(blocker)
                    + " blockerBody=" + FormatEntity(blockerBody)
                    + " direction=" + FormatInt2(cycleReduction.Direction)
                    + " target=" + FormatInt2(targetCell));
                return true;
            }

            Log("co-moving reject basic blocker=" + FormatEntity(blocker)
                + " blockerBody=" + FormatEntity(blockerBody)
                + " activeBody=" + FormatEntity(activeReduction.SubjectBody)
                + " target=" + FormatInt2(targetCell));
            return false;
        }

        if (!TryGetCoMovingReduction(blockerBody, activeReduction, currentReductions, out var blockerReduction))
        {
            Log("co-moving reject no matching reduction blocker=" + FormatEntity(blocker)
                + " blockerBody=" + FormatEntity(blockerBody)
                + " activeRequest=" + FormatEntity(activeReduction.RepresentativeRequestEntity)
                + " target=" + FormatInt2(targetCell));
            return false;
        }

        if (BodyWillOccupyCellAfterMove(blockerBody, blockerReduction.Direction, targetCell))
        {
            Log("co-moving reject still occupies target blocker=" + FormatEntity(blocker)
                + " blockerBody=" + FormatEntity(blockerBody)
                + " direction=" + FormatInt2(blockerReduction.Direction)
                + " target=" + FormatInt2(targetCell));
            return false;
        }

        if (TryGetCachedCoMovingClear(coMovingClearCache.AsArray(), blockerBody, blockerReduction, out var cachedClear))
        {
            return cachedClear;
        }

        visitedBodies.Add(blockerBody);
        var clear = BodyDestinationsAreClear(spatialIndex, blockerBody, blockerReduction, tick, visitedBodies, currentReductions, coMovingClearCache);
        coMovingClearCache.Add(new BehaviorMovementCoMovingClearCacheEntry
        {
            Body = blockerBody,
            RequestId = blockerReduction.RepresentativeRequestId,
            Direction = blockerReduction.Direction,
            Clear = clear ? (byte)1 : (byte)0
        });
        Log("co-moving chain " + (clear ? "clear" : "blocked")
            + " blocker=" + FormatEntity(blocker)
            + " blockerBody=" + FormatEntity(blockerBody)
            + " direction=" + FormatInt2(blockerReduction.Direction)
            + " target=" + FormatInt2(targetCell));
        return clear;
    }

    private int CountMovingBodiesTargetingCell(
        NativeArray<BehaviorMovementSolveReductionSnapshot> currentReductions,
        int2 cell)
    {
        var count = 0;

        for (int i = 0; i < currentReductions.Length; i++)
        {
            var reduction = currentReductions[i].Reduction;

            if (reduction.Status != BehaviorMovementReductionStatus.Resolved
                || math.all(reduction.Direction == int2.zero)
                || !EntityLifecycle.CanUse(EntityManager, currentReductions[i].SubjectBody))
            {
                continue;
            }

            if (BodyWillOccupyCellAfterMove(currentReductions[i].SubjectBody, reduction.Direction, cell))
            {
                count++;
            }
        }

        return count;
    }

    private bool TryGetCoMovingReduction(
        Entity blockerBody,
        BehaviorMovementReduction activeReduction,
        NativeArray<BehaviorMovementSolveReductionSnapshot> currentReductions,
        out BehaviorMovementReduction reduction)
    {
        reduction = default;

        for (int i = 0; i < currentReductions.Length; i++)
        {
            var snapshot = currentReductions[i];

            if (snapshot.SubjectBody != blockerBody)
            {
                continue;
            }

            var candidate = snapshot.Reduction;

            if (candidate.Status == BehaviorMovementReductionStatus.Resolved
                && AreSameRequest(candidate.RepresentativeRequestId, activeReduction.RepresentativeRequestId)
                && !math.all(candidate.Direction == int2.zero))
            {
                reduction = candidate;
                Log("co-moving reduction matched blockerBody=" + FormatEntity(blockerBody)
                    + " request=" + FormatEntity(candidate.RepresentativeRequestEntity)
                    + " direction=" + FormatInt2(candidate.Direction));
                return true;
            }
        }

        Log("co-moving reduction not found blockerBody=" + FormatEntity(blockerBody)
            + " activeRequest=" + FormatEntity(activeReduction.RepresentativeRequestEntity));
        return false;
    }

    private bool BodyDestinationsAreClear(
        GridSpatialIndexBuildSystem spatialIndex,
        Entity body,
        BehaviorMovementReduction reduction,
        uint tick,
        NativeList<Entity> visitedBodies,
        NativeArray<BehaviorMovementSolveReductionSnapshot> currentReductions,
        NativeList<BehaviorMovementCoMovingClearCacheEntry> coMovingClearCache)
    {
        if (!EntityManager.HasBuffer<BodyMember>(body))
        {
            return IsDestinationClear(spatialIndex, body, body, reduction, tick, visitedBodies, currentReductions, coMovingClearCache);
        }

        var members = EntityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            var member = members[i].Member;

            if (!IsDestinationClear(spatialIndex, member, body, reduction, tick, visitedBodies, currentReductions, coMovingClearCache))
            {
                Log("co-moving destination blocked body=" + FormatEntity(body)
                    + " member=" + FormatEntity(member)
                    + " direction=" + FormatInt2(reduction.Direction));
                return false;
            }
        }

        return true;
    }

    private bool IsDestinationClear(
        GridSpatialIndexBuildSystem spatialIndex,
        Entity movingMember,
        Entity movingBody,
        BehaviorMovementReduction reduction,
        uint tick,
        NativeList<Entity> visitedBodies,
        NativeArray<BehaviorMovementSolveReductionSnapshot> currentReductions,
        NativeList<BehaviorMovementCoMovingClearCacheEntry> coMovingClearCache)
    {
        if (!EntityLifecycle.CanUse(EntityManager, movingMember)
            || !EntityManager.HasComponent<GridPosition>(movingMember))
        {
            Log("destination clear failed missing member grid member=" + FormatEntity(movingMember)
                + " body=" + FormatEntity(movingBody));
            return false;
        }

        var destination = EntityManager.GetComponentData<GridPosition>(movingMember).Value + reduction.Direction;

        if (!spatialIndex.HasAnyBlocker(destination))
        {
            return true;
        }

        using var blockers = spatialIndex.GetBlockersAt(destination, Allocator.Temp);
        Log("destination query member=" + FormatEntity(movingMember)
            + " body=" + FormatEntity(movingBody)
            + " destination=" + FormatInt2(destination)
            + " candidates=" + blockers.Length);

        for (int i = 0; i < blockers.Length; i++)
        {
            var candidate = blockers[i].Entity;

            if (!EntityLifecycle.CanUse(EntityManager, candidate)
                || !EntityManager.HasComponent<GridPosition>(candidate))
            {
                continue;
            }

            if (!math.all(EntityManager.GetComponentData<GridPosition>(candidate).Value == destination))
            {
                continue;
            }

            var candidateBody = ResolveBlockerBody(candidate);

            if (candidateBody == movingBody)
            {
                continue;
            }

            if (IsVacatedByCoMovingBody(spatialIndex, candidate, candidateBody, reduction, destination, tick, visitedBodies, currentReductions, coMovingClearCache))
            {
                continue;
            }

            if (new MovementCapabilityQuery(EntityManager).CanBePushed(candidate, candidateBody))
            {
                Log("destination defer to pushable blocker member=" + FormatEntity(movingMember)
                    + " body=" + FormatEntity(movingBody)
                    + " destination=" + FormatInt2(destination)
                    + " blocker=" + FormatEntity(candidate)
                    + " blockerBody=" + FormatEntity(candidateBody));
                continue;
            }

            Log("destination blocked member=" + FormatEntity(movingMember)
                + " body=" + FormatEntity(movingBody)
                + " destination=" + FormatInt2(destination)
                + " blocker=" + FormatEntity(candidate)
                + " blockerBody=" + FormatEntity(candidateBody));
            return false;
        }

        return true;
    }

    private bool BodyWillOccupyCellAfterMove(Entity body, int2 direction, int2 cell)
    {
        if (!EntityManager.HasBuffer<BodyMember>(body))
        {
            return EntityLifecycle.CanUse(EntityManager, body)
                && EntityManager.HasComponent<GridPosition>(body)
                && math.all(EntityManager.GetComponentData<GridPosition>(body).Value + direction == cell);
        }

        var members = EntityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            var member = members[i].Member;

            if (EntityLifecycle.CanUse(EntityManager, member)
                && EntityManager.HasComponent<GridPosition>(member)
                && math.all(EntityManager.GetComponentData<GridPosition>(member).Value + direction == cell))
            {
                return true;
            }
        }

        return false;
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
        BehaviorResultClassId ResultClassId,
        BehaviorResultReasonId reason,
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
            TerminalRequest(requests[i], tick, ResultClassId, reason, detail);
        }

        requests.Dispose();
    }

    private void TerminalRequest(
        Entity requestEntity,
        uint tick,
        BehaviorResultClassId ResultClassId,
        BehaviorResultReasonId reason,
        string detail)
    {
        BehaviorRequestTerminalWriter.TrySet(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.MovementSolve,
            ResultClassId == BehaviorResultClasses.Blocked ? BehaviorTraceKind.Blocked : BehaviorTraceKind.Failed,
            ResultClassId,
            reason,
            new FixedString64Bytes(detail));
    }

    private uint ReadSimulationTick()
    {
        if (simulationTickQuery.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(simulationTickQuery.GetSingletonEntity()).Value;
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

    private static BehaviorResultReasonId ToTraceReason(BehaviorMovementSolveOutcomeStatus status)
    {
        switch (status)
        {
            case BehaviorMovementSolveOutcomeStatus.BlockedByObstacle:
            case BehaviorMovementSolveOutcomeStatus.BlockedByPushable:
            case BehaviorMovementSolveOutcomeStatus.Neutralized:
                return BehaviorResultReasons.ConsequenceBlocked;
            case BehaviorMovementSolveOutcomeStatus.Unresolved:
            case BehaviorMovementSolveOutcomeStatus.Invalid:
                return BehaviorResultReasons.ConsequenceFailed;
            default:
                return BehaviorResultReasons.None;
        }
    }

    private static BehaviorResultClassId ToTerminalResultClassId(BehaviorMovementSolveOutcomeStatus status)
    {
        switch (status)
        {
            case BehaviorMovementSolveOutcomeStatus.BlockedByObstacle:
            case BehaviorMovementSolveOutcomeStatus.BlockedByPushable:
            case BehaviorMovementSolveOutcomeStatus.Neutralized:
                return BehaviorResultClasses.Blocked;
            default:
                return BehaviorResultClasses.Failed;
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

    private static bool TryFindCurrentReduction(
        NativeArray<BehaviorMovementSolveReductionSnapshot> reductions,
        Entity body,
        out BehaviorMovementReduction reduction)
    {
        for (int i = 0; i < reductions.Length; i++)
        {
            if (reductions[i].SubjectBody == body)
            {
                reduction = reductions[i].Reduction;
                return true;
            }
        }

        reduction = default;
        return false;
    }

    private static bool TryGetCachedCoMovingClear(
        NativeArray<BehaviorMovementCoMovingClearCacheEntry> cache,
        Entity body,
        BehaviorMovementReduction reduction,
        out bool clear)
    {
        for (int i = 0; i < cache.Length; i++)
        {
            var entry = cache[i];

            if (entry.Body == body
                && AreSameRequest(entry.RequestId, reduction.RepresentativeRequestId)
                && math.all(entry.Direction == reduction.Direction))
            {
                clear = entry.Clear != 0;
                return true;
            }
        }

        clear = false;
        return false;
    }

    private static bool AreSameRequest(BehaviorRequestId left, BehaviorRequestId right)
    {
        return left.RuntimeId.Value == right.RuntimeId.Value
            && left.LocalSequence == right.LocalSequence;
    }

    private static string FormatEntity(Entity entity)
    {
        return entity == Entity.Null ? "Entity.Null" : entity.Index + ":" + entity.Version;
    }

    private static string FormatInt2(int2 value)
    {
        return "(" + value.x + "," + value.y + ")";
    }

    [System.Diagnostics.Conditional("DG_ENTITY_VERBOSE_MOVEMENT_LOGS")]
    private static void Log(string message)
    {
        if (EnableVerboseLogs)
        {
            Debug.Log(LogPrefix + " " + message);
        }
    }
}

public struct BehaviorMovementSolveReductionSnapshot
{
    public Entity SubjectBody;
    public BehaviorMovementReduction Reduction;
}

public struct BehaviorMovementCoMovingClearCacheEntry
{
    public Entity Body;
    public BehaviorRequestId RequestId;
    public int2 Direction;
    public byte Clear;
}

public struct BehaviorMovementSolveJobResult
{
    public BehaviorMovementSolveDecision Decision;
    public int PushableBlockerCount;
}

[BurstCompile]
public struct BehaviorMovementSolveJob : IJob
{
    public BehaviorMovementSolveInput Input;
    [ReadOnly] public NativeArray<BehaviorMovementSolveMemberSnapshot> Members;
    [ReadOnly] public NativeArray<BehaviorMovementSolveBlockerSnapshot> Blockers;
    public uint Tick;
    public NativeArray<BehaviorMovementSolveJobResult> Result;
    public NativeList<BehaviorMovementSolveBlocker> PushableBlockers;

    public void Execute()
    {
        var decision = BehaviorMovementSolveDecider.Decide(
            Input,
            Members,
            Blockers,
            Tick,
            PushableBlockers);

        Result[0] = new BehaviorMovementSolveJobResult
        {
            Decision = decision,
            PushableBlockerCount = PushableBlockers.Length
        };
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

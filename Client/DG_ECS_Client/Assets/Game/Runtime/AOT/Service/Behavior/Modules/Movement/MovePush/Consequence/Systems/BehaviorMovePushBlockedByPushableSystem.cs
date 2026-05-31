using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

[UpdateInGroup(typeof(BehaviorConsequenceDownstreamRequestSystemGroup))]
public partial class BehaviorMovePushBlockedByPushableSystem : SystemBase
{
    private const string LogPrefix = "[DEBUG-move-push]";
    private static readonly bool EnableVerboseLogs = false;
    private EntityQuery tickQuery;
    private EntityQuery simulationTickQuery;
    private EntityQuery solveOutcomeQuery;
    private EntityQuery pushRequestDedupeQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        simulationTickQuery = GetEntityQuery(typeof(SimulationTick));
        solveOutcomeQuery = GetEntityQuery(typeof(BehaviorMovementSolveOutcome));
        pushRequestDedupeQuery = GetEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestDedupeKey));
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
        using var subjectBodies = solveOutcomeQuery.ToEntityArray(Allocator.Temp);
        var pushRequestCandidates = CollectPushRequestDedupeCandidates();
        Log("scan tick=" + tick
            + " solvedBodies=" + subjectBodies.Length
            + " dedupeCandidates=" + pushRequestCandidates.Length);

        for (int i = 0; i < subjectBodies.Length; i++)
        {
            var subjectBody = subjectBodies[i];
            var outcome = EntityManager.GetComponentData<BehaviorMovementSolveOutcome>(subjectBody);

            if (outcome.Tick != tick
                || outcome.Status != BehaviorMovementSolveOutcomeStatus.BlockedByPushable
                || !EntityManager.HasBuffer<BehaviorMovementSolveBlocker>(subjectBody)
                || !EntityManager.HasBuffer<BehaviorMovementReductionSource>(subjectBody))
            {
                Log("skip body=" + FormatEntity(subjectBody)
                    + " outcomeTick=" + outcome.Tick
                    + " status=" + outcome.Status
                    + " hasBlockers=" + (EntityManager.HasBuffer<BehaviorMovementSolveBlocker>(subjectBody) ? 1 : 0)
                    + " hasSources=" + (EntityManager.HasBuffer<BehaviorMovementReductionSource>(subjectBody) ? 1 : 0));
                continue;
            }

            ScheduleForBlockedBody(subjectBody, outcome, tick, ref pushRequestCandidates);
        }

        pushRequestCandidates.Dispose();
    }

    private NativeList<PushRequestDedupeCandidate> CollectPushRequestDedupeCandidates()
    {
        using var requestEntities = pushRequestDedupeQuery.ToEntityArray(Allocator.Temp);
        var candidates = new NativeList<PushRequestDedupeCandidate>(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];
            candidates.Add(new PushRequestDedupeCandidate
            {
                RequestEntity = requestEntity,
                Key = EntityManager.GetComponentData<BehaviorPushRequestDedupeKey>(requestEntity)
            });
        }

        return candidates;
    }

    private void ScheduleForBlockedBody(
        Entity subjectBody,
        BehaviorMovementSolveOutcome outcome,
        uint tick,
        ref NativeList<PushRequestDedupeCandidate> pushRequestCandidates)
    {
        var blockerBuffer = EntityManager.GetBuffer<BehaviorMovementSolveBlocker>(subjectBody);
        var blockers = new NativeList<BehaviorMovementSolveBlocker>(Allocator.Temp);

        for (int i = 0; i < blockerBuffer.Length; i++)
        {
            if (blockerBuffer[i].Tick == tick && blockerBuffer[i].Blocker != Entity.Null)
            {
                blockers.Add(blockerBuffer[i]);
            }
        }

        if (blockers.Length == 0)
        {
            Log("blocked body has no current blockers body=" + FormatEntity(subjectBody)
                + " tick=" + tick);
            blockers.Dispose();
            return;
        }

        var sources = EntityManager.GetBuffer<BehaviorMovementReductionSource>(subjectBody);
        var currentSources = new NativeList<BehaviorMovementReductionSource>(Allocator.Temp);

        for (int j = 0; j < sources.Length; j++)
        {
            if (sources[j].Tick == tick)
            {
                currentSources.Add(sources[j]);
            }
        }
        Log("schedule body=" + FormatEntity(subjectBody)
            + " request=" + FormatEntity(outcome.RepresentativeRequestEntity)
            + " direction=" + FormatInt2(outcome.Direction)
            + " blockers=" + blockers.Length
            + " sources=" + currentSources.Length);

        for (int j = 0; j < currentSources.Length; j++)
        {
            var source = currentSources[j];

            if (!EntityLifecycle.CanUse(EntityManager, source.RequestEntity)
                || EntityManager.HasComponent<BehaviorRequestTerminal>(source.RequestEntity))
            {
                Log("source skipped unavailable source=" + FormatEntity(source.RequestEntity)
                    + " body=" + FormatEntity(subjectBody));
                continue;
            }

            var sourceRequest = EntityManager.GetComponentData<BehaviorRequest>(source.RequestEntity);

            if (!BehaviorMovePushRequestTypes.IsMoveOrPush(sourceRequest.RequestTypeId))
            {
                Log("source skipped not move-push source=" + FormatEntity(source.RequestEntity)
                    + " type=" + sourceRequest.RequestTypeId.Value);
                continue;
            }

            var sourceScheduled = false;

            for (int b = 0; b < blockers.Length; b++)
            {
                var blocker = blockers[b];
                var pushSubject = NormalizePushSubject(blocker.Blocker, blocker.BlockerBody);
                Log("try schedule push source=" + FormatEntity(source.RequestEntity)
                    + " blocker=" + FormatEntity(blocker.Blocker)
                    + " blockerBody=" + FormatEntity(blocker.BlockerBody)
                    + " pushSubject=" + FormatEntity(pushSubject)
                    + " direction=" + FormatInt2(outcome.Direction)
                    + " cell=" + FormatInt2(blocker.Cell));

                if (SchedulePushRequest(
                        source.RequestEntity,
                        sourceRequest,
                        pushSubject,
                        outcome.Direction,
                        tick,
                        outcome.Priority,
                        ref pushRequestCandidates,
                        out var pushRequestEntity))
                {
                    Log("push request scheduled source=" + FormatEntity(source.RequestEntity)
                        + " pushRequest=" + FormatEntity(pushRequestEntity)
                        + " pushSubject=" + FormatEntity(pushSubject)
                        + " direction=" + FormatInt2(outcome.Direction));
                    BehaviorTraceWriter.Append(
                        EntityManager,
                        source.RequestEntity,
                        tick,
                        BehaviorTraceStage.Module,
                        BehaviorTraceKind.ModuleDiagnostic,
                        BehaviorMovePushResultReasons.PushRequestCreated,
                        new FixedString64Bytes("PushRequestCreated"),
                        pushSubject,
                        outcome.Direction,
                        relatedRequestEntity: pushRequestEntity,
                        moduleId: BehaviorMovePushStaticIds.Module,
                        stageId: BehaviorMovePushStaticIds.TraceStage,
                        kindId: BehaviorMovePushStaticIds.PushRequestCreatedTraceKind,
                        label: new FixedString64Bytes("PushRequestCreated"));
                    BehaviorTraceWriter.Append(
                        EntityManager,
                        pushRequestEntity,
                        tick,
                        BehaviorTraceStage.Module,
                        BehaviorTraceKind.ModuleDiagnostic,
                        BehaviorMovePushResultReasons.PushRequestCreated,
                        new FixedString64Bytes("CreatedBySource"),
                        pushSubject,
                        outcome.Direction,
                        relatedRequestEntity: source.RequestEntity,
                        relatedRequestId: sourceRequest.RequestId,
                        moduleId: BehaviorMovePushStaticIds.Module,
                        stageId: BehaviorMovePushStaticIds.TraceStage,
                        kindId: BehaviorMovePushStaticIds.PushRequestCreatedTraceKind,
                        label: new FixedString64Bytes("PushRequestCreated"));
                    sourceScheduled = true;
                }
            }

            if (sourceScheduled)
            {
                Log("complete source after push-created source=" + FormatEntity(source.RequestEntity));
                CompletePushCreated(source.RequestEntity, tick);
            }
        }

        currentSources.Dispose();
        blockers.Dispose();
    }

    private Entity NormalizePushSubject(Entity blocker, Entity blockerBody)
    {
        if (blockerBody == Entity.Null
            || blockerBody == blocker
            || !EntityLifecycle.CanUse(EntityManager, blockerBody)
            || !EntityManager.HasBuffer<BodyMember>(blockerBody))
        {
            return blocker;
        }

        var members = EntityManager.GetBuffer<BodyMember>(blockerBody);
        var representative = Entity.Null;
        var representativeKey = ulong.MaxValue;

        for (int i = 0; i < members.Length; i++)
        {
            var member = members[i].Member;

            if (!EntityLifecycle.CanUse(EntityManager, member))
            {
                continue;
            }

            var key = EntityManager.HasComponent<StableEntityId>(member)
                ? EntityManager.GetComponentData<StableEntityId>(member).Value
                : ulong.MaxValue;

            if (representative == Entity.Null
                || key < representativeKey
                || (key == representativeKey && member.Index < representative.Index))
            {
                representative = member;
                representativeKey = key;
            }
        }

        return representative != Entity.Null ? representative : blocker;
    }

    private bool SchedulePushRequest(
        Entity sourceRequestEntity,
        BehaviorRequest sourceRequest,
        Entity pushSubject,
        int2 direction,
        uint tick,
        int priority,
        ref NativeList<PushRequestDedupeCandidate> pushRequestCandidates,
        out Entity requestEntity)
    {
        var readyTick = tick + 1;
        var sourceKind = BehaviorMovePushRequestTypes.IsPush(sourceRequest.RequestTypeId)
            ? BehaviorMovePushSourceKind.Push
            : BehaviorMovePushSourceKind.Move;
        var stableSortKey = ReadStableSortKey(pushSubject, sourceRequest);
        var dedupeKey = new BehaviorPushRequestDedupeKey
        {
            ReadyTick = readyTick,
            RequestTypeId = BehaviorMovePushRequestTypes.PushRequest,
            PushSubject = pushSubject,
            Direction = direction,
            SourceKind = sourceKind,
            StableSortKey = stableSortKey,
            CreationOrdinal = sourceRequest.RequestId.LocalSequence
        };

        if (TryFindEquivalentPushRequest(dedupeKey, pushRequestCandidates, out var existing))
        {
            requestEntity = existing;
            AddCausalitySample(existing, sourceRequest, sourceRequestEntity, sourceKind, tick);
            Log("dedupe existing push request=" + FormatEntity(existing)
                + " source=" + FormatEntity(sourceRequestEntity)
                + " pushSubject=" + FormatEntity(pushSubject)
                + " direction=" + FormatInt2(direction)
                + " readyTick=" + readyTick
                + " sourceKind=" + sourceKind);
            return true;
        }

        requestEntity = EntityManager.CreateEntity();
        var requestId = CreateDerivedRequestId(sourceRequest, pushSubject, direction, readyTick, sourceKind);
        EntityManager.AddComponentData(requestEntity, new BehaviorRequest
        {
            RequestId = requestId,
            Runtime = Entity.Null,
            Owner = sourceRequest.Owner,
            Anchor = sourceRequest.Anchor,
            Actor = sourceRequest.Actor,
            Target = pushSubject,
            RequestTypeId = BehaviorMovePushRequestTypes.PushRequest,
            CreatedTick = tick,
            Priority = priority
        });
        EntityManager.AddComponentData(requestEntity, new BehaviorRequestReadyTick
        {
            ReadyTick = readyTick
        });
        EntityManager.AddComponentData(requestEntity, new BehaviorPushRequestInput
        {
            Direction = direction,
            SourceRequestId = sourceRequest.RequestId,
            SourceEntity = sourceRequestEntity,
            CausalityTick = tick,
            CausalityId = sourceRequest.RequestId.Value
        });
        EntityManager.AddComponentData(requestEntity, dedupeKey);
        pushRequestCandidates.Add(new PushRequestDedupeCandidate
        {
            RequestEntity = requestEntity,
            Key = dedupeKey
        });
        AddCausalitySample(requestEntity, sourceRequest, sourceRequestEntity, sourceKind, tick);
        Log("created push request=" + FormatEntity(requestEntity)
            + " source=" + FormatEntity(sourceRequestEntity)
            + " pushSubject=" + FormatEntity(pushSubject)
            + " direction=" + FormatInt2(direction)
            + " readyTick=" + readyTick
            + " sourceKind=" + sourceKind
            + " stableSortKey=" + stableSortKey);

        if (EntityLifecycle.CanUse(EntityManager, sourceRequest.Runtime))
        {
            BehaviorTagPolicyCopy.CopyRuntimePolicy(EntityManager, sourceRequest.Runtime, requestEntity);
        }

        return true;
    }

    private bool TryFindEquivalentPushRequest(
        BehaviorPushRequestDedupeKey key,
        NativeList<PushRequestDedupeCandidate> candidates,
        out Entity requestEntity)
    {
        for (int i = 0; i < candidates.Length; i++)
        {
            var candidate = candidates[i];

            if (EntityManager.HasComponent<BehaviorRequestTerminal>(candidate.RequestEntity))
            {
                continue;
            }

            if (IsSameDedupeKey(key, candidate.Key))
            {
                requestEntity = candidate.RequestEntity;
                return true;
            }
        }

        requestEntity = Entity.Null;
        return false;
    }

    private void AddCausalitySample(
        Entity requestEntity,
        BehaviorRequest sourceRequest,
        Entity sourceRequestEntity,
        BehaviorMovePushSourceKind sourceKind,
        uint tick)
    {
        var samples = EntityManager.HasBuffer<BehaviorPushCausalitySample>(requestEntity)
            ? EntityManager.GetBuffer<BehaviorPushCausalitySample>(requestEntity)
            : EntityManager.AddBuffer<BehaviorPushCausalitySample>(requestEntity);
        samples.Add(new BehaviorPushCausalitySample
        {
            SourceRequestId = sourceRequest.RequestId,
            SourceEntity = sourceRequestEntity,
            SourceKind = sourceKind,
            CreatedTick = tick
        });
    }

    private void CompletePushCreated(Entity requestEntity, uint tick)
    {
        Log("mark source succeeded source=" + FormatEntity(requestEntity)
            + " tick=" + tick);
        BehaviorRequestTerminalWriter.TryMark(
            EntityManager,
            requestEntity,
            tick,
            BehaviorResultClasses.Succeeded,
            BehaviorMovePushResultReasons.PushRequestCreated,
            new FixedString64Bytes("PushRequestCreated"));
    }

    private ulong ReadStableSortKey(Entity pushSubject, BehaviorRequest sourceRequest)
    {
        if (pushSubject != Entity.Null && EntityManager.HasComponent<StableEntityId>(pushSubject))
        {
            return EntityManager.GetComponentData<StableEntityId>(pushSubject).Value;
        }

        if (sourceRequest.Actor != Entity.Null && EntityManager.HasComponent<StableEntityId>(sourceRequest.Actor))
        {
            return EntityManager.GetComponentData<StableEntityId>(sourceRequest.Actor).Value;
        }

        if (sourceRequest.Owner != Entity.Null && EntityManager.HasComponent<StableEntityId>(sourceRequest.Owner))
        {
            return EntityManager.GetComponentData<StableEntityId>(sourceRequest.Owner).Value;
        }

        return sourceRequest.RequestId.Value;
    }

    private static BehaviorRequestId CreateDerivedRequestId(
        BehaviorRequest sourceRequest,
        Entity pushSubject,
        int2 direction,
        uint readyTick,
        BehaviorMovePushSourceKind sourceKind)
    {
        var hashInput = new uint4(
            (uint)(sourceRequest.RequestId.RuntimeId.Value & uint.MaxValue),
            (uint)math.max(0, pushSubject.Index),
            (uint)math.max(0, direction.x + 1024),
            (uint)math.max(0, direction.y + 1024));
        var localSequence = math.hash(hashInput);
        localSequence ^= readyTick;
        localSequence ^= ((uint)sourceKind << 28);

        if (localSequence == 0)
        {
            localSequence = 1;
        }

        return new BehaviorRequestId
        {
            RuntimeId = sourceRequest.RequestId.RuntimeId,
            LocalSequence = localSequence
        };
    }

    private static bool IsSameDedupeKey(BehaviorPushRequestDedupeKey left, BehaviorPushRequestDedupeKey right)
    {
        return left.ReadyTick == right.ReadyTick
            && left.RequestTypeId.Value == right.RequestTypeId.Value
            && left.PushSubject == right.PushSubject
            && math.all(left.Direction == right.Direction)
            && left.SourceKind == right.SourceKind;
    }

    private uint ReadSimulationTick()
    {
        if (simulationTickQuery.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(simulationTickQuery.GetSingletonEntity()).Value;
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

    private struct PushRequestDedupeCandidate
    {
        public Entity RequestEntity;
        public BehaviorPushRequestDedupeKey Key;
    }
}

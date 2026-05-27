using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorConsequenceDownstreamRequestSystemGroup))]
public partial class BehaviorMovePushBlockedByPushableSystem : SystemBase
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
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorMovementSolveOutcome));
        using var subjectBodies = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < subjectBodies.Length; i++)
        {
            var outcome = EntityManager.GetComponentData<BehaviorMovementSolveOutcome>(subjectBodies[i]);

            var subjectBody = subjectBodies[i];

            if (outcome.Tick != tick
                || outcome.Status != BehaviorMovementSolveOutcomeStatus.BlockedByPushable
                || outcome.Blocker == Entity.Null
                || !EntityManager.HasBuffer<BehaviorMovementReductionSource>(subjectBody))
            {
                continue;
            }

            var sources = EntityManager.GetBuffer<BehaviorMovementReductionSource>(subjectBody);
            var currentSources = new NativeList<BehaviorMovementReductionSource>(Allocator.Temp);

            for (int j = 0; j < sources.Length; j++)
            {
                var source = sources[j];

                if (source.Tick == tick)
                {
                    currentSources.Add(source);
                }
            }

            for (int j = 0; j < currentSources.Length; j++)
            {
                var source = currentSources[j];

                if (!EntityLifecycle.CanUse(EntityManager, source.RequestEntity)
                    || EntityManager.HasComponent<BehaviorRequestTerminal>(source.RequestEntity))
                {
                    continue;
                }

                var sourceRequest = EntityManager.GetComponentData<BehaviorRequest>(source.RequestEntity);

                if (!BehaviorMovePushRequestTypes.IsMoveOrPush(sourceRequest.RequestTypeId))
                {
                    continue;
                }

                if (SchedulePushRequest(source.RequestEntity, sourceRequest, outcome.Blocker, outcome.Direction, tick, outcome.Priority, out var pushRequestEntity))
                {
                    BehaviorTraceWriter.Append(
                        EntityManager,
                        source.RequestEntity,
                        tick,
                        BehaviorTraceStage.MovePush,
                        BehaviorTraceKind.PushRequestCreated,
                        BehaviorRequestTerminalReason.PushRequestCreated,
                        new FixedString64Bytes("PushRequestCreated"),
                        outcome.Blocker,
                        outcome.Direction,
                        relatedRequestEntity: pushRequestEntity);
                    BehaviorTraceWriter.Append(
                        EntityManager,
                        pushRequestEntity,
                        tick,
                        BehaviorTraceStage.MovePush,
                        BehaviorTraceKind.PushRequestCreated,
                        BehaviorRequestTerminalReason.PushRequestCreated,
                        new FixedString64Bytes("CreatedBySource"),
                        outcome.Blocker,
                        outcome.Direction,
                        relatedRequestEntity: source.RequestEntity,
                        relatedRequestId: sourceRequest.RequestId);
                    CompletePushCreated(source.RequestEntity, tick);
                }
            }

            currentSources.Dispose();
        }
    }

    private bool SchedulePushRequest(
        Entity sourceRequestEntity,
        BehaviorRequest sourceRequest,
        Entity pushSubject,
        int2 direction,
        uint tick,
        int priority,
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

        if (TryFindEquivalentPushRequest(dedupeKey, out var existing))
        {
            requestEntity = existing;
            AddCausalitySample(existing, sourceRequest, sourceRequestEntity, sourceKind, tick);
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
        AddCausalitySample(requestEntity, sourceRequest, sourceRequestEntity, sourceKind, tick);

        if (EntityLifecycle.CanUse(EntityManager, sourceRequest.Runtime))
        {
            BehaviorTagPolicyCopy.CopyRuntimePolicy(EntityManager, sourceRequest.Runtime, requestEntity);
        }

        return true;
    }

    private bool TryFindEquivalentPushRequest(BehaviorPushRequestDedupeKey key, out Entity requestEntity)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestDedupeKey));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var candidate = requestEntities[i];

            if (EntityManager.HasComponent<BehaviorRequestTerminal>(candidate))
            {
                continue;
            }

            var candidateKey = EntityManager.GetComponentData<BehaviorPushRequestDedupeKey>(candidate);

            if (IsSameDedupeKey(key, candidateKey))
            {
                requestEntity = candidate;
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
        if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
        {
            return;
        }

        EntityManager.AddComponentData(requestEntity, new BehaviorRequestTerminal
        {
            ResultKind = BehaviorResultKind.Succeeded,
            Reason = BehaviorRequestTerminalReason.PushRequestCreated,
            Detail = new FixedString64Bytes("PushRequestCreated"),
            ResultEmitted = 0,
            TerminalTick = tick
        });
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
        using var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }
}

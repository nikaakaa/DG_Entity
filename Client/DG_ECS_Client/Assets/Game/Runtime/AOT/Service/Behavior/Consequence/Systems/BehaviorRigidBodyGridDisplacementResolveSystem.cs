using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorConsequenceResolveSystemGroup))]
public partial class BehaviorRigidBodyGridDisplacementResolveSystem : SystemBase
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
        using var requestQuery = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorAcceptedClaimIntent));
        using var requestEntities = requestQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
                || EntityManager.HasComponent<BehaviorConsequencePlanGenerated>(requestEntity)
                || !BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
            {
                continue;
            }

            if (!TryReadDirection(requestEntity, out var direction))
            {
                FailRequest(requestEntity, tick, BehaviorResultKind.Failed, BehaviorRequestTerminalReason.ConsequenceFailed, new FixedString64Bytes("MissingDirection"));
                continue;
            }

            if (!TryCollectMembers(requestEntity, out var members))
            {
                FailRequest(requestEntity, tick, BehaviorResultKind.Failed, BehaviorRequestTerminalReason.ConsequenceFailed, new FixedString64Bytes("MissingResolvedBody"));
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);
            var accepted = EntityManager.GetBuffer<BehaviorAcceptedClaimIntent>(requestEntity);

            if (!TryReadPlanSort(accepted, request.RequestId, out var priority, out var stableSortKey))
            {
                members.Dispose();
                FailRequest(requestEntity, tick, BehaviorResultKind.Failed, BehaviorRequestTerminalReason.ConsequenceFailed, new FixedString64Bytes("MissingAcceptedIntent"));
                continue;
            }

            if (!TryCreatePlan(requestEntity, request, members, direction, priority, stableSortKey, tick))
            {
                members.Dispose();
                continue;
            }

            members.Dispose();
        }
    }

    private bool TryReadDirection(Entity requestEntity, out int2 direction)
    {
        if (EntityManager.HasComponent<BehaviorGridDisplacementInput>(requestEntity))
        {
            direction = EntityManager.GetComponentData<BehaviorGridDisplacementInput>(requestEntity).Direction;
            return math.any(direction != int2.zero);
        }

        direction = default;
        return false;
    }

    private bool TryCollectMembers(Entity requestEntity, out NativeList<Entity> members)
    {
        members = new NativeList<Entity>(Allocator.Temp);

        if (!EntityManager.HasBuffer<BehaviorResolvedBody>(requestEntity)
            || !EntityManager.HasBuffer<BehaviorResolvedMember>(requestEntity))
        {
            members.Dispose();
            members = default;
            return false;
        }

        var bodies = EntityManager.GetBuffer<BehaviorResolvedBody>(requestEntity);
        var resolvedMembers = EntityManager.GetBuffer<BehaviorResolvedMember>(requestEntity);

        for (int i = 0; i < bodies.Length; i++)
        {
            var body = bodies[i].Body;

            if (!EntityLifecycle.CanUse(EntityManager, body)
                || !EntityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(body))
            {
                continue;
            }

            for (int j = 0; j < resolvedMembers.Length; j++)
            {
                if (resolvedMembers[j].Body == body)
                {
                    AddUnique(members, resolvedMembers[j].Member);
                }
            }
        }

        if (members.Length > 0)
        {
            return true;
        }

        members.Dispose();
        members = default;
        return false;
    }

    private bool TryReadPlanSort(
        DynamicBuffer<BehaviorAcceptedClaimIntent> accepted,
        BehaviorRequestId requestId,
        out int priority,
        out ulong stableSortKey)
    {
        priority = 0;
        stableSortKey = 0;
        var found = false;

        for (int i = 0; i < accepted.Length; i++)
        {
            var intent = accepted[i];

            if (!AreSameRequest(intent.RequestId, requestId))
            {
                continue;
            }

            if (!found
                || intent.Priority > priority
                || (intent.Priority == priority && intent.StableSortKey < stableSortKey))
            {
                priority = intent.Priority;
                stableSortKey = intent.StableSortKey;
                found = true;
            }
        }

        return found;
    }

    private bool TryCreatePlan(
        Entity requestEntity,
        BehaviorRequest request,
        NativeList<Entity> members,
        int2 direction,
        int priority,
        ulong stableSortKey,
        uint tick)
    {
        var fromCells = new NativeList<int2>(Allocator.Temp);
        var toCells = new NativeList<int2>(Allocator.Temp);

        for (int i = 0; i < members.Length; i++)
        {
            var member = members[i];

            if (!EntityLifecycle.CanUse(EntityManager, member)
                || !EntityManager.HasComponent<GridPosition>(member))
            {
                fromCells.Dispose();
                toCells.Dispose();
                FailRequest(requestEntity, tick, BehaviorResultKind.Failed, BehaviorRequestTerminalReason.ConsequenceFailed, new FixedString64Bytes("MissingMemberGridPosition"));
                return false;
            }

            var fromCell = EntityManager.GetComponentData<GridPosition>(member).Value;
            fromCells.Add(fromCell);
            toCells.Add(fromCell + direction);
        }

        for (int i = 0; i < members.Length; i++)
        {
            if (!TryHasExternalBlockerAt(toCells[i], members, out var blocked))
            {
                fromCells.Dispose();
                toCells.Dispose();
                FailRequest(requestEntity, tick, BehaviorResultKind.Failed, BehaviorRequestTerminalReason.ConsequenceFailed, new FixedString64Bytes("MissingGridSpatialIndex"));
                return false;
            }

            if (blocked)
            {
                if (BehaviorMovePushRequestTypes.IsMoveOrPush(request.RequestTypeId)
                    && TryFindPushableBlocker(toCells[i], members, out var pushableBlocker))
                {
                    var scheduled = SchedulePushRequest(
                        requestEntity,
                        request,
                        pushableBlocker,
                        direction,
                        tick,
                        priority);
                    fromCells.Dispose();
                    toCells.Dispose();

                    if (scheduled)
                    {
                        CompletePushCreated(requestEntity, tick);
                    }

                    return false;
                }

                fromCells.Dispose();
                toCells.Dispose();
                FailRequest(requestEntity, tick, BehaviorResultKind.Blocked, BehaviorRequestTerminalReason.ConsequenceBlocked, new FixedString64Bytes("ExternalGridBlocker"));
                return false;
            }
        }

        var planId = new BehaviorConsequencePlanId
        {
            RequestId = request.RequestId,
            LocalSequence = 1
        };
        var plans = EnsurePlanBuffer(requestEntity);
        plans.Add(new BehaviorConsequencePlan
        {
            PlanId = planId,
            RequestId = request.RequestId,
            PlanKind = BehaviorConsequencePlanKind.GridDisplacement,
            Status = BehaviorConsequencePlanStatus.Proposed,
            Priority = priority,
            CreatedTick = tick,
            StableSortKey = stableSortKey
        });

        EnsureEffectBuffer(requestEntity);
        EnsureConflictKeyBuffer(requestEntity);
        var effects = EntityManager.GetBuffer<BehaviorGridDisplacementEffect>(requestEntity);
        var conflictKeys = EntityManager.GetBuffer<BehaviorPlanConflictKey>(requestEntity);

        for (int i = 0; i < members.Length; i++)
        {
            effects.Add(new BehaviorGridDisplacementEffect
            {
                PlanId = planId,
                RequestId = request.RequestId,
                Target = members[i],
                FromCell = fromCells[i],
                ToCell = toCells[i]
            });
            AddDisplacementConflictKeys(conflictKeys, planId, request.RequestId, members[i], toCells[i]);
        }

        EntityManager.AddComponentData(requestEntity, new BehaviorConsequencePlanGenerated { Tick = tick });
        fromCells.Dispose();
        toCells.Dispose();
        return true;
    }

    private bool TryHasExternalBlockerAt(int2 cell, NativeList<Entity> members, out bool blocked)
    {
        blocked = false;
        var spatialIndex = World.GetExistingSystemManaged<GridSpatialIndexBuildSystem>();

        if (spatialIndex == null)
        {
            return false;
        }

        using var blockers = spatialIndex.GetBlockersAt(cell, Allocator.Temp);

        for (int i = 0; i < blockers.Length; i++)
        {
            var blocker = blockers[i].Entity;

            if (Contains(members, blocker)
                || !EntityLifecycle.CanUse(EntityManager, blocker))
            {
                continue;
            }

            var position = EntityManager.GetComponentData<GridPosition>(blocker).Value;

            if (math.all(position == cell))
            {
                blocked = true;
                return true;
            }
        }

        return true;
    }

    private bool TryFindPushableBlocker(int2 cell, NativeList<Entity> members, out Entity pushableBlocker)
    {
        pushableBlocker = Entity.Null;
        var spatialIndex = World.GetExistingSystemManaged<GridSpatialIndexBuildSystem>();

        if (spatialIndex == null)
        {
            return false;
        }

        using var blockers = spatialIndex.GetBlockersAt(cell, Allocator.Temp);

        for (int i = 0; i < blockers.Length; i++)
        {
            var blocker = blockers[i].Entity;

            if (Contains(members, blocker)
                || !EntityLifecycle.CanUse(EntityManager, blocker)
                || !EntityManager.HasComponent<PushableTag>(blocker)
                || !EntityManager.HasComponent<GridPosition>(blocker))
            {
                continue;
            }

            var position = EntityManager.GetComponentData<GridPosition>(blocker).Value;

            if (math.all(position == cell))
            {
                pushableBlocker = blocker;
                return true;
            }
        }

        return false;
    }

    private bool SchedulePushRequest(
        Entity sourceRequestEntity,
        BehaviorRequest sourceRequest,
        Entity pushSubject,
        int2 direction,
        uint tick,
        int priority)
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
            AddCausalitySample(existing, sourceRequest, sourceRequestEntity, sourceKind, tick);
            return true;
        }

        var requestEntity = EntityManager.CreateEntity();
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
            Priority = priority,
            Payload = 0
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

    private DynamicBuffer<BehaviorConsequencePlan> EnsurePlanBuffer(Entity requestEntity)
    {
        return EntityManager.HasBuffer<BehaviorConsequencePlan>(requestEntity)
            ? EntityManager.GetBuffer<BehaviorConsequencePlan>(requestEntity)
            : EntityManager.AddBuffer<BehaviorConsequencePlan>(requestEntity);
    }

    private DynamicBuffer<BehaviorGridDisplacementEffect> EnsureEffectBuffer(Entity requestEntity)
    {
        return EntityManager.HasBuffer<BehaviorGridDisplacementEffect>(requestEntity)
            ? EntityManager.GetBuffer<BehaviorGridDisplacementEffect>(requestEntity)
            : EntityManager.AddBuffer<BehaviorGridDisplacementEffect>(requestEntity);
    }

    private DynamicBuffer<BehaviorPlanConflictKey> EnsureConflictKeyBuffer(Entity requestEntity)
    {
        return EntityManager.HasBuffer<BehaviorPlanConflictKey>(requestEntity)
            ? EntityManager.GetBuffer<BehaviorPlanConflictKey>(requestEntity)
            : EntityManager.AddBuffer<BehaviorPlanConflictKey>(requestEntity);
    }

    private static void AddDisplacementConflictKeys(
        DynamicBuffer<BehaviorPlanConflictKey> conflictKeys,
        BehaviorConsequencePlanId planId,
        BehaviorRequestId requestId,
        Entity target,
        int2 toCell)
    {
        conflictKeys.Add(new BehaviorPlanConflictKey
        {
            PlanId = planId,
            RequestId = requestId,
            KeyKind = BehaviorPlanConflictKeyKind.WriteGridPosition,
            TargetEntity = target,
            TargetCell = default
        });
        conflictKeys.Add(new BehaviorPlanConflictKey
        {
            PlanId = planId,
            RequestId = requestId,
            KeyKind = BehaviorPlanConflictKeyKind.OccupyGridCell,
            TargetEntity = Entity.Null,
            TargetCell = toCell
        });
        conflictKeys.Add(new BehaviorPlanConflictKey
        {
            PlanId = planId,
            RequestId = requestId,
            KeyKind = BehaviorPlanConflictKeyKind.MoveTarget,
            TargetEntity = target,
            TargetCell = default
        });
    }

    private void FailRequest(
        Entity requestEntity,
        uint tick,
        BehaviorResultKind resultKind,
        BehaviorRequestTerminalReason reason,
        FixedString64Bytes detail)
    {
        if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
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

    private uint ReadSimulationTick()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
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

    private static bool AreSameRequest(BehaviorRequestId left, BehaviorRequestId right)
    {
        return left.RuntimeId.Value == right.RuntimeId.Value
            && left.LocalSequence == right.LocalSequence;
    }
}

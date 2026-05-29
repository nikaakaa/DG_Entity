using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BehaviorStructuredTraceTests
{
    private static readonly BehaviorRequestTypeId TestRequestType = new BehaviorRequestTypeId { Value = 4101 };

    private World world;
    private EntityManager entityManager;
    private BehaviorRequestResultLifecycleSystem lifecycleSystem;
    private BehaviorClaimArbitrationSystem claimArbitrationSystem;
    private BehaviorMovementContributionReducerSystem reducerSystem;
    private BehaviorMovePushBlockedByPushableSystem blockedByPushableSystem;
    private BehaviorPlanArbitrationSystem planArbitrationSystem;
    private BehaviorGridPositionCommitSystem commitSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorStructuredTraceTests");
        entityManager = world.EntityManager;
        lifecycleSystem = world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>();
        claimArbitrationSystem = world.CreateSystemManaged<BehaviorClaimArbitrationSystem>();
        reducerSystem = world.CreateSystemManaged<BehaviorMovementContributionReducerSystem>();
        blockedByPushableSystem = world.CreateSystemManaged<BehaviorMovePushBlockedByPushableSystem>();
        planArbitrationSystem = world.CreateSystemManaged<BehaviorPlanArbitrationSystem>();
        commitSystem = world.CreateSystemManaged<BehaviorGridPositionCommitSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void TraceWriter_AppendsStructuredRecordAndTruncatesOldestRecord()
    {
        var target = CreateGridTarget(new int2(9, 9));
        var related = CreateRequest(2, target, BehaviorMovePushRequestTypes.PushRequest);
        var request = CreateRequest(1, target, BehaviorMovePushRequestTypes.MoveRequest);
        var planId = new BehaviorConsequencePlanId
        {
            RequestId = CreateRequestId(1),
            LocalSequence = 7
        };

        for (var i = 0; i < BehaviorTraceCapacity.MaxRecords + 1; i++)
        {
            BehaviorTraceWriter.Append(
                entityManager,
                request,
                (uint)i,
                BehaviorTraceStage.Commit,
                BehaviorTraceKind.Applied,
                BehaviorResultReasons.CommitFailed,
                new FixedString64Bytes("detail"),
                target,
                new int2(i, -i),
                planId,
                related);
        }

        var traces = entityManager.GetBuffer<BehaviorTraceRecord>(request);
        var last = traces[traces.Length - 1];

        Assert.That(traces.Length, Is.EqualTo(BehaviorTraceCapacity.MaxRecords));
        Assert.That(traces[0].Tick, Is.EqualTo(1));
        Assert.That(last.Tick, Is.EqualTo((uint)BehaviorTraceCapacity.MaxRecords));
        Assert.That(last.Stage, Is.EqualTo(BehaviorTraceStage.Commit));
        Assert.That(last.Kind, Is.EqualTo(BehaviorTraceKind.Applied));
        Assert.That(last.RequestId.LocalSequence, Is.EqualTo(1));
        Assert.That(last.RelatedRequestId.LocalSequence, Is.EqualTo(2));
        Assert.That(last.TargetEntity, Is.EqualTo(target));
        Assert.That(last.PlanId.LocalSequence, Is.EqualTo(7));
        Assert.That(last.ReasonId, Is.EqualTo(BehaviorResultReasons.CommitFailed));
        Assert.That(math.all(last.Cell == new int2(BehaviorTraceCapacity.MaxRecords, -BehaviorTraceCapacity.MaxRecords)), Is.True);
    }

    [Test]
    public void ResolverFailure_AppendsTraceAndResultStillComesFromLifecycle()
    {
        var request = CreateRequest(3, Entity.Null, TestRequestType);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        BehaviorResolverOutput.SetResolveResult(entityManager, request, BehaviorResolveStatus.MissingTarget);

        Assert.That(HasTrace(request, BehaviorTraceStage.Resolver, BehaviorTraceKind.Failed), Is.True);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));

        lifecycleSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(1));
        Assert.That(HasTrace(request, BehaviorTraceStage.RequestLifecycle, BehaviorTraceKind.ResultEmitted), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultEmitted, Is.EqualTo(1));
    }

    [Test]
    public void ClaimArbitration_AppendsWinnerAndLoserTraceWithoutChangingOutcome()
    {
        var resource = entityManager.CreateEntity();
        var winner = CreateClaimRequest(4, resource, priority: 9);
        var loser = CreateClaimRequest(5, resource, priority: 1);
        SetTick(11, TickPipelineFlags.BehaviorVm);

        claimArbitrationSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorAcceptedClaimIntent>(winner), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(loser).ReasonId, Is.EqualTo(BehaviorResultReasons.ArbitrationFailed));
        Assert.That(HasTrace(winner, BehaviorTraceStage.ClaimArbitration, BehaviorTraceKind.Winner), Is.True);
        Assert.That(HasTrace(loser, BehaviorTraceStage.ClaimArbitration, BehaviorTraceKind.Loser), Is.True);
    }

    [Test]
    public void MovementNeutralized_AppendsTraceWithoutCreatingResult()
    {
        var body = CreateRigidBody();
        var right = CreateRequest(6, Entity.Null, BehaviorMovePushRequestTypes.MoveRequest);
        var left = CreateRequest(7, Entity.Null, BehaviorMovePushRequestTypes.MoveRequest);
        var contributions = entityManager.AddBuffer<BehaviorMovementContribution>(body);
        contributions.Add(CreateContribution(right, body, new int2(1, 0), tick: 12));
        contributions.Add(CreateContribution(left, body, new int2(-1, 0), tick: 12));
        SetTick(12, TickPipelineFlags.BehaviorVm);

        reducerSystem.Update();

        Assert.That(HasTrace(right, BehaviorTraceStage.MovementReducer, BehaviorTraceKind.Neutralized), Is.True);
        Assert.That(HasTrace(left, BehaviorTraceStage.MovementReducer, BehaviorTraceKind.Neutralized), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(right).ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceBlocked));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void PushCreatedTrace_RelatesSourceAndDownstreamRequest()
    {
        var blocker = CreateGridTarget(new int2(1, 0));
        var source = CreateRequest(8, blocker, BehaviorMovePushRequestTypes.MoveRequest);
        var body = CreateRigidBody();
        entityManager.AddComponentData(body, new BehaviorMovementSolveOutcome
        {
            SubjectBody = body,
            Status = BehaviorMovementSolveOutcomeStatus.BlockedByPushable,
            Direction = new int2(1, 0),
            Tick = 13,
            RepresentativeRequestId = CreateRequestId(8),
            RepresentativeRequestEntity = source,
            Priority = 1,
            StableSortKey = 8
        });
        entityManager.AddBuffer<BehaviorMovementSolveBlocker>(body).Add(new BehaviorMovementSolveBlocker
        {
            Blocker = blocker,
            BlockerBody = blocker,
            Cell = new int2(1, 0),
            Tick = 13
        });
        var sources = entityManager.AddBuffer<BehaviorMovementReductionSource>(body);
        sources.Add(new BehaviorMovementReductionSource
        {
            RequestId = CreateRequestId(8),
            RequestEntity = source,
            SubjectBody = body,
            Tick = 13
        });
        SetTick(13, TickPipelineFlags.BehaviorVm);

        blockedByPushableSystem.Update();

        var push = FindPushRequest(blocker, new int2(1, 0));
        Assert.That(push, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(source).ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(
            TraceRelatedEntity(source, BehaviorTraceStage.Module, BehaviorTraceKind.ModuleDiagnostic, BehaviorMovePushStaticIds.PushRequestCreatedTraceKind),
            Is.EqualTo(push));
        Assert.That(
            TraceRelatedEntity(push, BehaviorTraceStage.Module, BehaviorTraceKind.ModuleDiagnostic, BehaviorMovePushStaticIds.PushRequestCreatedTraceKind),
            Is.EqualTo(source));
    }

    [Test]
    public void PlanRejectedTrace_DoesNotWriteGridPosition()
    {
        var firstTarget = CreateGridTarget(new int2(0, 0));
        var secondTarget = CreateGridTarget(new int2(2, 0));
        var first = CreateRequest(9, firstTarget, TestRequestType, priority: 9);
        var second = CreateRequest(10, secondTarget, TestRequestType, priority: 1);
        AddGeneratedPlan(first, CreateRequestId(9), firstTarget, new int2(0, 0), new int2(1, 0), 14, priority: 9);
        AddGeneratedPlan(second, CreateRequestId(10), secondTarget, new int2(2, 0), new int2(1, 0), 14, priority: 1);
        SetTick(14, TickPipelineFlags.BehaviorVm);

        planArbitrationSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(first)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(second)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Rejected));
        Assert.That(HasTrace(first, BehaviorTraceStage.PlanArbitration, BehaviorTraceKind.PlanAccepted), Is.True);
        Assert.That(HasTrace(second, BehaviorTraceStage.PlanArbitration, BehaviorTraceKind.PlanRejected), Is.True);
        Assert.That(entityManager.GetComponentData<GridPosition>(firstTarget).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(secondTarget).Value, Is.EqualTo(new int2(2, 0)));
    }

    [Test]
    public void CommitTrace_RecordsSuccessAndFailureWithoutLifecycleResult()
    {
        var successTarget = CreateGridTarget(new int2(4, 4));
        var failTarget = CreateGridTarget(new int2(6, 6));
        var success = CreateRequest(11, successTarget, TestRequestType);
        var failed = CreateRequest(12, failTarget, TestRequestType);
        AddAcceptedPlan(success, CreateRequestId(11), successTarget, new int2(4, 4), new int2(5, 4), 15);
        AddAcceptedPlan(failed, CreateRequestId(12), failTarget, new int2(7, 7), new int2(8, 8), 15);
        SetTick(15, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(successTarget).Value, Is.EqualTo(new int2(5, 4)));
        Assert.That(entityManager.GetComponentData<GridPosition>(failTarget).Value, Is.EqualTo(new int2(6, 6)));
        Assert.That(HasTrace(success, BehaviorTraceStage.Commit, BehaviorTraceKind.Applied), Is.True);
        Assert.That(HasTrace(failed, BehaviorTraceStage.Commit, BehaviorTraceKind.Failed), Is.True);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void TraceWriter_DoesNotCreateEventsPresentationOrAuthorityFacts()
    {
        var target = entityManager.CreateEntity();
        var request = CreateRequest(13, target, TestRequestType);

        BehaviorTraceWriter.Append(
            entityManager,
            request,
            16,
            BehaviorTraceStage.RuntimeRequest,
            BehaviorTraceKind.RequestCreated,
            targetEntity: target,
            cell: new int2(3, 3));

        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(1));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorPresentationNodeView>(), Is.EqualTo(0));
        Assert.That(Count<PresentationDisplacementCue>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<GridPosition>(target), Is.False);
    }

    [Test]
    public void TraceWriter_DisabledDoesNotCreateTraceBuffer()
    {
        var target = CreateGridTarget(new int2(2, 2));
        var request = CreateRequest(16, target, TestRequestType);
        var settings = entityManager.CreateEntity();
        entityManager.AddComponentData(settings, new BehaviorTraceSettings { Enabled = 0 });

        BehaviorTraceWriter.Append(
            entityManager,
            request,
            19,
            BehaviorTraceStage.Commit,
            BehaviorTraceKind.Applied,
            targetEntity: target);

        Assert.That(entityManager.HasBuffer<BehaviorTraceRecord>(request), Is.False);
    }

    [Test]
    public void TraceDisabled_DoesNotChangeCommitOutcome()
    {
        var target = CreateGridTarget(new int2(12, 12));
        var request = CreateRequest(17, target, TestRequestType);
        var settings = entityManager.CreateEntity();
        entityManager.AddComponentData(settings, new BehaviorTraceSettings { Enabled = 0 });
        AddAcceptedPlan(request, CreateRequestId(17), target, new int2(12, 12), new int2(13, 12), 20);
        SetTick(20, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorTraceRecord>(request), Is.False);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(13, 12)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void RuntimeWorldEditorInspection_DisplaysLatestTraceAndToleratesMissingTrace()
    {
        var target = CreateGridTarget(new int2(0, 1));
        var request = CreateRequest(14, target, BehaviorMovePushRequestTypes.MoveRequest);

        var missing = RuntimeWorldEditorUtility.InspectMovePush(entityManager, target);
        Assert.That(missing.LatestMove.Exists, Is.True);
        Assert.That(missing.LatestMove.TraceCount, Is.EqualTo(0));

        BehaviorTraceWriter.Append(
            entityManager,
            request,
            17,
            BehaviorTraceStage.PlanBuild,
            BehaviorTraceKind.PlanProposed,
            targetEntity: target,
            cell: new int2(0, 2));

        var inspection = RuntimeWorldEditorUtility.InspectMovePush(entityManager, target);
        Assert.That(inspection.LatestMove.TraceCount, Is.EqualTo(1));
        Assert.That(inspection.LatestMove.LatestTrace.Stage, Is.EqualTo(BehaviorTraceStage.PlanBuild));
        Assert.That(inspection.LatestMove.LatestTrace.Kind, Is.EqualTo(BehaviorTraceKind.PlanProposed));
    }

    [Test]
    public void RemovingTraceBuffer_DoesNotChangeCommitOutcome()
    {
        var target = CreateGridTarget(new int2(10, 10));
        var request = CreateRequest(15, target, TestRequestType);
        AddAcceptedPlan(request, CreateRequestId(15), target, new int2(10, 10), new int2(11, 10), 18);
        BehaviorTraceWriter.Append(entityManager, request, 18, BehaviorTraceStage.Commit, BehaviorTraceKind.Applied);
        entityManager.RemoveComponent<BehaviorTraceRecord>(request);
        SetTick(18, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(11, 10)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
    }

    private Entity CreateClaimRequest(uint sequence, Entity resource, int priority)
    {
        var request = CreateRequest(sequence, resource, TestRequestType, priority);
        entityManager.AddComponentData(request, new BehaviorResolveResult
        {
            Status = BehaviorResolveStatus.Succeeded,
            IsTerminal = 0
        });
        entityManager.AddComponentData(request, new BehaviorClaimCandidateGenerated { Tick = 11 });
        var candidates = entityManager.AddBuffer<BehaviorClaimCandidate>(request);
        candidates.Add(new BehaviorClaimCandidate
        {
            RequestId = CreateRequestId(sequence),
            ResourceKind = BehaviorClaimResourceKind.ActionSlot,
            ResourceEntity = resource,
            ResourceCell = int2.zero,
            Priority = priority,
            CreatedTick = 11,
            StableSortKey = sequence
        });
        return request;
    }

    private BehaviorMovementContribution CreateContribution(Entity request, Entity body, int2 direction, uint tick)
    {
        return new BehaviorMovementContribution
        {
            RequestId = entityManager.GetComponentData<BehaviorRequest>(request).RequestId,
            SourceRequestEntity = request,
            SubjectBody = body,
            Direction = direction,
            Strength = 1,
            SourceKind = BehaviorMovementContributionSourceKind.Request,
            Tick = tick,
            Priority = 1,
            StableSortKey = direction.x < 0 ? 2UL : 1UL
        };
    }

    private Entity CreateGridTarget(int2 cell)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new StableEntityId { Value = (ulong)(cell.x + 1000 + cell.y * 100) });
        return entity;
    }

    private Entity CreateRigidBody(params Entity[] members)
    {
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(body, new BodyTag());
        entityManager.AddComponentData(body, new BodyTag<RigidBodyScopeTag>());
        var buffer = entityManager.AddBuffer<BodyMember>(body);

        for (var i = 0; i < members.Length; i++)
        {
            buffer.Add(new BodyMember { Member = members[i] });
        }

        return body;
    }

    private Entity CreateRequest(
        uint sequence,
        Entity target,
        BehaviorRequestTypeId requestTypeId,
        int priority = 1)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = CreateRequestId(sequence),
            Runtime = Entity.Null,
            Owner = Entity.Null,
            Anchor = Entity.Null,
            Actor = target,
            Target = target,
            RequestTypeId = requestTypeId,
            CreatedTick = 1,
            Priority = priority
        });
        return request;
    }

    private void AddGeneratedPlan(
        Entity request,
        BehaviorRequestId requestId,
        Entity target,
        int2 fromCell,
        int2 toCell,
        uint tick,
        int priority)
    {
        var planId = AddPlan(request, requestId, tick, priority, BehaviorConsequencePlanStatus.Proposed);
        AddEffect(request, planId, requestId, target, fromCell, toCell);
        var conflictKeys = entityManager.AddBuffer<BehaviorPlanConflictKey>(request);
        conflictKeys.Add(new BehaviorPlanConflictKey
        {
            PlanId = planId,
            RequestId = requestId,
            KeyKindId = BehaviorMovementGridPlanStaticIds.OccupyGridCellKey,
            FactKindId = BehaviorMovementGridPlanStaticIds.GridPositionFact,
            EffectKindId = BehaviorMovementGridPlanStaticIds.OccupyGridCellEffect,
            TargetEntity = Entity.Null,
            TargetCell = toCell
        });
        entityManager.AddComponentData(request, new BehaviorConsequencePlanGenerated { Tick = tick });
    }

    private void AddAcceptedPlan(
        Entity request,
        BehaviorRequestId requestId,
        Entity target,
        int2 fromCell,
        int2 toCell,
        uint tick)
    {
        var planId = AddPlan(request, requestId, tick, 1, BehaviorConsequencePlanStatus.Accepted);
        AddEffect(request, planId, requestId, target, fromCell, toCell);
        entityManager.AddComponentData(request, new BehaviorConsequencePlanArbitrated { Tick = tick });
    }

    private BehaviorConsequencePlanId AddPlan(
        Entity request,
        BehaviorRequestId requestId,
        uint tick,
        int priority,
        BehaviorConsequencePlanStatus status)
    {
        var planId = new BehaviorConsequencePlanId
        {
            RequestId = requestId,
            LocalSequence = 1
        };
        var plans = entityManager.AddBuffer<BehaviorConsequencePlan>(request);
        plans.Add(new BehaviorConsequencePlan
        {
            PlanId = planId,
            RequestId = requestId,
            PlanKindId = BehaviorMovementGridPlanStaticIds.GridDisplacementPlan,
            Status = status,
            Priority = priority,
            CreatedTick = tick,
            StableSortKey = requestId.LocalSequence
        });
        return planId;
    }

    private void AddEffect(
        Entity request,
        BehaviorConsequencePlanId planId,
        BehaviorRequestId requestId,
        Entity target,
        int2 fromCell,
        int2 toCell)
    {
        var effects = entityManager.AddBuffer<BehaviorGridDisplacementEffect>(request);
        effects.Add(new BehaviorGridDisplacementEffect
        {
            PlanId = planId,
            RequestId = requestId,
            Target = target,
            FromCell = fromCell,
            ToCell = toCell
        });
    }

    private Entity FindPushRequest(Entity target, int2 direction)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestInput));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            var request = entityManager.GetComponentData<BehaviorRequest>(entities[i]);
            var input = entityManager.GetComponentData<BehaviorPushRequestInput>(entities[i]);

            if (request.Target == target && math.all(input.Direction == direction))
            {
                return entities[i];
            }
        }

        return Entity.Null;
    }

    private bool HasTrace(Entity request, BehaviorTraceStage stage, BehaviorTraceKind kind)
    {
        if (!entityManager.HasBuffer<BehaviorTraceRecord>(request))
        {
            return false;
        }

        var traces = entityManager.GetBuffer<BehaviorTraceRecord>(request);

        for (var i = 0; i < traces.Length; i++)
        {
            if (traces[i].Stage == stage && traces[i].Kind == kind)
            {
                return true;
            }
        }

        return false;
    }

    private Entity TraceRelatedEntity(
        Entity request,
        BehaviorTraceStage stage,
        BehaviorTraceKind kind,
        BehaviorTraceKindId kindId = default)
    {
        var traces = entityManager.GetBuffer<BehaviorTraceRecord>(request);

        for (var i = 0; i < traces.Length; i++)
        {
            if (traces[i].Stage == stage
                && traces[i].Kind == kind
                && (kindId.Value == 0 || traces[i].KindId.Value == kindId.Value))
            {
                return traces[i].RelatedRequestEntity;
            }
        }

        return Entity.Null;
    }

    private int Count<T>()
        where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private void SetTick(uint value, TickPipelineFlags flags)
    {
        SetSingleton(new SimulationTick { Value = value });
        SetSingleton(new TickPipelineEvent { Flags = flags, SourceId = 1 });
    }

    private void SetSingleton<T>(T value)
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));

        if (query.IsEmptyIgnoreFilter)
        {
            var entity = entityManager.CreateEntity();
            entityManager.AddComponentData(entity, value);
            return;
        }

        entityManager.SetComponentData(query.GetSingletonEntity(), value);
    }

    private static BehaviorRequestId CreateRequestId(uint sequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 909 },
            LocalSequence = sequence
        };
    }
}


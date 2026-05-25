using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BehaviorCommitTests
{
    private static readonly BehaviorRequestTypeId TestRequestType = new BehaviorRequestTypeId { Value = 61 };

    private World world;
    private EntityManager entityManager;
    private BehaviorGridPositionCommitSystem commitSystem;
    private BehaviorRequestResultLifecycleSystem lifecycleSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorCommitTests");
        entityManager = world.EntityManager;
        commitSystem = world.CreateSystemManaged<BehaviorGridPositionCommitSystem>();
        lifecycleSystem = world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void BehaviorCommit_WritesAcceptedPlanEffectsAtomicallyAndMarksApplied()
    {
        var requestId = CreateRequestId(1);
        var first = CreateGridTarget(new int2(1, 2));
        var second = CreateGridTarget(new int2(2, 2));
        var request = CreateRequest(requestId, first);
        AddAcceptedIntent(request, requestId, first);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, first, new int2(1, 2), new int2(4, 5));
        AddEffect(request, planId, second, new int2(2, 2), new int2(5, 5));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(first).Value, Is.EqualTo(new int2(4, 5)));
        Assert.That(entityManager.GetComponentData<GridPosition>(second).Value, Is.EqualTo(new int2(5, 5)));
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(request), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorCommitApplied>(request).EffectCount, Is.EqualTo(2));
        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(request)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Applied));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultKind, Is.EqualTo(BehaviorResultKind.Succeeded));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorCommit_SuccessUsesLifecycleAndDoesNotResumeRuntimeDirectly()
    {
        var requestId = CreateRequestId(2);
        var target = CreateGridTarget(new int2(0, 0));
        var runtime = CreateWaitingRuntime(requestId);
        var request = CreateRequest(requestId, target, runtime);
        AddAcceptedIntent(request, requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(0, 0), new int2(1, 0));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(runtime).State, Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));

        SetTick(10, TickPipelineFlags.BehaviorVm);
        lifecycleSystem.Update();

        var result = GetSingleBehaviorResult();
        Assert.That(result.RequestId.LocalSequence, Is.EqualTo(requestId.LocalSequence));
        Assert.That(result.Kind, Is.EqualTo(BehaviorResultKind.Succeeded));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultEmitted, Is.EqualTo((byte)1));
        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(runtime).State, Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
    }

    [Test]
    public void BehaviorCommit_MissingCommitFlagKeepsPlanAndFactsUnchanged()
    {
        var requestId = CreateRequestId(3);
        var target = CreateGridTarget(new int2(3, 3));
        var request = CreateRequest(requestId, target);
        AddAcceptedIntent(request, requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(3, 3), new int2(9, 9));
        SetTick(10, TickPipelineFlags.BehaviorVm);

        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(3, 3)));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(request)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
    }

    [Test]
    public void BehaviorCommit_DoesNotRequireBehaviorVmFlag()
    {
        var requestId = CreateRequestId(4);
        var target = CreateGridTarget(new int2(2, 2));
        var request = CreateRequest(requestId, target);
        AddAcceptedIntent(request, requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(2, 2), new int2(2, 3));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(2, 3)));
    }

    [Test]
    public void BehaviorCommit_AcceptedIntentWithoutPlanDoesNotInferFacts()
    {
        var requestId = CreateRequestId(5);
        var target = CreateGridTarget(new int2(5, 5));
        var request = CreateRequest(requestId, target);
        AddAcceptedIntent(request, requestId, target);
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(5, 5)));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorCommit_ProposedPlanDoesNotCommit()
    {
        var requestId = CreateRequestId(6);
        var target = CreateGridTarget(new int2(6, 6));
        var request = CreateRequest(requestId, target);
        AddAcceptedIntent(request, requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Proposed, planTick: 10);
        AddEffect(request, planId, target, new int2(6, 6), new int2(6, 7));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(6, 6)));
    }

    [Test]
    public void BehaviorCommit_MissingAcceptedIntentFailsThroughLifecycle()
    {
        var requestId = CreateRequestId(7);
        var target = CreateGridTarget(new int2(7, 7));
        var request = CreateRequest(requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(7, 7), new int2(7, 8));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(7, 7)));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));

        SetTick(10, TickPipelineFlags.BehaviorVm);
        lifecycleSystem.Update();

        var result = GetSingleBehaviorResult();
        Assert.That(result.Kind, Is.EqualTo(BehaviorResultKind.Failed));
        Assert.That(result.Reason.ToString(), Is.EqualTo("CommitFailed"));
    }

    [Test]
    public void BehaviorCommit_TargetPendingDestroyFailsWithoutWritingFacts()
    {
        var requestId = CreateRequestId(8);
        var target = CreateGridTarget(new int2(8, 8));
        var request = CreateRequest(requestId, target);
        entityManager.AddComponentData(target, new PendingDestroy
        {
            Reason = new FixedString64Bytes("Test"),
            RequestedTick = 9
        });
        AddAcceptedIntent(request, requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(8, 8), new int2(8, 9));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(8, 8)));
    }

    [Test]
    public void BehaviorCommit_MissingGridPositionFailsWithoutWritingFacts()
    {
        var requestId = CreateRequestId(9);
        var target = entityManager.CreateEntity();
        var request = CreateRequest(requestId, target);
        AddAcceptedIntent(request, requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(9, 9), new int2(9, 10));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);
        Assert.That(entityManager.HasComponent<GridPosition>(target), Is.False);
    }

    [Test]
    public void BehaviorCommit_SourceCellMismatchFailsWithoutWritingFacts()
    {
        var requestId = CreateRequestId(10);
        var target = CreateGridTarget(new int2(10, 10));
        var request = CreateRequest(requestId, target);
        AddAcceptedIntent(request, requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(0, 0), new int2(10, 11));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(10, 10)));
    }

    [Test]
    public void BehaviorCommit_PlanTickMismatchFailsWithoutWritingFacts()
    {
        var requestId = CreateRequestId(11);
        var target = CreateGridTarget(new int2(11, 11));
        var request = CreateRequest(requestId, target);
        AddAcceptedIntent(request, requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 9);
        AddEffect(request, planId, target, new int2(11, 11), new int2(11, 12));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(11, 11)));
    }

    [Test]
    public void BehaviorCommit_TerminalRequestIsNotOverwritten()
    {
        var requestId = CreateRequestId(12);
        var target = CreateGridTarget(new int2(12, 12));
        var request = CreateRequest(requestId, target);
        AddAcceptedIntent(request, requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(12, 12), new int2(12, 13));
        entityManager.AddComponentData(request, new BehaviorRequestTerminal
        {
            ResultKind = BehaviorResultKind.Rejected,
            Reason = BehaviorRequestTerminalReason.ResolverFailed,
            Detail = new FixedString64Bytes("AlreadyTerminal"),
            ResultEmitted = 0,
            TerminalTick = 8
        });
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultKind, Is.EqualTo(BehaviorResultKind.Rejected));
        Assert.That(terminal.Reason, Is.EqualTo(BehaviorRequestTerminalReason.ResolverFailed));
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(12, 12)));
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(request), Is.False);
    }

    [Test]
    public void BehaviorCommit_SameRequestMultipleAcceptedPlansFailDeterministically()
    {
        var requestId = CreateRequestId(13);
        var target = CreateGridTarget(new int2(13, 13));
        var request = CreateRequest(requestId, target);
        AddAcceptedIntent(request, requestId, target);
        var firstPlanId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10, localSequence: 1);
        var secondPlanId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10, localSequence: 2);
        AddEffect(request, firstPlanId, target, new int2(13, 13), new int2(13, 14));
        AddEffect(request, secondPlanId, target, new int2(13, 13), new int2(13, 15));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(13, 13)));
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(request), Is.False);
    }

    [Test]
    public void BehaviorCommit_MultiEffectPlanWritesNoPartialFactOnFailure()
    {
        var requestId = CreateRequestId(14);
        var first = CreateGridTarget(new int2(14, 14));
        var second = CreateGridTarget(new int2(15, 14));
        var request = CreateRequest(requestId, first);
        AddAcceptedIntent(request, requestId, first);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, first, new int2(14, 14), new int2(14, 15));
        AddEffect(request, planId, second, new int2(0, 0), new int2(15, 15));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);
        Assert.That(entityManager.GetComponentData<GridPosition>(first).Value, Is.EqualTo(new int2(14, 14)));
        Assert.That(entityManager.GetComponentData<GridPosition>(second).Value, Is.EqualTo(new int2(15, 14)));
    }

    [Test]
    public void BehaviorCommit_DoesNotWriteUnrelatedAuthorityFacts()
    {
        var requestId = CreateRequestId(15);
        var target = CreateGridTarget(new int2(15, 15));
        var parent = entityManager.CreateEntity();
        var edge = entityManager.CreateEntity();
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(target, new TreeChild { Parent = parent, NextSibling = Entity.Null });
        entityManager.AddComponentData(edge, new GraphEdge { A = target, B = parent });
        entityManager.AddBuffer<BodyMember>(body).Add(new BodyMember { Member = target });
        entityManager.AddComponentData(body, new BodySourceTag<RigidBodyScopeTag>());
        entityManager.AddComponentData(body, new BodyDirtyTag<RigidBodyScopeTag>());
        entityManager.AddBuffer<BehaviorGrantedTag>(target).Add(new BehaviorGrantedTag { Tag = new BehaviorTagId { Value = 3 } });
        var bodyMemberCount = Count<BodyMember>();
        var request = CreateRequest(requestId, target);
        AddAcceptedIntent(request, requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(15, 15), new int2(15, 16));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(15, 16)));
        Assert.That(entityManager.GetComponentData<TreeChild>(target).Parent, Is.EqualTo(parent));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(target));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).B, Is.EqualTo(parent));
        Assert.That(Count<BodyMember>(), Is.EqualTo(bodyMemberCount));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(body), Is.True);
        Assert.That(entityManager.HasComponent<BodyDirtyTag<RigidBodyScopeTag>>(body), Is.True);
        Assert.That(entityManager.GetBuffer<BehaviorGrantedTag>(target).Length, Is.EqualTo(1));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
    }

    private Entity CreateGridTarget(int2 cell)
    {
        var target = entityManager.CreateEntity();
        entityManager.AddComponentData(target, new GridPosition { Value = cell });
        return target;
    }

    private Entity CreateRequest(BehaviorRequestId requestId, Entity target, Entity runtime = default)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = requestId,
            Runtime = runtime == Entity.Null ? entityManager.CreateEntity() : runtime,
            Owner = Entity.Null,
            Anchor = Entity.Null,
            Actor = Entity.Null,
            Target = target,
            RequestTypeId = TestRequestType,
            CreatedTick = 1,
            Priority = 0,
            Payload = 0
        });
        return request;
    }

    private Entity CreateWaitingRuntime(BehaviorRequestId requestId)
    {
        var runtime = entityManager.CreateEntity();
        entityManager.AddComponentData(runtime, new BehaviorRuntime
        {
            Owner = Entity.Null,
            Anchor = Entity.Null,
            State = BehaviorRuntimeState.WaitingForRequest
        });
        entityManager.AddComponentData(runtime, requestId.RuntimeId);
        entityManager.AddComponentData(runtime, new BehaviorWaitRequest
        {
            RequestId = requestId,
            ResultContinuationDelayTicks = 0,
            RequestCreatedTick = 1
        });
        return runtime;
    }

    private void AddAcceptedIntent(Entity request, BehaviorRequestId requestId, Entity target)
    {
        var accepted = entityManager.HasBuffer<BehaviorAcceptedClaimIntent>(request)
            ? entityManager.GetBuffer<BehaviorAcceptedClaimIntent>(request)
            : entityManager.AddBuffer<BehaviorAcceptedClaimIntent>(request);
        var cell = entityManager.HasComponent<GridPosition>(target)
            ? entityManager.GetComponentData<GridPosition>(target).Value
            : default;
        accepted.Add(new BehaviorAcceptedClaimIntent
        {
            RequestId = requestId,
            ResourceKind = BehaviorClaimResourceKind.CurrentGridCell,
            ResourceEntity = target,
            ResourceCell = cell,
            Priority = 0,
            CreatedTick = 1,
            StableSortKey = 1,
            ArbitrationTick = 10
        });
    }

    private BehaviorConsequencePlanId AddPlan(
        Entity request,
        BehaviorRequestId requestId,
        BehaviorConsequencePlanStatus status,
        uint planTick,
        uint localSequence = 1,
        int priority = 0,
        ulong stableSortKey = 1)
    {
        var planId = new BehaviorConsequencePlanId
        {
            RequestId = requestId,
            LocalSequence = localSequence
        };
        var plans = entityManager.HasBuffer<BehaviorConsequencePlan>(request)
            ? entityManager.GetBuffer<BehaviorConsequencePlan>(request)
            : entityManager.AddBuffer<BehaviorConsequencePlan>(request);
        plans.Add(new BehaviorConsequencePlan
        {
            PlanId = planId,
            RequestId = requestId,
            PlanKind = BehaviorConsequencePlanKind.GridDisplacement,
            Status = status,
            Priority = priority,
            CreatedTick = planTick,
            StableSortKey = stableSortKey
        });
        return planId;
    }

    private void AddEffect(
        Entity request,
        BehaviorConsequencePlanId planId,
        Entity target,
        int2 fromCell,
        int2 toCell)
    {
        EnsureEffectBuffer(request);
        EnsureConflictKeyBuffer(request);
        var effects = entityManager.GetBuffer<BehaviorGridDisplacementEffect>(request);
        var conflictKeys = entityManager.GetBuffer<BehaviorPlanConflictKey>(request);
        effects.Add(new BehaviorGridDisplacementEffect
        {
            PlanId = planId,
            RequestId = planId.RequestId,
            Target = target,
            FromCell = fromCell,
            ToCell = toCell
        });
        AddConflictKey(conflictKeys, planId, BehaviorPlanConflictKeyKind.WriteGridPosition, target, default);
        AddConflictKey(conflictKeys, planId, BehaviorPlanConflictKeyKind.OccupyGridCell, Entity.Null, toCell);
        AddConflictKey(conflictKeys, planId, BehaviorPlanConflictKeyKind.MoveTarget, target, default);
    }

    private static void AddConflictKey(
        DynamicBuffer<BehaviorPlanConflictKey> conflictKeys,
        BehaviorConsequencePlanId planId,
        BehaviorPlanConflictKeyKind kind,
        Entity target,
        int2 cell)
    {
        conflictKeys.Add(new BehaviorPlanConflictKey
        {
            PlanId = planId,
            RequestId = planId.RequestId,
            KeyKind = kind,
            TargetEntity = target,
            TargetCell = cell
        });
    }

    private void EnsureEffectBuffer(Entity request)
    {
        if (!entityManager.HasBuffer<BehaviorGridDisplacementEffect>(request))
        {
            entityManager.AddBuffer<BehaviorGridDisplacementEffect>(request);
        }
    }

    private void EnsureConflictKeyBuffer(Entity request)
    {
        if (!entityManager.HasBuffer<BehaviorPlanConflictKey>(request))
        {
            entityManager.AddBuffer<BehaviorPlanConflictKey>(request);
        }
    }

    private void AssertCommitFailed(Entity request)
    {
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.True);
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultKind, Is.EqualTo(BehaviorResultKind.Failed));
        Assert.That(terminal.Reason, Is.EqualTo(BehaviorRequestTerminalReason.CommitFailed));
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    private BehaviorResult GetSingleBehaviorResult()
    {
        return entityManager.GetComponentData<BehaviorResult>(GetSingleEntity<BehaviorResult>());
    }

    private Entity GetSingleEntity<T>()
        where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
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

    private static BehaviorRequestId CreateRequestId(uint localSequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 101 },
            LocalSequence = localSequence
        };
    }
}

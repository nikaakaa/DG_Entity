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
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, first, new int2(1, 2), new int2(4, 5));
        AddEffect(request, planId, second, new int2(2, 2), new int2(5, 5));
        AddPlanArbitrated(request, 10);
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(first).Value, Is.EqualTo(new int2(4, 5)));
        Assert.That(entityManager.GetComponentData<GridPosition>(second).Value, Is.EqualTo(new int2(5, 5)));
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(request), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorCommitApplied>(request).EffectCount, Is.EqualTo(2));
        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(request)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Applied));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorCommit_SuccessUsesLifecycleAndDoesNotResumeRuntimeDirectly()
    {
        var requestId = CreateRequestId(2);
        var target = CreateGridTarget(new int2(0, 0));
        var runtime = CreateWaitingRuntime(requestId);
        var request = CreateRequest(requestId, target, runtime);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(0, 0), new int2(1, 0));
        AddPlanArbitrated(request, 10);
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(runtime).State, Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));

        SetTick(10, TickPipelineFlags.BehaviorVm);
        lifecycleSystem.Update();

        var result = GetSingleBehaviorResult();
        Assert.That(result.RequestId.LocalSequence, Is.EqualTo(requestId.LocalSequence));
        Assert.That(result.ClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultEmitted, Is.EqualTo((byte)1));
        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(runtime).State, Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
    }

    [Test]
    public void BehaviorCommit_MissingCommitFlagKeepsPlanAndFactsUnchanged()
    {
        var requestId = CreateRequestId(3);
        var target = CreateGridTarget(new int2(3, 3));
        var request = CreateRequest(requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(3, 3), new int2(9, 9));
        AddPlanArbitrated(request, 10);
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
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(2, 2), new int2(2, 3));
        AddPlanArbitrated(request, 10);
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
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Proposed, planTick: 10);
        AddEffect(request, planId, target, new int2(6, 6), new int2(6, 7));
        AddPlanArbitrated(request, 10);
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(6, 6)));
    }

    [Test]
    public void BehaviorCommit_RejectedPlanDoesNotCommit()
    {
        var requestId = CreateRequestId(16);
        var target = CreateGridTarget(new int2(16, 16));
        var request = CreateRequest(requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Rejected, planTick: 10);
        AddEffect(request, planId, target, new int2(16, 16), new int2(16, 17));
        AddPlanArbitrated(request, 10);
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(16, 16)));
    }

    [Test]
    public void BehaviorCommit_AcceptedPlanWithoutPlanArbitrationDoesNotCommit()
    {
        var requestId = CreateRequestId(17);
        var target = CreateGridTarget(new int2(17, 17));
        var request = CreateRequest(requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(17, 17), new int2(17, 18));
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(request), Is.False);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(17, 17)));
    }

    [Test]
    public void BehaviorCommit_AcceptedPlanDoesNotRequireAcceptedIntent()
    {
        var requestId = CreateRequestId(7);
        var target = CreateGridTarget(new int2(7, 7));
        var request = CreateRequest(requestId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(7, 7), new int2(7, 8));
        AddPlanArbitrated(request, 10);
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(7, 8)));
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(request), Is.True);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));

        SetTick(10, TickPipelineFlags.BehaviorVm);
        lifecycleSystem.Update();

        var result = GetSingleBehaviorResult();
        Assert.That(result.ClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
    }

    [Test]
    public void BehaviorCommit_SuccessCompletesAssociatedSourcesThroughLifecycle()
    {
        var requestId = CreateRequestId(18);
        var sourceId = CreateRequestId(19);
        var target = CreateGridTarget(new int2(18, 18));
        var request = CreateRequest(requestId, target);
        var source = CreateRequest(sourceId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(18, 18), new int2(18, 19));
        AddPlanSource(request, planId, requestId, requestId, request, BehaviorConsequencePlanSourceRole.Representative);
        AddPlanSource(request, planId, requestId, sourceId, source, BehaviorConsequencePlanSourceRole.Associated);
        AddPlanArbitrated(request, 10);
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(source).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));

        SetTick(10, TickPipelineFlags.BehaviorVm);
        lifecycleSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(2));
    }

    [Test]
    public void BehaviorCommit_FailureFailsAssociatedSources()
    {
        var requestId = CreateRequestId(20);
        var sourceId = CreateRequestId(21);
        var target = CreateGridTarget(new int2(20, 20));
        var request = CreateRequest(requestId, target);
        var source = CreateRequest(sourceId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(0, 0), new int2(20, 21));
        AddPlanSource(request, planId, requestId, sourceId, source, BehaviorConsequencePlanSourceRole.Associated);
        AddPlanArbitrated(request, 10);
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(source).ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(source).ReasonId, Is.EqualTo(BehaviorResultReasons.CommitFailed));
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(20, 20)));
    }

    [Test]
    public void BehaviorCommit_SourcePropagationDoesNotOverwriteTerminalSource()
    {
        var requestId = CreateRequestId(22);
        var sourceId = CreateRequestId(23);
        var target = CreateGridTarget(new int2(22, 22));
        var request = CreateRequest(requestId, target);
        var source = CreateRequest(sourceId, target);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(22, 22), new int2(22, 23));
        AddPlanSource(request, planId, requestId, sourceId, source, BehaviorConsequencePlanSourceRole.Associated);
        entityManager.AddComponentData(source, new BehaviorRequestTerminal
        {
            ResultClassId = BehaviorResultClasses.Rejected,
            ReasonId = BehaviorResultReasons.ResolverFailed,
            Detail = new FixedString64Bytes("AlreadyTerminal"),
            ResultEmitted = 0,
            TerminalTick = 9
        });
        AddPlanArbitrated(request, 10);
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(source);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Rejected));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ResolverFailed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("AlreadyTerminal"));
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
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(8, 8), new int2(8, 9));
        AddPlanArbitrated(request, 10);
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
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(9, 9), new int2(9, 10));
        AddPlanArbitrated(request, 10);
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
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(0, 0), new int2(10, 11));
        AddPlanArbitrated(request, 10);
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
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 9);
        AddEffect(request, planId, target, new int2(11, 11), new int2(11, 12));
        AddPlanArbitrated(request, 9);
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
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(12, 12), new int2(12, 13));
        AddPlanArbitrated(request, 10);
        entityManager.AddComponentData(request, new BehaviorRequestTerminal
        {
            ResultClassId = BehaviorResultClasses.Rejected,
            ReasonId = BehaviorResultReasons.ResolverFailed,
            Detail = new FixedString64Bytes("AlreadyTerminal"),
            ResultEmitted = 0,
            TerminalTick = 8
        });
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Rejected));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ResolverFailed));
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(12, 12)));
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(request), Is.False);
    }

    [Test]
    public void BehaviorCommit_SameRequestMultipleAcceptedPlansFailDeterministically()
    {
        var requestId = CreateRequestId(13);
        var target = CreateGridTarget(new int2(13, 13));
        var request = CreateRequest(requestId, target);
        var firstPlanId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10, localSequence: 1);
        var secondPlanId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10, localSequence: 2);
        AddEffect(request, firstPlanId, target, new int2(13, 13), new int2(13, 14));
        AddEffect(request, secondPlanId, target, new int2(13, 13), new int2(13, 15));
        AddPlanArbitrated(request, 10);
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(13, 13)));
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(request), Is.False);
    }

    [Test]
    public void BehaviorCommit_MultipleAcceptedPlansFailurePropagatesToAllSources()
    {
        var requestId = CreateRequestId(30);
        var firstSourceId = CreateRequestId(31);
        var secondSourceId = CreateRequestId(32);
        var target = CreateGridTarget(new int2(30, 30));
        var request = CreateRequest(requestId, target);
        var firstSource = CreateRequest(firstSourceId, target);
        var secondSource = CreateRequest(secondSourceId, target);
        var firstPlanId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10, localSequence: 1);
        var secondPlanId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10, localSequence: 2);
        AddEffect(request, firstPlanId, target, new int2(30, 30), new int2(30, 31));
        AddEffect(request, secondPlanId, target, new int2(30, 30), new int2(30, 32));
        AddPlanSource(request, firstPlanId, requestId, firstSourceId, firstSource, BehaviorConsequencePlanSourceRole.Associated);
        AddPlanSource(request, secondPlanId, requestId, secondSourceId, secondSource, BehaviorConsequencePlanSourceRole.Associated);
        AddPlanArbitrated(request, 10);
        SetTick(10, TickPipelineFlags.Commit);

        commitSystem.Update();

        AssertCommitFailed(request);

        var firstTerminal = entityManager.GetComponentData<BehaviorRequestTerminal>(firstSource);
        Assert.That(firstTerminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(firstTerminal.ReasonId, Is.EqualTo(BehaviorResultReasons.CommitFailed));

        var secondTerminal = entityManager.GetComponentData<BehaviorRequestTerminal>(secondSource);
        Assert.That(secondTerminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(secondTerminal.ReasonId, Is.EqualTo(BehaviorResultReasons.CommitFailed));

        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(30, 30)));
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(request), Is.False);
    }

    [Test]
    public void BehaviorCommit_MultiEffectPlanWritesNoPartialFactOnFailure()
    {
        var requestId = CreateRequestId(14);
        var first = CreateGridTarget(new int2(14, 14));
        var second = CreateGridTarget(new int2(15, 14));
        var request = CreateRequest(requestId, first);
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, first, new int2(14, 14), new int2(14, 15));
        AddEffect(request, planId, second, new int2(0, 0), new int2(15, 15));
        AddPlanArbitrated(request, 10);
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
        var planId = AddPlan(request, requestId, status: BehaviorConsequencePlanStatus.Accepted, planTick: 10);
        AddEffect(request, planId, target, new int2(15, 15), new int2(15, 16));
        AddPlanArbitrated(request, 10);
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
            Priority = 0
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

    private void AddPlanArbitrated(Entity request, uint tick)
    {
        entityManager.AddComponentData(request, new BehaviorConsequencePlanArbitrated
        {
            Tick = tick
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
            PlanKindId = BehaviorMovementGridPlanStaticIds.GridDisplacementPlan,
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
        AddConflictKey(conflictKeys, planId, BehaviorMovementGridPlanStaticIds.WriteGridPositionKey, target, default);
        AddConflictKey(conflictKeys, planId, BehaviorMovementGridPlanStaticIds.OccupyGridCellKey, Entity.Null, toCell);
        AddConflictKey(conflictKeys, planId, BehaviorMovementGridPlanStaticIds.MoveTargetKey, target, default);
    }

    private void AddPlanSource(
        Entity planRequest,
        BehaviorConsequencePlanId planId,
        BehaviorRequestId planRequestId,
        BehaviorRequestId sourceRequestId,
        Entity sourceRequest,
        BehaviorConsequencePlanSourceRole role)
    {
        var sources = entityManager.HasBuffer<BehaviorConsequencePlanSource>(planRequest)
            ? entityManager.GetBuffer<BehaviorConsequencePlanSource>(planRequest)
            : entityManager.AddBuffer<BehaviorConsequencePlanSource>(planRequest);
        sources.Add(new BehaviorConsequencePlanSource
        {
            PlanId = planId,
            PlanRequestId = planRequestId,
            SourceRequestId = sourceRequestId,
            SourceRequestEntity = sourceRequest,
            Tick = 10,
            SourceRole = role
        });
    }

    private static void AddConflictKey(
        DynamicBuffer<BehaviorPlanConflictKey> conflictKeys,
        BehaviorConsequencePlanId planId,
        BehaviorPlanConflictKeyKindId kind,
        Entity target,
        int2 cell)
    {
        conflictKeys.Add(new BehaviorPlanConflictKey
        {
            PlanId = planId,
            RequestId = planId.RequestId,
            KeyKindId = kind,
            FactKindId = BehaviorMovementGridPlanStaticIds.GridPositionFact,
            EffectKindId = ToEffectKind(kind),
            TargetEntity = target,
            TargetCell = cell
        });
    }

    private static BehaviorFinalEffectKindId ToEffectKind(BehaviorPlanConflictKeyKindId kind)
    {
        if (kind.Value == BehaviorMovementGridPlanStaticIds.WriteGridPositionKey.Value)
        {
            return BehaviorMovementGridPlanStaticIds.WriteGridPositionEffect;
        }

        if (kind.Value == BehaviorMovementGridPlanStaticIds.OccupyGridCellKey.Value)
        {
            return BehaviorMovementGridPlanStaticIds.OccupyGridCellEffect;
        }

        if (kind.Value == BehaviorMovementGridPlanStaticIds.MoveTargetKey.Value)
        {
            return BehaviorMovementGridPlanStaticIds.MoveTargetEffect;
        }

        return default;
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
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.CommitFailed));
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



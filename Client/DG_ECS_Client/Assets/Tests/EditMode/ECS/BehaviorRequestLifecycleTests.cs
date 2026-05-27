using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BehaviorRequestLifecycleTests
{
    private static readonly BehaviorRequestTypeId TestRequestType = new BehaviorRequestTypeId { Value = 31 };

    private World world;
    private EntityManager entityManager;
    private BehaviorRequestResultLifecycleSystem lifecycleSystem;
    private BehaviorResultResolveSystem resultSystem;
    private BehaviorRequestResultRetirementSystem retirementSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorRequestLifecycleTests");
        entityManager = world.EntityManager;
        lifecycleSystem = world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>();
        resultSystem = world.CreateSystemManaged<BehaviorResultResolveSystem>();
        retirementSystem = world.CreateSystemManaged<BehaviorRequestResultRetirementSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [TestCase(BehaviorRequestTerminalReason.ResolverFailed)]
    [TestCase(BehaviorRequestTerminalReason.ClaimFailed)]
    [TestCase(BehaviorRequestTerminalReason.ArbitrationFailed)]
    public void BehaviorRequestLifecycle_TerminalFailureEmitsFinalResult(BehaviorRequestTerminalReason reason)
    {
        var request = CreateTerminalRequest(
            CreateRequestId(1),
            BehaviorResultKind.Rejected,
            reason,
            createdTick: 1);
        SetTick(2, TickPipelineFlags.BehaviorVm);

        lifecycleSystem.Update();

        var result = GetSingleBehaviorResult();
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(result.RequestId.LocalSequence, Is.EqualTo(1));
        Assert.That(result.Kind, Is.EqualTo(BehaviorResultKind.Rejected));
        Assert.That(result.ReasonId, Is.EqualTo((uint)reason));
        Assert.That(result.Reason.ToString(), Is.EqualTo(reason.ToString()));
        Assert.That(result.ReadyTick, Is.EqualTo(2));
        Assert.That(terminal.ResultEmitted, Is.EqualTo((byte)1));
    }

    [Test]
    public void BehaviorRequestLifecycle_CommitFailureEmitsFailedResult()
    {
        CreateTerminalRequest(
            CreateRequestId(2),
            BehaviorResultKind.Failed,
            BehaviorRequestTerminalReason.CommitFailed,
            createdTick: 1);
        SetTick(2, TickPipelineFlags.BehaviorVm);

        lifecycleSystem.Update();

        Assert.That(GetSingleBehaviorResult().Kind, Is.EqualTo(BehaviorResultKind.Failed));
    }

    [Test]
    public void BehaviorRequestLifecycle_ConflictingExistingResultMarksConflict()
    {
        var requestId = CreateRequestId(3);
        var request = CreateTerminalRequest(
            requestId,
            BehaviorResultKind.Rejected,
            BehaviorRequestTerminalReason.ResolverFailed,
            createdTick: 1);
        CreateResult(requestId, BehaviorResultKind.Succeeded, createdTick: 1, readyTick: 1);
        SetTick(2, TickPipelineFlags.BehaviorVm);

        lifecycleSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(1));
        Assert.That(GetSingleBehaviorResult().Kind, Is.EqualTo(BehaviorResultKind.Succeeded));
        Assert.That(Count<BehaviorRequestLifecycleConflict>(), Is.EqualTo(1));
        Assert.That(Count<BehaviorResultClosed>(), Is.EqualTo(1));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultEmitted, Is.EqualTo((byte)0));
    }

    [Test]
    public void BehaviorRequestLifecycle_IdempotentExistingResultSuppressesDuplicate()
    {
        var requestId = CreateRequestId(30);
        CreateTerminalRequest(
            requestId,
            BehaviorResultKind.Rejected,
            BehaviorRequestTerminalReason.ResolverFailed,
            createdTick: 1);
        CreateResult(requestId, BehaviorResultKind.Rejected, 1, 1, "ResolverFailed", (uint)BehaviorRequestTerminalReason.ResolverFailed);
        SetTick(2, TickPipelineFlags.BehaviorVm);

        lifecycleSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(1));
        Assert.That(Count<BehaviorRequestLifecycleConflict>(), Is.EqualTo(0));
        Assert.That(GetSingleBehaviorResult().Kind, Is.EqualTo(BehaviorResultKind.Rejected));
    }

    [Test]
    public void BehaviorRequestLifecycle_CleansOnlyAfterResultIsConsumed()
    {
        var requestId = CreateRequestId(4);
        var runtime = CreateWaitingRuntime(requestId);
        var request = CreateTerminalRequest(
            requestId,
            BehaviorResultKind.Rejected,
            BehaviorRequestTerminalReason.ResolverFailed,
            createdTick: 1);
        SetTick(2, TickPipelineFlags.BehaviorVm | TickPipelineFlags.Cleanup);

        lifecycleSystem.Update();
        retirementSystem.Update();

        Assert.That(entityManager.Exists(request), Is.True);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(1));

        resultSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorResultConsumed>(GetSingleEntity<BehaviorResult>()), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(runtime).State, Is.EqualTo(BehaviorRuntimeState.Running));

        retirementSystem.Update();

        Assert.That(entityManager.Exists(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorRequestLifecycle_ConsumedResultDoesNotRepeat()
    {
        var requestId = CreateRequestId(5);
        var runtime = CreateWaitingRuntime(requestId);
        CreateResult(requestId, BehaviorResultKind.Succeeded, createdTick: 1, readyTick: 1);
        SetTick(2, TickPipelineFlags.BehaviorVm | TickPipelineFlags.Cleanup);

        resultSystem.Update();
        retirementSystem.Update();
        resultSystem.Update();

        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(runtime).State, Is.EqualTo(BehaviorRuntimeState.Running));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorRequestLifecycle_CleanupClosesOrphanReadyResult()
    {
        var requestId = CreateRequestId(50);
        CreateResult(requestId, BehaviorResultKind.Succeeded, createdTick: 1, readyTick: 1);
        SetTick(2, TickPipelineFlags.Cleanup);

        retirementSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorRequestLifecycle_CleanupKeepsResultForMatchingWaitingRuntime()
    {
        var requestId = CreateRequestId(51);
        CreateWaitingRuntime(requestId);
        CreateResult(requestId, BehaviorResultKind.Succeeded, createdTick: 1, readyTick: 1);
        SetTick(2, TickPipelineFlags.Cleanup);

        retirementSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(1));
        Assert.That(Count<BehaviorResultClosed>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorRequestLifecycle_CleanupKeepsNotReadyOrphanResult()
    {
        var requestId = CreateRequestId(52);
        CreateResult(requestId, BehaviorResultKind.Succeeded, createdTick: 2, readyTick: 3);
        SetTick(2, TickPipelineFlags.Cleanup);

        retirementSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(1));
        Assert.That(Count<BehaviorResultClosed>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorRequestLifecycle_RetirementClosesTerminalRuntimeResult()
    {
        var requestId = CreateRequestId(53);
        CreateRuntime(requestId, BehaviorRuntimeState.Failed);
        CreateResult(requestId, BehaviorResultKind.Failed, createdTick: 1, readyTick: 1);
        SetTick(2, TickPipelineFlags.Cleanup);
        var resultEntity = GetSingleEntity<BehaviorResult>();
        var result = entityManager.GetComponentData<BehaviorResult>(resultEntity);

        var decision = BehaviorResultRuntimePolicy.Decide(
            entityManager,
            resultEntity,
            result,
            2,
            out _,
            out _,
            out var closeReason);

        Assert.That(decision, Is.EqualTo(BehaviorResultDecision.Close));
        Assert.That(closeReason, Is.EqualTo(BehaviorResultCloseReason.RuntimeTerminal));
        retirementSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorRequestLifecycle_WaitsWithoutBehaviorVmFlag()
    {
        CreateTerminalRequest(
            CreateRequestId(6),
            BehaviorResultKind.Rejected,
            BehaviorRequestTerminalReason.ResolverFailed,
            createdTick: 1);
        SetTick(2, TickPipelineFlags.Cleanup);

        lifecycleSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorRequestLifecycle_DoesNotWriteWorldFactsDirectly()
    {
        var target = entityManager.CreateEntity();
        var parent = entityManager.CreateEntity();
        var edge = entityManager.CreateEntity();
        var gridPosition = new int2(8, -3);
        entityManager.AddComponentData(target, new GridPosition { Value = gridPosition });
        entityManager.AddComponentData(target, new TreeChild { Parent = parent, NextSibling = Entity.Null });
        entityManager.AddComponentData(edge, new GraphEdge { A = target, B = parent });
        var body = entityManager.CreateEntity();
        entityManager.AddBuffer<BodyMember>(body).Add(new BodyMember { Member = target });
        var bodyMemberCount = Count<BodyMember>();
        var requestId = CreateRequestId(7);
        var request = CreateTerminalRequest(
            requestId,
            BehaviorResultKind.Rejected,
            BehaviorRequestTerminalReason.ResolverFailed,
            createdTick: 1);
        CreateWaitingRuntime(requestId);
        SetTick(2, TickPipelineFlags.BehaviorVm | TickPipelineFlags.Cleanup);

        lifecycleSystem.Update();
        resultSystem.Update();
        retirementSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(gridPosition));
        Assert.That(entityManager.GetComponentData<TreeChild>(target).Parent, Is.EqualTo(parent));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(target));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).B, Is.EqualTo(parent));
        Assert.That(Count<BodyMember>(), Is.EqualTo(bodyMemberCount));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
        Assert.That(entityManager.Exists(request), Is.False);
    }

    [Test]
    public void BehaviorRequestLifecycle_ClosedResultCleansTerminalRequest()
    {
        var requestId = CreateRequestId(8);
        var request = CreateTerminalRequest(
            requestId,
            BehaviorResultKind.Rejected,
            BehaviorRequestTerminalReason.ResolverFailed,
            createdTick: 1);
        CreateResult(requestId, BehaviorResultKind.Rejected, createdTick: 1, readyTick: 1, reason: "ResolverFailed");
        entityManager.AddComponentData(GetSingleEntity<BehaviorResult>(), new BehaviorResultClosed
        {
            Reason = BehaviorResultCloseReason.RuntimeMissing,
            Tick = 2
        });
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        terminal.ResultEmitted = 1;
        entityManager.SetComponentData(request, terminal);
        SetTick(2, TickPipelineFlags.Cleanup);

        retirementSystem.Update();

        Assert.That(entityManager.Exists(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorRequestLifecycle_ResolverDetailBecomesResultReason()
    {
        CreateTerminalRequest(
            CreateRequestId(9),
            BehaviorResultKind.Rejected,
            BehaviorRequestTerminalReason.ResolverFailed,
            createdTick: 1,
            detail: "MissingTarget");
        SetTick(2, TickPipelineFlags.BehaviorVm);

        lifecycleSystem.Update();

        Assert.That(GetSingleBehaviorResult().Reason.ToString(), Is.EqualTo("MissingTarget"));
    }

    [Test]
    public void BehaviorRequestLifecycle_ExistingResultWithDifferentReasonIdMarksConflict()
    {
        var requestId = CreateRequestId(31);
        CreateTerminalRequest(
            requestId,
            BehaviorResultKind.Rejected,
            BehaviorRequestTerminalReason.ResolverFailed,
            createdTick: 1);
        CreateResult(requestId, BehaviorResultKind.Rejected, 1, 1, "ResolverFailed", (uint)BehaviorRequestTerminalReason.ClaimFailed);
        SetTick(2, TickPipelineFlags.BehaviorVm);

        lifecycleSystem.Update();

        Assert.That(Count<BehaviorRequestLifecycleConflict>(), Is.EqualTo(1));
    }

    private Entity CreateTerminalRequest(
        BehaviorRequestId requestId,
        BehaviorResultKind resultKind,
        BehaviorRequestTerminalReason reason,
        uint createdTick,
        string detail = "")
    {
        var runtime = entityManager.CreateEntity();
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = requestId,
            Runtime = runtime,
            Owner = Entity.Null,
            Anchor = Entity.Null,
            Actor = Entity.Null,
            Target = Entity.Null,
            RequestTypeId = TestRequestType,
            CreatedTick = createdTick,
            Priority = 0
        });
        entityManager.AddComponentData(request, new BehaviorRequestTerminal
        {
            ResultKind = resultKind,
            Reason = reason,
            Detail = new FixedString64Bytes(detail),
            ResultEmitted = 0,
            TerminalTick = createdTick
        });
        return request;
    }

    private Entity CreateWaitingRuntime(BehaviorRequestId requestId)
    {
        return CreateRuntime(requestId, BehaviorRuntimeState.WaitingForRequest);
    }

    private Entity CreateRuntime(BehaviorRequestId requestId, BehaviorRuntimeState state)
    {
        var runtime = entityManager.CreateEntity();
        entityManager.AddComponentData(runtime, new BehaviorRuntime
        {
            Owner = Entity.Null,
            Anchor = Entity.Null,
            State = state
        });
        entityManager.AddComponentData(runtime, requestId.RuntimeId);

        if (state == BehaviorRuntimeState.WaitingForRequest)
        {
            entityManager.AddComponentData(runtime, new BehaviorWaitRequest
            {
                RequestId = requestId,
                ResultContinuationDelayTicks = 0,
                RequestCreatedTick = 1
            });
        }

        return runtime;
    }

    private void CreateResult(BehaviorRequestId requestId, BehaviorResultKind kind, uint createdTick, uint readyTick)
    {
        CreateResult(requestId, kind, createdTick, readyTick, kind.ToString());
    }

    private void CreateResult(
        BehaviorRequestId requestId,
        BehaviorResultKind kind,
        uint createdTick,
        uint readyTick,
        string reason)
    {
        CreateResult(requestId, kind, createdTick, readyTick, reason, 0);
    }

    private void CreateResult(
        BehaviorRequestId requestId,
        BehaviorResultKind kind,
        uint createdTick,
        uint readyTick,
        string reason,
        uint reasonId)
    {
        var result = entityManager.CreateEntity();
        entityManager.AddComponentData(result, new BehaviorResult
        {
            RequestId = requestId,
            Kind = kind,
            ReasonId = reasonId,
            Reason = new FixedString64Bytes(reason),
            CreatedTick = createdTick,
            ReadyTick = readyTick
        });
    }

    private BehaviorResult GetSingleBehaviorResult()
    {
        return entityManager.GetComponentData<BehaviorResult>(GetSingleEntity<BehaviorResult>());
    }

    private Entity GetSingleEntity<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private static BehaviorRequestId CreateRequestId(uint localSequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 77 },
            LocalSequence = localSequence
        };
    }

    private void SetTick(uint value, TickPipelineFlags flags)
    {
        SetSingleton(new SimulationTick { Value = value });
        SetSingleton(new TickPipelineEvent { Flags = flags, SourceId = 1 });
    }

    private void SetSingleton<T>(T value) where T : unmanaged, IComponentData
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

    private int Count<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }
}

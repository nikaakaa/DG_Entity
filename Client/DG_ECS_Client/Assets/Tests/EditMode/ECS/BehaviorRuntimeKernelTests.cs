using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;

public sealed class BehaviorRuntimeKernelTests
{
    private World world;
    private EntityManager entityManager;
    private BehaviorResultResolveSystem system;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorRuntimeKernelTests");
        entityManager = world.EntityManager;
        system = world.CreateSystemManaged<BehaviorResultResolveSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void BehaviorRuntime_StartsInRunningState()
    {
        var owner = entityManager.CreateEntity();
        var runtime = entityManager.CreateEntity();
        entityManager.AddComponentData(runtime, new BehaviorRuntime { Owner = owner });

        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(runtime).State, Is.EqualTo(BehaviorRuntimeState.Running));
        Assert.That(Count<GridPosition>(), Is.EqualTo(0));
        Assert.That(Count<TreeChild>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<BodyMember>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorRuntime_MatchingResultResumesWaitingRuntime()
    {
        var runtime = CreateWaitingRuntime(10);
        CreateResult(10, BehaviorResultClasses.Succeeded);
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        system.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Running));
        Assert.That(entityManager.HasComponent<BehaviorWaitRequest>(runtime), Is.False);
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(1));
    }

    [Test]
    public void BehaviorRuntime_DifferentResultIsIgnored()
    {
        var runtime = CreateWaitingRuntime(10);
        CreateResult(11, BehaviorResultClasses.Succeeded);
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        system.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
        Assert.That(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId.LocalSequence, Is.EqualTo(10));
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorRuntime_FailedResultRecordsLastResultAndResumesWaitingRuntime()
    {
        AssertNonSucceededResultRecordsLastResultAndResumesWaitingRuntime(BehaviorResultClasses.Failed);
    }

    [Test]
    public void BehaviorRuntime_RejectedResultRecordsLastResultAndResumesWaitingRuntime()
    {
        AssertNonSucceededResultRecordsLastResultAndResumesWaitingRuntime(BehaviorResultClasses.Rejected);
    }

    [Test]
    public void BehaviorRuntime_BlockedResultRecordsLastResultAndResumesWaitingRuntime()
    {
        AssertNonSucceededResultRecordsLastResultAndResumesWaitingRuntime(BehaviorResultClasses.Blocked);
    }

    [TestCase(BehaviorRuntimeState.Finished)]
    [TestCase(BehaviorRuntimeState.Failed)]
    [TestCase(BehaviorRuntimeState.Interrupted)]
    public void BehaviorRuntime_TerminalStateIgnoresStaleResult(BehaviorRuntimeState terminalState)
    {
        var runtime = CreateRuntime(terminalState, 10);
        CreateResult(10, BehaviorResultClasses.Succeeded);
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        system.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(terminalState));
        Assert.That(entityManager.HasComponent<BehaviorWaitRequest>(runtime), Is.True);
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResultClosed>(), Is.EqualTo(1));
    }

    [Test]
    public void BehaviorRuntime_ResultWaitsWithoutBehaviorVmFlag()
    {
        var runtime = CreateWaitingRuntime(10);
        CreateResult(10, BehaviorResultClasses.Succeeded);
        CreateTickPipelineEvent(TickPipelineFlags.Cleanup);

        system.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
        Assert.That(entityManager.HasComponent<BehaviorWaitRequest>(runtime), Is.True);
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResultClosed>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorRuntime_NotReadyResultWaitsForNextAuthorizedTick()
    {
        var runtime = CreateWaitingRuntime(10);
        CreateResult(10, BehaviorResultClasses.Succeeded, createdTick: 3, readyTick: 4);
        CreateSimulationTick(3);
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        system.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
        Assert.That(entityManager.HasComponent<BehaviorWaitRequest>(runtime), Is.True);
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResultClosed>(), Is.EqualTo(0));

        CreateSimulationTick(4);
        system.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Running));
        Assert.That(entityManager.HasComponent<BehaviorWaitRequest>(runtime), Is.False);
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(1));
    }

    [Test]
    public void BehaviorRuntime_OrphanReadyResultIsClosed()
    {
        CreateResult(10, BehaviorResultClasses.Succeeded);
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        system.Update();

        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResultClosed>(), Is.EqualTo(1));
        Assert.That(GetSingleResultCloseReason(), Is.EqualTo(BehaviorResultCloseReason.RuntimeMissing));
    }

    [Test]
    public void BehaviorRuntime_DifferentSameRuntimeResultIsClosed()
    {
        var runtime = CreateWaitingRuntime(10);
        CreateResult(11, BehaviorResultClasses.Succeeded);
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        system.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResultClosed>(), Is.EqualTo(1));
        Assert.That(GetSingleResultCloseReason(), Is.EqualTo(BehaviorResultCloseReason.RequestMismatch));
    }

    [Test]
    public void BehaviorRuntime_DoesNotWriteWorldFactsDirectly()
    {
        CreateWaitingRuntime(10);
        CreateResult(10, BehaviorResultClasses.Succeeded);
        CreateTickPipelineEventWithoutTransientTag(TickPipelineFlags.BehaviorVm);

        system.Update();

        Assert.That(Count<GridPosition>(), Is.EqualTo(0));
        Assert.That(Count<TreeChild>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<BodyMember>(), Is.EqualTo(0));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
    }

    private void AssertNonSucceededResultRecordsLastResultAndResumesWaitingRuntime(BehaviorResultClassId kind)
    {
        var runtime = CreateWaitingRuntime(10);
        CreateResult(10, kind);
        CreateTickPipelineEvent(TickPipelineFlags.BehaviorVm);

        system.Update();

        var lastResult = entityManager.GetComponentData<BehaviorLastResult>(runtime);
        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Running));
        Assert.That(lastResult.ClassId, Is.EqualTo(kind));
        Assert.That(lastResult.RequestId.LocalSequence, Is.EqualTo(10));
        Assert.That(entityManager.HasComponent<BehaviorWaitRequest>(runtime), Is.False);
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(1));
    }

    private Entity CreateWaitingRuntime(ulong requestId)
    {
        return CreateRuntime(BehaviorRuntimeState.WaitingForRequest, requestId);
    }

    private Entity CreateRuntime(BehaviorRuntimeState state, ulong requestId)
    {
        var owner = entityManager.CreateEntity();
        var runtime = entityManager.CreateEntity();
        entityManager.AddComponentData(runtime, new BehaviorRuntime
        {
            Owner = owner,
            State = state
        });
        entityManager.AddComponentData(runtime, new BehaviorRuntimeId { Value = 1 });
        entityManager.AddComponentData(runtime, new BehaviorWaitRequest
        {
            RequestId = CreateRequestId(requestId),
            ResultContinuationDelayTicks = 0,
            RequestCreatedTick = 0
        });
        return runtime;
    }

    private void CreateResult(ulong requestId, BehaviorResultClassId kind)
    {
        CreateResult(requestId, kind, 0, 0);
    }

    private void CreateResult(ulong requestId, BehaviorResultClassId kind, uint createdTick, uint readyTick)
    {
        var result = entityManager.CreateEntity();
        entityManager.AddComponentData(result, new BehaviorResult
        {
            RequestId = CreateRequestId(requestId),
            ClassId = kind,
            Reason = new FixedString64Bytes(kind.ToString()),
            CreatedTick = createdTick,
            ReadyTick = readyTick
        });
    }

    private static BehaviorRequestId CreateRequestId(ulong localSequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 1 },
            LocalSequence = (uint)localSequence
        };
    }

    private void CreateTickPipelineEvent(TickPipelineFlags flags)
    {
        var entity = CreateTickPipelineEventWithoutTransientTag(flags);
        entityManager.AddComponentData(entity, new TransientEventTag());
    }

    private void CreateSimulationTick(uint value)
    {
        using var query = entityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            var entity = entityManager.CreateEntity();
            entityManager.AddComponentData(entity, new SimulationTick { Value = value });
            return;
        }

        entityManager.SetComponentData(query.GetSingletonEntity(), new SimulationTick { Value = value });
    }

    private Entity CreateTickPipelineEventWithoutTransientTag(TickPipelineFlags flags)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new TickPipelineEvent
        {
            Flags = flags,
            SourceId = 1
        });
        return entity;
    }

    private BehaviorRuntimeState GetRuntimeState(Entity runtime)
    {
        return entityManager.GetComponentData<BehaviorRuntime>(runtime).State;
    }

    private BehaviorResultCloseReason GetSingleResultCloseReason()
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorResultClosed));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entityManager.GetComponentData<BehaviorResultClosed>(entities[0]).Reason;
    }

    private int Count<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }
}

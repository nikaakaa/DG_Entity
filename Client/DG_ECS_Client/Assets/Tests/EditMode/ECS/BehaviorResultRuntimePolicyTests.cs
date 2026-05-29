using NUnit.Framework;
using Unity.Entities;

public sealed class BehaviorResultRuntimePolicyTests
{
    private World world;
    private EntityManager entityManager;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorResultRuntimePolicyTests");
        entityManager = world.EntityManager;
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void BehaviorResultRuntimePolicy_ReturnsTooEarlyWhenResultReadyTickIsFuture()
    {
        var requestId = CreateRequestId(1);
        var resultEntity = CreateResult(requestId, readyTick: 3);

        var decision = Decide(resultEntity, currentTick: 2, out var runtimeEntity, out _, out var closeReason);

        Assert.That(decision, Is.EqualTo(BehaviorResultDecision.TooEarly));
        Assert.That(runtimeEntity, Is.EqualTo(Entity.Null));
        Assert.That(closeReason, Is.EqualTo(BehaviorResultCloseReason.None));
    }

    [Test]
    public void BehaviorResultRuntimePolicy_ReturnsRuntimeMissingWhenNoRuntimeExists()
    {
        var resultEntity = CreateResult(CreateRequestId(2));

        var decision = Decide(resultEntity, currentTick: 2, out var runtimeEntity, out _, out var closeReason);

        Assert.That(decision, Is.EqualTo(BehaviorResultDecision.Close));
        Assert.That(runtimeEntity, Is.EqualTo(Entity.Null));
        Assert.That(closeReason, Is.EqualTo(BehaviorResultCloseReason.RuntimeMissing));
    }

    [TestCase(BehaviorRuntimeState.Finished)]
    [TestCase(BehaviorRuntimeState.Failed)]
    [TestCase(BehaviorRuntimeState.Interrupted)]
    public void BehaviorResultRuntimePolicy_ReturnsRuntimeTerminalForTerminalRuntime(BehaviorRuntimeState state)
    {
        var requestId = CreateRequestId(3);
        var runtime = CreateRuntime(requestId, state, addWait: true);
        var resultEntity = CreateResult(requestId);

        var decision = Decide(resultEntity, currentTick: 2, out var runtimeEntity, out _, out var closeReason);

        Assert.That(decision, Is.EqualTo(BehaviorResultDecision.Close));
        Assert.That(runtimeEntity, Is.EqualTo(runtime));
        Assert.That(closeReason, Is.EqualTo(BehaviorResultCloseReason.RuntimeTerminal));
    }

    [Test]
    public void BehaviorResultRuntimePolicy_ReturnsRuntimeNotWaitingForRunningRuntime()
    {
        var requestId = CreateRequestId(4);
        var runtime = CreateRuntime(requestId, BehaviorRuntimeState.Running, addWait: false);
        var resultEntity = CreateResult(requestId);

        var decision = Decide(resultEntity, currentTick: 2, out var runtimeEntity, out _, out var closeReason);

        Assert.That(decision, Is.EqualTo(BehaviorResultDecision.Close));
        Assert.That(runtimeEntity, Is.EqualTo(runtime));
        Assert.That(closeReason, Is.EqualTo(BehaviorResultCloseReason.RuntimeNotWaiting));
    }

    [Test]
    public void BehaviorResultRuntimePolicy_ReturnsRuntimeNotWaitingWhenWaitComponentIsMissing()
    {
        var requestId = CreateRequestId(5);
        var runtime = CreateRuntime(requestId, BehaviorRuntimeState.WaitingForRequest, addWait: false);
        var resultEntity = CreateResult(requestId);

        var decision = Decide(resultEntity, currentTick: 2, out var runtimeEntity, out _, out var closeReason);

        Assert.That(decision, Is.EqualTo(BehaviorResultDecision.Close));
        Assert.That(runtimeEntity, Is.EqualTo(runtime));
        Assert.That(closeReason, Is.EqualTo(BehaviorResultCloseReason.RuntimeNotWaiting));
    }

    [Test]
    public void BehaviorResultRuntimePolicy_ReturnsRequestMismatchWhenRuntimeWaitsForDifferentRequest()
    {
        var waitRequestId = CreateRequestId(6);
        var resultRequestId = CreateRequestId(7);
        var runtime = CreateRuntime(waitRequestId, BehaviorRuntimeState.WaitingForRequest, addWait: true);
        var resultEntity = CreateResult(resultRequestId);

        var decision = Decide(resultEntity, currentTick: 2, out var runtimeEntity, out _, out var closeReason);

        Assert.That(decision, Is.EqualTo(BehaviorResultDecision.Close));
        Assert.That(runtimeEntity, Is.EqualTo(runtime));
        Assert.That(closeReason, Is.EqualTo(BehaviorResultCloseReason.RequestMismatch));
    }

    [Test]
    public void BehaviorResultRuntimePolicy_ReturnsDeliverWithRuntimeAndWaitForMatchingRequest()
    {
        var requestId = CreateRequestId(8);
        var runtime = CreateRuntime(requestId, BehaviorRuntimeState.WaitingForRequest, addWait: true, continuationDelay: 4);
        var resultEntity = CreateResult(requestId);

        var decision = Decide(resultEntity, currentTick: 2, out var runtimeEntity, out var wait, out var closeReason);

        Assert.That(decision, Is.EqualTo(BehaviorResultDecision.Deliver));
        Assert.That(runtimeEntity, Is.EqualTo(runtime));
        Assert.That(wait.RequestId.Value, Is.EqualTo(requestId.Value));
        Assert.That(wait.ResultContinuationDelayTicks, Is.EqualTo(4));
        Assert.That(closeReason, Is.EqualTo(BehaviorResultCloseReason.None));
    }

    [Test]
    public void BehaviorResultRuntimePolicy_DoesNotModifyComponents()
    {
        var requestId = CreateRequestId(9);
        var runtimeEntity = CreateRuntime(requestId, BehaviorRuntimeState.WaitingForRequest, addWait: true, continuationDelay: 5);
        var resultEntity = CreateResult(requestId);
        var beforeRuntime = entityManager.GetComponentData<BehaviorRuntime>(runtimeEntity);
        var beforeWait = entityManager.GetComponentData<BehaviorWaitRequest>(runtimeEntity);
        var beforeResult = entityManager.GetComponentData<BehaviorResult>(resultEntity);

        var decision = Decide(resultEntity, currentTick: 2, out _, out _, out _);

        Assert.That(decision, Is.EqualTo(BehaviorResultDecision.Deliver));
        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(runtimeEntity), Is.EqualTo(beforeRuntime));
        Assert.That(entityManager.GetComponentData<BehaviorWaitRequest>(runtimeEntity), Is.EqualTo(beforeWait));
        Assert.That(entityManager.GetComponentData<BehaviorResult>(resultEntity), Is.EqualTo(beforeResult));
        Assert.That(entityManager.HasComponent<BehaviorResultConsumed>(resultEntity), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorResultClosed>(resultEntity), Is.False);
    }

    private BehaviorResultDecision Decide(
        Entity resultEntity,
        uint currentTick,
        out Entity runtimeEntity,
        out BehaviorWaitRequest wait,
        out BehaviorResultCloseReason closeReason)
    {
        var result = entityManager.GetComponentData<BehaviorResult>(resultEntity);
        return BehaviorResultRuntimePolicy.Decide(
            entityManager,
            resultEntity,
            result,
            currentTick,
            out runtimeEntity,
            out wait,
            out closeReason);
    }

    private Entity CreateRuntime(
        BehaviorRequestId requestId,
        BehaviorRuntimeState state,
        bool addWait,
        uint continuationDelay = 0)
    {
        var runtime = entityManager.CreateEntity();
        entityManager.AddComponentData(runtime, new BehaviorRuntime
        {
            Owner = Entity.Null,
            Anchor = Entity.Null,
            State = state
        });
        entityManager.AddComponentData(runtime, requestId.RuntimeId);

        if (addWait)
        {
            entityManager.AddComponentData(runtime, new BehaviorWaitRequest
            {
                RequestId = requestId,
                ResultContinuationDelayTicks = continuationDelay,
                RequestCreatedTick = 1
            });
        }

        return runtime;
    }

    private Entity CreateResult(BehaviorRequestId requestId, uint readyTick = 1)
    {
        var result = entityManager.CreateEntity();
        entityManager.AddComponentData(result, new BehaviorResult
        {
            RequestId = requestId,
            ClassId = BehaviorResultClasses.Succeeded,
            CreatedTick = 1,
            ReadyTick = readyTick
        });
        return result;
    }

    private static BehaviorRequestId CreateRequestId(uint localSequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 91 },
            LocalSequence = localSequence
        };
    }
}

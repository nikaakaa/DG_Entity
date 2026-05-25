using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;

public sealed class BehaviorProgramRuntimeFoundationTests
{
    private static readonly BehaviorRequestTypeId TestRequestType = new BehaviorRequestTypeId { Value = 1 };

    private World world;
    private EntityManager entityManager;
    private BehaviorStartRequestSystem startSystem;
    private BehaviorControlRequestSystem controlSystem;
    private BehaviorResultResolveSystem resultSystem;
    private BehaviorProgramRuntimeAdvanceSystem advanceSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorProgramRuntimeFoundationTests");
        entityManager = world.EntityManager;
        startSystem = world.CreateSystemManaged<BehaviorStartRequestSystem>();
        controlSystem = world.CreateSystemManaged<BehaviorControlRequestSystem>();
        resultSystem = world.CreateSystemManaged<BehaviorResultResolveSystem>();
        advanceSystem = world.CreateSystemManaged<BehaviorProgramRuntimeAdvanceSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void BehaviorProgramRuntime_StackLivesOnRuntimeEntity()
    {
        var owner = entityManager.CreateEntity();
        var definition = CreateDefinition(new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish });

        CreateStartRequest(owner, definition, 42);
        SetTick(0, TickPipelineFlags.BehaviorVm);
        startSystem.Update();

        var runtime = FindRuntime(42);

        Assert.That(entityManager.HasComponent<BehaviorStackFrame>(runtime), Is.True);
        Assert.That(entityManager.GetBuffer<BehaviorStackFrame>(runtime).Length, Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<BehaviorStackFrame>(owner), Is.False);
    }

    [Test]
    public void BehaviorProgramRuntime_OwnerCanHaveMultipleRuntimeStacks()
    {
        var owner = entityManager.CreateEntity();
        var definition = CreateDefinition(new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish });

        CreateStartRequest(owner, definition, 10);
        CreateStartRequest(owner, definition, 11);
        SetTick(0, TickPipelineFlags.BehaviorVm);
        startSystem.Update();

        var first = FindRuntime(10);
        var second = FindRuntime(11);

        Assert.That(first, Is.Not.EqualTo(second));
        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(first).Owner, Is.EqualTo(owner));
        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(second).Owner, Is.EqualTo(owner));
        Assert.That(entityManager.HasComponent<BehaviorStackFrame>(first), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorStackFrame>(second), Is.True);
    }

    [Test]
    public void BehaviorProgramRuntime_SameTickStepContinuesWithinBudget()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                8,
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.SameTick },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.SameTick },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            1);
        SetTick(0, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
    }

    [Test]
    public void BehaviorProgramRuntime_NextTickStepStopsCurrentTick()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.NextTick },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            1);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForTick));
        Assert.That(entityManager.GetBuffer<BehaviorStackFrame>(runtime)[0].StepIndex, Is.EqualTo(1));
        Assert.That(entityManager.GetComponentData<BehaviorWaitTick>(runtime).ResumeTick, Is.EqualTo(11));

        SetTick(11, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
    }

    [Test]
    public void BehaviorProgramRuntime_BudgetStopsInfiniteContinuation()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                2,
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.SameTick },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.SameTick },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.SameTick },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            1);
        SetTick(0, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Running));
        Assert.That(entityManager.GetBuffer<BehaviorStackFrame>(runtime)[0].StepIndex, Is.EqualTo(2));
    }

    [Test]
    public void BehaviorProgramRuntime_WaitTicksUsesSimulationTick()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitTicks,
                    WaitTicks = 2
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            1);
        SetTick(4, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForTick));
        Assert.That(entityManager.GetComponentData<BehaviorWaitTick>(runtime).ResumeTick, Is.EqualTo(6));

        SetTick(5, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForTick));

        SetTick(6, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
    }

    [Test]
    public void BehaviorProgramRuntime_RuntimeIdUsesStartRequestValue()
    {
        var owner = entityManager.CreateEntity();
        var definition = CreateDefinition(new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish });

        CreateStartRequest(owner, definition, 99);
        SetTick(0, TickPipelineFlags.BehaviorVm);
        startSystem.Update();

        var runtime = FindRuntime(99);

        Assert.That(entityManager.GetComponentData<BehaviorRuntimeId>(runtime).Value, Is.EqualTo(99));
    }

    [Test]
    public void BehaviorProgramRuntime_RequestIdUsesRuntimeLocalSequence()
    {
        var runtime = CreateRuntime(
            CreateDefinition(new BehaviorStep
            {
                AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                RequestTypeId = TestRequestType
            }),
            runtimeId: 7,
            nextSequence: 3);
        SetTick(12, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        var request = GetSingleBehaviorRequest();
        var sequence = entityManager.GetComponentData<BehaviorRequestSequence>(runtime);

        Assert.That(request.RequestId.RuntimeId.Value, Is.EqualTo(7));
        Assert.That(request.RequestId.LocalSequence, Is.EqualTo(3));
        Assert.That(request.CreatedTick, Is.EqualTo(12));
        Assert.That(sequence.Next, Is.EqualTo(4));
    }

    [Test]
    public void BehaviorProgramRuntime_RequestStepCreatesRequestAndWaits()
    {
        var runtime = CreateRuntime(
            CreateDefinition(new BehaviorStep
            {
                AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                RequestTypeId = TestRequestType,
                Priority = 9,
                Payload = 24
            }),
            7);
        SetTick(0, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        var request = GetSingleBehaviorRequest();

        Assert.That(request.Runtime, Is.EqualTo(runtime));
        Assert.That(request.Actor, Is.EqualTo(entityManager.GetComponentData<BehaviorRuntime>(runtime).Owner));
        Assert.That(request.Target, Is.EqualTo(Entity.Null));
        Assert.That(request.RequestTypeId.Value, Is.EqualTo(TestRequestType.Value));
        Assert.That(request.Priority, Is.EqualTo(9));
        Assert.That(request.Payload, Is.EqualTo(24));
        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
        Assert.That(entityManager.HasComponent<BehaviorWaitRequest>(runtime), Is.True);
    }

    [Test]
    public void BehaviorProgramRuntime_ResultResumeCanSameTickContinueWhenConfigured()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 0
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();
        CreateResult(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId, BehaviorResultKind.Succeeded);

        resultSystem.Update();
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
    }

    [Test]
    public void BehaviorProgramRuntime_ResultResolveRecordsMatchingLastResult()
    {
        const uint reasonId = 7;
        var runtime = CreateRuntime(
            CreateDefinition(new BehaviorStep
            {
                AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                ResultContinuationDelayTicks = 0
            }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();
        CreateResult(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId, BehaviorResultKind.Blocked, reasonId);

        resultSystem.Update();

        var lastResult = entityManager.GetComponentData<BehaviorLastResult>(runtime);
        Assert.That(lastResult.Kind, Is.EqualTo(BehaviorResultKind.Blocked));
        Assert.That(lastResult.ReasonId, Is.EqualTo(reasonId));
        Assert.That(lastResult.RequestId.LocalSequence, Is.EqualTo(0));
        Assert.That(lastResult.Tick, Is.EqualTo(3));
        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Running));
    }

    [Test]
    public void BehaviorProgramRuntime_LaterMatchingResultOverwritesLastResult()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 0
                },
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 0
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();
        CreateResult(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId, BehaviorResultKind.Blocked, 11);
        resultSystem.Update();
        advanceSystem.Update();
        CreateResult(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId, BehaviorResultKind.Rejected, 12);
        resultSystem.Update();

        var lastResult = entityManager.GetComponentData<BehaviorLastResult>(runtime);
        Assert.That(lastResult.Kind, Is.EqualTo(BehaviorResultKind.Rejected));
        Assert.That(lastResult.ReasonId, Is.EqualTo(12));
        Assert.That(lastResult.RequestId.LocalSequence, Is.EqualTo(1));
    }

    [Test]
    public void BehaviorProgramRuntime_BranchDoesNotClearLastResult()
    {
        var definition = CreateDefinition(
            new[]
            {
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.NextTick }
            },
            16,
            new BehaviorResultTransition
            {
                FromStepIndex = 0,
                ResultKind = BehaviorResultKind.Succeeded,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Exact,
                ReasonId = 0,
                NextStepIndex = 1
            });
        var runtime = CreateRuntime(definition, 7);
        entityManager.AddComponentData(runtime, new BehaviorLastResult
        {
            Kind = BehaviorResultKind.Succeeded,
            ReasonId = 0
        });
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorLastResult>(runtime), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorLastResult>(runtime).Kind, Is.EqualTo(BehaviorResultKind.Succeeded));
    }

    [Test]
    public void BehaviorProgramRuntime_NonSucceededResultCanReturnToProgramBranch()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 0
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();
        CreateResult(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId, BehaviorResultKind.Blocked);

        resultSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Running));
        Assert.That(entityManager.HasComponent<BehaviorWaitRequest>(runtime), Is.False);
    }

    [Test]
    public void BehaviorProgramRuntime_SucceededResultBranchesToConfiguredStep()
    {
        var definition = CreateDefinition(
            new[]
            {
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 0
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Fail },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }
            },
            16,
            new BehaviorResultTransition
            {
                FromStepIndex = 1,
                ResultKind = BehaviorResultKind.Succeeded,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Exact,
                ReasonId = 0,
                NextStepIndex = 3
            });
        var runtime = CreateRuntime(definition, 7);
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();
        CreateResult(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId, BehaviorResultKind.Succeeded);
        resultSystem.Update();
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
    }

    [Test]
    public void BehaviorProgramRuntime_BlockedResultBranchesToFallbackStep()
    {
        var definition = CreateDefinition(
            new[]
            {
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 0
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Fail },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }
            },
            16,
            new BehaviorResultTransition
            {
                FromStepIndex = 1,
                ResultKind = BehaviorResultKind.Blocked,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Exact,
                ReasonId = 0,
                NextStepIndex = 3
            });
        var runtime = CreateRuntime(definition, 7);
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();
        CreateResult(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId, BehaviorResultKind.Blocked);
        resultSystem.Update();
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
    }

    [Test]
    public void BehaviorProgramRuntime_RejectedResultBranchesToRecoveryStep()
    {
        var definition = CreateDefinition(
            new[]
            {
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 0
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Fail }
            },
            16,
            new BehaviorResultTransition
            {
                FromStepIndex = 1,
                ResultKind = BehaviorResultKind.Rejected,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Exact,
                ReasonId = 0,
                NextStepIndex = 3
            });
        var runtime = CreateRuntime(definition, 7);
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();
        CreateResult(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId, BehaviorResultKind.Rejected);
        resultSystem.Update();
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Failed));
    }

    [Test]
    public void BehaviorProgramRuntime_BranchMatchesExactReasonBeforeAnyReason()
    {
        var definition = CreateDefinition(
            new[]
            {
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Fail },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }
            },
            16,
            new BehaviorResultTransition
            {
                FromStepIndex = 0,
                ResultKind = BehaviorResultKind.Blocked,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Any,
                ReasonId = 0,
                NextStepIndex = 1
            },
            new BehaviorResultTransition
            {
                FromStepIndex = 0,
                ResultKind = BehaviorResultKind.Blocked,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Exact,
                ReasonId = 7,
                NextStepIndex = 2
            });
        var runtime = CreateRuntime(definition, 7);
        entityManager.AddComponentData(runtime, new BehaviorLastResult
        {
            Kind = BehaviorResultKind.Blocked,
            ReasonId = 7
        });
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
    }

    [Test]
    public void BehaviorProgramRuntime_ReasonIdZeroCanBeExactReason()
    {
        var definition = CreateDefinition(
            new[]
            {
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Fail }
            },
            16,
            new BehaviorResultTransition
            {
                FromStepIndex = 0,
                ResultKind = BehaviorResultKind.Blocked,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Exact,
                ReasonId = 0,
                NextStepIndex = 1
            });
        var runtime = CreateRuntime(definition, 7);
        entityManager.AddComponentData(runtime, new BehaviorLastResult
        {
            Kind = BehaviorResultKind.Blocked,
            ReasonId = 7
        });
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Failed));
    }

    [Test]
    public void BehaviorProgramRuntime_AnyReasonMatchesNonzeroReason()
    {
        var definition = CreateDefinition(
            new[]
            {
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }
            },
            16,
            new BehaviorResultTransition
            {
                FromStepIndex = 0,
                ResultKind = BehaviorResultKind.Blocked,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Any,
                ReasonId = 0,
                NextStepIndex = 1
            });
        var runtime = CreateRuntime(definition, 7);
        entityManager.AddComponentData(runtime, new BehaviorLastResult
        {
            Kind = BehaviorResultKind.Blocked,
            ReasonId = 7
        });
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
    }

    [Test]
    public void BehaviorProgramRuntime_UnmatchedBranchUsesConfiguredDefaultTarget()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult,
                    TargetStepIndex = 2,
                    BranchFallbackMode = BehaviorBranchFallbackMode.JumpToTarget
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Fail },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            7);
        entityManager.AddComponentData(runtime, new BehaviorLastResult
        {
            Kind = BehaviorResultKind.Failed,
            ReasonId = 9
        });
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
    }

    [Test]
    public void BehaviorProgramRuntime_MissingLastResultFailsBranchByDefault()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Failed));
    }

    [Test]
    public void BehaviorProgramRuntime_OutOfRangeBranchTargetFailsSafely()
    {
        var definition = CreateDefinition(
            new[]
            {
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }
            },
            16,
            new BehaviorResultTransition
            {
                FromStepIndex = 0,
                ResultKind = BehaviorResultKind.Succeeded,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Exact,
                ReasonId = 0,
                NextStepIndex = 2
            });
        var runtime = CreateRuntime(definition, 7);
        entityManager.AddComponentData(runtime, new BehaviorLastResult { Kind = BehaviorResultKind.Succeeded });
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Failed));
        AssertWorldFactsAreEmpty();
    }

    [Test]
    public void BehaviorProgramRuntime_JumpUpdatesOnlyCurrentStackFrameStepIndex()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                1,
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.Jump,
                    TargetStepIndex = 2
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Fail },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.NextTick }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        var frame = entityManager.GetBuffer<BehaviorStackFrame>(runtime)[0];
        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Running));
        Assert.That(frame.StepIndex, Is.EqualTo(2));
        Assert.That(frame.Program, Is.Not.EqualTo(Entity.Null));
        Assert.That(frame.ReturnStepIndex, Is.EqualTo(-1));
        Assert.That(frame.LocalBase, Is.EqualTo(0));
    }

    [Test]
    public void BehaviorProgramRuntime_BranchLoopIsRuntimeBudgetBounded()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                2,
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult,
                    TargetStepIndex = 0,
                    BranchFallbackMode = BehaviorBranchFallbackMode.JumpToTarget
                }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Running));
        Assert.That(entityManager.GetBuffer<BehaviorStackFrame>(runtime)[0].StepIndex, Is.EqualTo(0));
    }

    [Test]
    public void BehaviorProgramRuntime_JumpLoopIsWorldBudgetBounded()
    {
        CreateSettings(worldBudget: 1);
        var first = CreateRuntime(
            CreateDefinition(new BehaviorStep
            {
                AdvanceMode = BehaviorStepAdvanceMode.Jump,
                TargetStepIndex = 0
            }),
            7);
        var second = CreateRuntime(
            CreateDefinition(new BehaviorStep
            {
                AdvanceMode = BehaviorStepAdvanceMode.Jump,
                TargetStepIndex = 0
            }),
            8);
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(GetRuntimeState(first), Is.EqualTo(BehaviorRuntimeState.Running));
        Assert.That(GetRuntimeState(second), Is.EqualTo(BehaviorRuntimeState.Running));
    }

    [Test]
    public void BehaviorProgramRuntime_NonmatchingResultDoesNotPolluteNewRequestWait()
    {
        var runtime = CreateRuntime(
            CreateDefinition(new BehaviorStep
            {
                AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                ResultContinuationDelayTicks = 0
            }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();
        var wait = entityManager.GetComponentData<BehaviorWaitRequest>(runtime);
        CreateResult(new BehaviorRequestId
        {
            RuntimeId = wait.RequestId.RuntimeId,
            LocalSequence = wait.RequestId.LocalSequence + 1
        }, BehaviorResultKind.Failed, 5);

        resultSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
        Assert.That(entityManager.HasComponent<BehaviorLastResult>(runtime), Is.False);
    }

    [Test]
    public void BehaviorProgramRuntime_SameTickLifecycleResultDoesNotRecursiveResume()
    {
        var lifecycleSystem = world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>();
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 0
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();
        var requestEntity = GetSingleBehaviorRequestEntity();
        SetTerminal(requestEntity, BehaviorResultKind.Rejected, BehaviorRequestTerminalReason.ResolverFailed);
        lifecycleSystem.Update();
        resultSystem.Update();
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(0));

        SetTick(4, TickPipelineFlags.BehaviorVm);
        resultSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Running));
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(1));
    }

    [Test]
    public void BehaviorProgramRuntime_TickServiceGroupProcessesCurrentTickRequestButRecoversNextTick()
    {
        var serviceGroup = CreateBehaviorServiceGroup();
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 0
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);

        serviceGroup.Update();

        var requestEntity = GetSingleBehaviorRequestEntity();
        var result = GetSingleBehaviorResult();
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(requestEntity), Is.True);
        Assert.That(result.Reason.ToString(), Is.EqualTo(BehaviorResolveStatus.MissingStrategy.ToString()));
        Assert.That(result.ReadyTick, Is.EqualTo(4));
        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(0));

        SetTick(4, TickPipelineFlags.BehaviorVm);
        serviceGroup.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(1));
    }

    [Test]
    public void BehaviorProgramRuntime_ResultResumeWaitsWhenDelayIsOneTick()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 1
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();
        CreateResult(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId, BehaviorResultKind.Succeeded);

        resultSystem.Update();
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForTick));
        Assert.That(entityManager.GetComponentData<BehaviorWaitTick>(runtime).ResumeTick, Is.EqualTo(4));

        SetTick(4, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
    }

    [Test]
    public void BehaviorProgramRuntime_ResultResumeWaitsForConfiguredDelayTicks()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 3
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();
        CreateResult(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId, BehaviorResultKind.Succeeded);

        resultSystem.Update();
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForTick));
        Assert.That(entityManager.GetComponentData<BehaviorWaitTick>(runtime).ResumeTick, Is.EqualTo(6));

        SetTick(5, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForTick));

        SetTick(6, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
    }

    [Test]
    public void BehaviorProgramRuntime_ResultContinuationDelayDoesNotBypassReadyTick()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 0
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            7);
        SetTick(3, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();
        CreateResult(
            entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId,
            BehaviorResultKind.Succeeded,
            0,
            readyTick: 5);

        resultSystem.Update();
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(0));

        SetTick(5, TickPipelineFlags.BehaviorVm);
        resultSystem.Update();
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
        Assert.That(Count<BehaviorResultConsumed>(), Is.EqualTo(1));
    }

    [Test]
    public void BehaviorProgramRuntime_InterruptSetsInterrupted()
    {
        var runtime = CreateRuntime(
            CreateDefinition(new BehaviorStep
            {
                AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                ResultContinuationDelayTicks = 0
            }),
            7);
        SetTick(0, TickPipelineFlags.BehaviorVm);
        advanceSystem.Update();
        CreateControlRequest(runtime, BehaviorControlKind.Interrupt);
        CreateResult(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId, BehaviorResultKind.Succeeded);

        controlSystem.Update();
        resultSystem.Update();
        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Interrupted));
    }

    [Test]
    public void BehaviorProgramRuntime_DoesNotWriteWorldFactsDirectly()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
                    ResultContinuationDelayTicks = 0
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            7);
        SetTick(0, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();
        CreateResult(entityManager.GetComponentData<BehaviorWaitRequest>(runtime).RequestId, BehaviorResultKind.Succeeded);
        resultSystem.Update();
        advanceSystem.Update();

        Assert.That(Count<GridPosition>(), Is.EqualTo(0));
        Assert.That(Count<TreeChild>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<BodyMember>(), Is.EqualTo(0));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorProgramRuntime_BranchAndJumpDoNotWriteWorldFactsDirectly()
    {
        var runtime = CreateRuntime(
            CreateDefinition(
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.Jump,
                    TargetStepIndex = 1
                },
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult,
                    TargetStepIndex = 2,
                    BranchFallbackMode = BehaviorBranchFallbackMode.JumpToTarget
                },
                new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.Finish }),
            7);
        SetTick(0, TickPipelineFlags.BehaviorVm);

        advanceSystem.Update();

        Assert.That(GetRuntimeState(runtime), Is.EqualTo(BehaviorRuntimeState.Finished));
        AssertWorldFactsAreEmpty();
    }

    [Test]
    public void BehaviorProgramRuntimeDefinitionValidator_ReportsOutOfRangeTargets()
    {
        var definition = CreateDefinition(
            new[]
            {
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.Jump,
                    TargetStepIndex = 4
                },
                new BehaviorStep
                {
                    AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult,
                    BranchFallbackMode = BehaviorBranchFallbackMode.JumpToTarget,
                    TargetStepIndex = -1
                }
            },
            16,
            new BehaviorResultTransition
            {
                FromStepIndex = 4,
                ResultKind = BehaviorResultKind.Succeeded,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Exact,
                NextStepIndex = 0
            },
            new BehaviorResultTransition
            {
                FromStepIndex = 1,
                ResultKind = BehaviorResultKind.Succeeded,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Exact,
                NextStepIndex = 4
            });

        using var diagnostics = ValidateDefinition(definition);

        AssertHasDiagnostic(diagnostics, BehaviorDefinitionValidationCode.JumpTargetOutOfRange);
        AssertHasDiagnostic(diagnostics, BehaviorDefinitionValidationCode.BranchFallbackTargetOutOfRange);
        AssertHasDiagnostic(diagnostics, BehaviorDefinitionValidationCode.TransitionFromStepOutOfRange);
        AssertHasDiagnostic(diagnostics, BehaviorDefinitionValidationCode.TransitionNextStepOutOfRange);
    }

    [Test]
    public void BehaviorProgramRuntimeDefinitionValidator_ReportsDuplicateTransitions()
    {
        var definition = CreateDefinition(
            new[] { new BehaviorStep { AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult } },
            16,
            new BehaviorResultTransition
            {
                FromStepIndex = 0,
                ResultKind = BehaviorResultKind.Blocked,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Exact,
                ReasonId = 7,
                NextStepIndex = 0
            },
            new BehaviorResultTransition
            {
                FromStepIndex = 0,
                ResultKind = BehaviorResultKind.Blocked,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Exact,
                ReasonId = 7,
                NextStepIndex = 0
            },
            new BehaviorResultTransition
            {
                FromStepIndex = 0,
                ResultKind = BehaviorResultKind.Rejected,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Any,
                NextStepIndex = 0
            },
            new BehaviorResultTransition
            {
                FromStepIndex = 0,
                ResultKind = BehaviorResultKind.Rejected,
                ReasonMatchMode = BehaviorResultReasonMatchMode.Any,
                NextStepIndex = 0
            });

        using var diagnostics = ValidateDefinition(definition);

        AssertHasDiagnostic(diagnostics, BehaviorDefinitionValidationCode.DuplicateExactTransition);
        AssertHasDiagnostic(diagnostics, BehaviorDefinitionValidationCode.DuplicateAnyTransition);
    }

    [Test]
    public void BehaviorProgramRuntimeDefinitionValidator_ReportsInvalidBranchFallbackMode()
    {
        var definition = CreateDefinition(new BehaviorStep
        {
            AdvanceMode = BehaviorStepAdvanceMode.BranchOnLastResult,
            BranchFallbackMode = (BehaviorBranchFallbackMode)99
        });

        using var diagnostics = ValidateDefinition(definition);

        AssertHasDiagnostic(diagnostics, BehaviorDefinitionValidationCode.BranchMissingTransitionAndFallback);
        AssertWorldFactsAreEmpty();
    }

    [Test]
    public void BehaviorProgramRuntimeDefinitionValidator_ReportsContinuationDelayOnNonRequestStep()
    {
        var definition = CreateDefinition(new BehaviorStep
        {
            AdvanceMode = BehaviorStepAdvanceMode.SameTick,
            ResultContinuationDelayTicks = 1
        });

        using var diagnostics = ValidateDefinition(definition);

        AssertHasDiagnostic(diagnostics, BehaviorDefinitionValidationCode.ResultContinuationDelayOnNonRequestStep);
        AssertWorldFactsAreEmpty();
    }

    private Entity CreateDefinition(params BehaviorStep[] steps)
    {
        return CreateDefinition(steps, 16);
    }

    private Entity CreateDefinition(int runtimeBudget, params BehaviorStep[] steps)
    {
        return CreateDefinition(steps, runtimeBudget);
    }

    private Entity CreateDefinition(BehaviorStep[] steps, int runtimeBudget)
    {
        var definition = entityManager.CreateEntity();
        entityManager.AddComponentData(definition, new BehaviorDefinition
        {
            RuntimeMaxStepsPerTick = runtimeBudget
        });

        var buffer = entityManager.AddBuffer<BehaviorStep>(definition);

        for (int i = 0; i < steps.Length; i++)
        {
            buffer.Add(steps[i]);
        }

        return definition;
    }

    private Entity CreateDefinition(
        BehaviorStep[] steps,
        int runtimeBudget,
        params BehaviorResultTransition[] transitions)
    {
        var definition = CreateDefinition(steps, runtimeBudget);
        var buffer = entityManager.AddBuffer<BehaviorResultTransition>(definition);

        for (int i = 0; i < transitions.Length; i++)
        {
            buffer.Add(transitions[i]);
        }

        return definition;
    }

    private void CreateSettings(int worldBudget)
    {
        var settings = entityManager.CreateEntity();
        entityManager.AddComponentData(settings, new BehaviorProgramRuntimeSettings
        {
            WorldMaxBehaviorStepsPerTick = worldBudget,
            DefaultRuntimeMaxStepsPerTick = 16
        });
    }

    private NativeList<BehaviorDefinitionValidationDiagnostic> ValidateDefinition(Entity definition)
    {
        var diagnostics = new NativeList<BehaviorDefinitionValidationDiagnostic>(Allocator.Temp);
        BehaviorDefinitionValidator.Validate(entityManager, definition, diagnostics);
        return diagnostics;
    }

    private static void AssertHasDiagnostic(
        NativeList<BehaviorDefinitionValidationDiagnostic> diagnostics,
        BehaviorDefinitionValidationCode code)
    {
        for (int i = 0; i < diagnostics.Length; i++)
        {
            if (diagnostics[i].Code == code)
            {
                return;
            }
        }

        Assert.Fail($"Expected diagnostic {code}.");
    }

    private Entity CreateRuntime(Entity definition, ulong runtimeId, uint nextSequence = 0)
    {
        var owner = entityManager.CreateEntity();
        var runtime = entityManager.CreateEntity();
        entityManager.AddComponentData(runtime, new BehaviorRuntime
        {
            Owner = owner,
            Anchor = owner,
            State = BehaviorRuntimeState.Running
        });
        entityManager.AddComponentData(runtime, new BehaviorRuntimeId { Value = runtimeId });
        entityManager.AddComponentData(runtime, new BehaviorDefinitionRef { Definition = definition });
        entityManager.AddComponentData(runtime, new BehaviorRequestSequence { Next = nextSequence });
        entityManager.AddBuffer<BehaviorStackFrame>(runtime).Add(new BehaviorStackFrame
        {
            Program = definition,
            StepIndex = 0,
            ReturnStepIndex = -1,
            LocalBase = 0
        });
        return runtime;
    }

    private void CreateStartRequest(Entity owner, Entity definition, ulong runtimeId)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorStartRequest
        {
            Owner = owner,
            Anchor = owner,
            RuntimeId = new BehaviorRuntimeId { Value = runtimeId },
            Definition = definition
        });
    }

    private void CreateControlRequest(Entity runtime, BehaviorControlKind kind)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorControlRequest
        {
            Runtime = runtime,
            Kind = kind
        });
    }

    private void CreateResult(BehaviorRequestId requestId, BehaviorResultKind kind)
    {
        CreateResult(requestId, kind, 0);
    }

    private void CreateResult(BehaviorRequestId requestId, BehaviorResultKind kind, uint reasonId)
    {
        CreateResult(requestId, kind, reasonId, GetSimulationTick());
    }

    private void CreateResult(BehaviorRequestId requestId, BehaviorResultKind kind, uint reasonId, uint readyTick)
    {
        var result = entityManager.CreateEntity();
        entityManager.AddComponentData(result, new BehaviorResult
        {
            RequestId = requestId,
            Kind = kind,
            ReasonId = reasonId,
            Reason = new FixedString64Bytes(kind.ToString()),
            CreatedTick = GetSimulationTick(),
            ReadyTick = readyTick
        });
    }

    private void AssertWorldFactsAreEmpty()
    {
        Assert.That(Count<GridPosition>(), Is.EqualTo(0));
        Assert.That(Count<TreeChild>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<BodyMember>(), Is.EqualTo(0));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorGrantedTag>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorBlockedByTag>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorInterruptByTag>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRemovedTag>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
    }

    private TickServiceSystemGroup CreateBehaviorServiceGroup()
    {
        var serviceGroup = world.CreateSystemManaged<TickServiceSystemGroup>();
        serviceGroup.AddSystemToUpdateList(startSystem);
        serviceGroup.AddSystemToUpdateList(controlSystem);
        serviceGroup.AddSystemToUpdateList(resultSystem);
        serviceGroup.AddSystemToUpdateList(advanceSystem);
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRuntimeRequestDeclarationSystemGroup>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRequestGateSystemGroup>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorResolverDeclarationCountResetSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorResolverDeclarationValidationSystemGroup>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorPropagationResolverSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorResolverStrategySystemGroup>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorClaimCandidateBuildSystemGroup>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorClaimArbitrationSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRequestResultCleanupSystem>());
        serviceGroup.SortSystems();
        return serviceGroup;
    }

    private BehaviorRequest GetSingleBehaviorRequest()
    {
        return entityManager.GetComponentData<BehaviorRequest>(GetSingleBehaviorRequestEntity());
    }

    private BehaviorResult GetSingleBehaviorResult()
    {
        return entityManager.GetComponentData<BehaviorResult>(GetSingleEntity<BehaviorResult>());
    }

    private Entity GetSingleBehaviorRequestEntity()
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private Entity GetSingleEntity<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private void SetTerminal(
        Entity request,
        BehaviorResultKind resultKind,
        BehaviorRequestTerminalReason reason)
    {
        entityManager.AddComponentData(request, new BehaviorRequestTerminal
        {
            ResultKind = resultKind,
            Reason = reason,
            ResultEmitted = 0,
            TerminalTick = GetSimulationTick()
        });
    }

    private Entity FindRuntime(ulong runtimeId)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRuntimeId));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            if (entityManager.GetComponentData<BehaviorRuntimeId>(entities[i]).Value == runtimeId)
            {
                return entities[i];
            }
        }

        Assert.Fail($"Runtime {runtimeId} was not created.");
        return Entity.Null;
    }

    private void SetTick(uint value, TickPipelineFlags flags)
    {
        SetSingleton(new SimulationTick { Value = value });
        SetSingleton(new TickPipelineEvent { Flags = flags, SourceId = 1 });
    }

    private uint GetSimulationTick()
    {
        using var query = entityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return entityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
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

        using var entities = query.ToEntityArray(Allocator.Temp);
        entityManager.SetComponentData(entities[0], value);
    }

    private BehaviorRuntimeState GetRuntimeState(Entity runtime)
    {
        return entityManager.GetComponentData<BehaviorRuntime>(runtime).State;
    }

    private int Count<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }
}


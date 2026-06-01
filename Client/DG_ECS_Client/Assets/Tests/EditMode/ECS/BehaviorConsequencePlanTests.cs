using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BehaviorConsequencePlanTests
{
    private static readonly BehaviorRequestTypeId TestRequestType = BehaviorMovePushRequestTypes.MoveRequest;

    private World world;
    private EntityManager entityManager;
    private BehaviorConsequenceRequestReadySystem consequenceReadySystem;
    private BehaviorMovePushMovementContributionSystem contributionSystem;
    private BehaviorMovementContributionReducerSystem reducerSystem;
    private BehaviorMovementSolveSystem solveSystem;
    private BehaviorMovementPlanBuildSystem planBuildSystem;
    private BehaviorPlanArbitrationSystem arbitrationSystem;
    private BehaviorGridPositionCommitSystem commitSystem;
    private BehaviorRequestResultLifecycleSystem lifecycleSystem;
    private GridSpatialIndexBuildSystem gridSpatialIndexSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorConsequencePlanTests");
        entityManager = world.EntityManager;
        consequenceReadySystem = world.CreateSystemManaged<BehaviorConsequenceRequestReadySystem>();
        contributionSystem = world.CreateSystemManaged<BehaviorMovePushMovementContributionSystem>();
        reducerSystem = world.CreateSystemManaged<BehaviorMovementContributionReducerSystem>();
        solveSystem = world.CreateSystemManaged<BehaviorMovementSolveSystem>();
        planBuildSystem = world.CreateSystemManaged<BehaviorMovementPlanBuildSystem>();
        arbitrationSystem = world.CreateSystemManaged<BehaviorPlanArbitrationSystem>();
        commitSystem = world.CreateSystemManaged<BehaviorGridPositionCommitSystem>();
        lifecycleSystem = world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>();
        gridSpatialIndexSystem = world.CreateSystemManaged<GridSpatialIndexBuildSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void BehaviorConsequencePlan_DataExpressesMultiEffectRequestPlan()
    {
        var requestId = CreateRequestId(1);
        var request = CreateRequest(requestId, priority: 7);
        var target = CreateGridEntity(new int2(1, 1), stableId: 1);
        var planId = AddPlan(request, requestId, BehaviorConsequencePlanStatus.Proposed, priority: 7, stableSortKey: 2);
        AddEffect(request, planId, target, new int2(1, 1), new int2(2, 1));

        var plan = entityManager.GetBuffer<BehaviorConsequencePlan>(request)[0];
        var effect = entityManager.GetBuffer<BehaviorGridDisplacementEffect>(request)[0];
        var conflictKeys = entityManager.GetBuffer<BehaviorPlanConflictKey>(request);

        Assert.That(plan.RequestId.LocalSequence, Is.EqualTo(requestId.LocalSequence));
        Assert.That(plan.PlanKindId.Value, Is.EqualTo(BehaviorMovementGridPlanStaticIds.GridDisplacementPlan.Value));
        Assert.That(plan.Status, Is.EqualTo(BehaviorConsequencePlanStatus.Proposed));
        Assert.That(plan.Priority, Is.EqualTo(7));
        Assert.That(effect.Target, Is.EqualTo(target));
        Assert.That(effect.FromCell, Is.EqualTo(new int2(1, 1)));
        Assert.That(effect.ToCell, Is.EqualTo(new int2(2, 1)));
        Assert.That(conflictKeys.Length, Is.EqualTo(3));
        Assert.That(conflictKeys[0].KeyKindId.Value, Is.EqualTo(BehaviorMovementGridPlanStaticIds.WriteGridPositionKey.Value));
        Assert.That(conflictKeys[1].KeyKindId.Value, Is.EqualTo(BehaviorMovementGridPlanStaticIds.OccupyGridCellKey.Value));
        Assert.That(conflictKeys[2].KeyKindId.Value, Is.EqualTo(BehaviorMovementGridPlanStaticIds.MoveTargetKey.Value));
        Assert.That(conflictKeys[0].TargetEntity, Is.EqualTo(target));
        Assert.That(conflictKeys[1].TargetCell, Is.EqualTo(new int2(2, 1)));
        Assert.That(conflictKeys[2].TargetEntity, Is.EqualTo(target));
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(1, 1)));
    }

    [Test]
    public void BehaviorConsequencePlan_RequestWithoutAcceptedIntentCanGeneratePlan()
    {
        var requestId = CreateRequestId(2);
        var first = CreateGridEntity(new int2(0, 0), stableId: 1);
        var second = CreateGridEntity(new int2(1, 0), stableId: 2);
        var body = CreateRigidBody(first, second);
        var request = CreateRequest(requestId);
        AddResolvedBody(request, body, first, second);
        AddGridDisplacementInput(request, new int2(1, 0));
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        RunMovementResolve();

        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.True);
        Assert.That(entityManager.GetBuffer<BehaviorGridDisplacementEffect>(request).Length, Is.EqualTo(2));
        Assert.That(entityManager.GetBuffer<BehaviorPlanConflictKey>(request).Length, Is.EqualTo(6));
        Assert.That(entityManager.GetComponentData<GridPosition>(first).Value, Is.EqualTo(new int2(0, 0)));
    }

    [Test]
    public void BehaviorConsequencePlan_RigidBodyDisplacementCreatesEffectPerMember()
    {
        var requestId = CreateRequestId(3);
        var first = CreateGridEntity(new int2(0, 0), stableId: 1);
        var second = CreateGridEntity(new int2(1, 0), stableId: 2);
        var body = CreateRigidBody(first, second);
        var request = CreateRequest(requestId, priority: 5);
        AddResolvedBody(request, body, first, second);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();
        AddGridDisplacementInput(request, new int2(1, 0));

        RunMovementResolve();

        var plans = entityManager.GetBuffer<BehaviorConsequencePlan>(request);
        var effects = entityManager.GetBuffer<BehaviorGridDisplacementEffect>(request);
        var conflictKeys = entityManager.GetBuffer<BehaviorPlanConflictKey>(request);
        Assert.That(plans.Length, Is.EqualTo(1));
        Assert.That(effects.Length, Is.EqualTo(2));
        Assert.That(conflictKeys.Length, Is.EqualTo(6));
        Assert.That(plans[0].Priority, Is.EqualTo(5));
        Assert.That(plans[0].StableSortKey, Is.EqualTo(requestId.Value));
        Assert.That(effects[0].FromCell, Is.EqualTo(new int2(0, 0)));
        Assert.That(effects[0].ToCell, Is.EqualTo(new int2(1, 0)));
        Assert.That(effects[1].FromCell, Is.EqualTo(new int2(1, 0)));
        Assert.That(effects[1].ToCell, Is.EqualTo(new int2(2, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(first).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(second).Value, Is.EqualTo(new int2(1, 0)));
    }

    [Test]
    public void BehaviorConsequencePlan_MovementStagesProduceOnlyTheirApprovedOutputs()
    {
        var requestId = CreateRequestId(42);
        var first = CreateGridEntity(new int2(0, 0), stableId: 1);
        var second = CreateGridEntity(new int2(1, 0), stableId: 2);
        var body = CreateRigidBody(first, second);
        var request = CreateRequest(requestId);
        AddResolvedBody(request, body, first, second);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();
        AddGridDisplacementInput(request, new int2(1, 0));

        consequenceReadySystem.Update();
        contributionSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(body), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorMovementReduction>(body), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorMovementSolveOutcome>(body), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);

        reducerSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorMovementReduction>(body), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorMovementSolveOutcome>(body), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);

        solveSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorMovementSolveOutcome>(body), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);

        planBuildSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorGridDisplacementEffect>(request), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorPlanConflictKey>(request), Is.True);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(entityManager.GetComponentData<GridPosition>(first).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(second).Value, Is.EqualTo(new int2(1, 0)));
    }

    [Test]
    public void BehaviorMovementPlanDraftBuilder_CreatesEffectsAndSourcesWithoutWritingEcs()
    {
        using var members = new NativeArray<BehaviorMovementPlanDraftMemberInput>(
            new[]
            {
                new BehaviorMovementPlanDraftMemberInput
                {
                    Member = new Entity { Index = 510, Version = 1 },
                    FromCell = new int2(0, 0),
                    ToCell = new int2(1, 0),
                    IsAvailable = 1,
                    HasGridPosition = 1
                },
                new BehaviorMovementPlanDraftMemberInput
                {
                    Member = new Entity { Index = 511, Version = 1 },
                    FromCell = new int2(0, 1),
                    ToCell = new int2(1, 1),
                    IsAvailable = 1,
                    HasGridPosition = 1
                }
            },
            Allocator.Temp);
        using var sources = new NativeList<BehaviorMovementPlanDraftSource>(Allocator.Temp);
        using var effects = new NativeList<BehaviorMovementPlanDraftEffect>(Allocator.Temp);
        var request = new Entity { Index = 500, Version = 1 };
        var associated = new Entity { Index = 501, Version = 1 };
        var requestId = CreateRequestId(120);
        var associatedId = CreateRequestId(121);
        sources.Add(new BehaviorMovementPlanDraftSource
        {
            SourceRequestId = associatedId,
            SourceRequestEntity = associated,
            SourceRole = BehaviorConsequencePlanSourceRole.Associated
        });

        var result = BehaviorMovementPlanDraftBuilder.Build(
            new BehaviorMovementPlanDraftInput
            {
                PlanRequestId = requestId,
                PlanRequestEntity = request,
                Tick = 300
            },
            members,
            sources,
            effects);

        Assert.That(result.Status, Is.EqualTo(BehaviorMovementPlanDraftStatus.Created));
        Assert.That(effects.Length, Is.EqualTo(2));
        Assert.That(effects[0].FromCell, Is.EqualTo(new int2(0, 0)));
        Assert.That(effects[1].ToCell, Is.EqualTo(new int2(1, 1)));
        Assert.That(sources.Length, Is.EqualTo(1));
        Assert.That(sources[0].SourceRequestEntity, Is.EqualTo(associated));
        Assert.That(sources[0].SourceRole, Is.EqualTo(BehaviorConsequencePlanSourceRole.Associated));
    }

    [Test]
    public void BehaviorMovementPlanDraftBuilder_MissingMemberGridPositionFailsWithoutEffects()
    {
        using var members = new NativeArray<BehaviorMovementPlanDraftMemberInput>(
            new[]
            {
                new BehaviorMovementPlanDraftMemberInput
                {
                    Member = new Entity { Index = 519, Version = 1 },
                    FromCell = new int2(0, 0),
                    ToCell = new int2(1, 0),
                    IsAvailable = 1,
                    HasGridPosition = 1
                },
                new BehaviorMovementPlanDraftMemberInput
                {
                    Member = new Entity { Index = 520, Version = 1 },
                    IsAvailable = 1,
                    HasGridPosition = 0
                }
            },
            Allocator.Temp);
        using var sources = new NativeList<BehaviorMovementPlanDraftSource>(Allocator.Temp);
        using var effects = new NativeList<BehaviorMovementPlanDraftEffect>(Allocator.Temp);
        effects.Add(new BehaviorMovementPlanDraftEffect
        {
            Target = new Entity { Index = 518, Version = 1 },
            FromCell = new int2(-1, 0),
            ToCell = new int2(0, 0)
        });

        var result = BehaviorMovementPlanDraftBuilder.Build(
            new BehaviorMovementPlanDraftInput
            {
                PlanRequestId = CreateRequestId(122),
                PlanRequestEntity = new Entity { Index = 521, Version = 1 },
                Tick = 301
            },
            members,
            sources,
            effects);

        Assert.That(result.Status, Is.EqualTo(BehaviorMovementPlanDraftStatus.MissingMemberGridPosition));
        Assert.That(effects.Length, Is.EqualTo(0));
        Assert.That(sources.Length, Is.EqualTo(0));
    }

    [Test]
    public void BehaviorConsequencePlan_OwnOldCellDoesNotBlockRigidDisplacement()
    {
        var requestId = CreateRequestId(4);
        var first = CreateGridEntity(new int2(0, 0), stableId: 1);
        var second = CreateGridEntity(new int2(1, 0), stableId: 2);
        var body = CreateRigidBody(first, second);
        var request = CreateRequest(requestId);
        AddResolvedBody(request, body, first, second);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();
        AddGridDisplacementInput(request, new int2(1, 0));

        RunMovementResolve();

        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(entityManager.GetBuffer<BehaviorGridDisplacementEffect>(request).Length, Is.EqualTo(2));
        Assert.That(entityManager.GetBuffer<BehaviorPlanConflictKey>(request).Length, Is.EqualTo(6));
    }

    [Test]
    public void BehaviorConsequencePlan_ExternalBlockerMarksBlockedTerminal()
    {
        var requestId = CreateRequestId(5);
        var first = CreateGridEntity(new int2(0, 0), stableId: 1);
        var second = CreateGridEntity(new int2(1, 0), stableId: 2);
        var body = CreateRigidBody(first, second);
        var blocker = CreateGridEntity(new int2(2, 0), stableId: 3);
        var request = CreateRequest(requestId);
        AddResolvedBody(request, body, first, second);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();
        AddGridDisplacementInput(request, new int2(1, 0));

        RunMovementResolve();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceBlocked));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("ExternalGridBlocker"));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.GetComponentData<GridPosition>(blocker).Value, Is.EqualTo(new int2(2, 0)));
    }

    [Test]
    public void BehaviorConsequencePlan_MissingDirectionMarksFailedTerminal()
    {
        var requestId = CreateRequestId(6);
        var member = CreateGridEntity(new int2(0, 0), stableId: 1);
        var body = CreateRigidBody(member);
        var request = CreateRequest(requestId);
        AddResolvedBody(request, body, member);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        RunMovementResolve();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceFailed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("MissingDirection"));
    }

    [Test]
    public void BehaviorConsequencePlan_RequestEnvelopeDoesNotProvideDirection()
    {
        var requestId = CreateRequestId(35);
        var member = CreateGridEntity(new int2(0, 0), stableId: 1);
        var body = CreateRigidBody(member);
        var request = CreateRequest(requestId);
        AddResolvedBody(request, body, member);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        RunMovementResolve();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceFailed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("MissingDirection"));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorGridDisplacementEffect>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorPlanConflictKey>(request), Is.False);
    }

    [Test]
    public void BehaviorConsequencePlan_MissingMemberGridPositionMarksFailedTerminal()
    {
        var requestId = CreateRequestId(7);
        var member = entityManager.CreateEntity();
        entityManager.AddComponentData(member, new GridPresenceTag());
        entityManager.AddComponentData(member, new GridBlockerTag());
        entityManager.AddComponentData(member, new StableEntityId { Value = 1 });
        var body = CreateRigidBody(member);
        var request = CreateRequest(requestId);
        AddResolvedBody(request, body, member);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();
        AddGridDisplacementInput(request, new int2(1, 0));

        RunMovementResolve();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceFailed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("MissingMemberGridPosition"));
    }

    [Test]
    public void BehaviorConsequencePlan_ArbitrationDeciderAcceptsNonConflictingInputs()
    {
        using var inputs = new NativeList<BehaviorPlanArbitrationInput>(Allocator.Temp);
        using var conflictKeys = new NativeList<BehaviorPlanArbitrationConflictKey>(Allocator.Temp);
        var firstId = CreateRequestId(101);
        var secondId = CreateRequestId(102);
        var firstRequest = new Entity { Index = 101, Version = 1 };
        var secondRequest = new Entity { Index = 102, Version = 1 };
        var firstTarget = new Entity { Index = 201, Version = 1 };
        var secondTarget = new Entity { Index = 202, Version = 1 };
        var firstPlanId = AddArbitrationInput(inputs, firstRequest, firstId, priority: 1, stableSortKey: 1);
        var secondPlanId = AddArbitrationInput(inputs, secondRequest, secondId, priority: 1, stableSortKey: 2);
        AddArbitrationKey(conflictKeys, 0, firstPlanId, BehaviorMovementGridPlanStaticIds.WriteGridPositionKey, firstTarget, default);
        AddArbitrationKey(conflictKeys, 1, secondPlanId, BehaviorMovementGridPlanStaticIds.WriteGridPositionKey, secondTarget, default);

        using var decisions = BehaviorPlanArbitrationDecider.Decide(inputs.AsArray(), conflictKeys.AsArray(), Allocator.Temp);

        Assert.That(decisions.Length, Is.EqualTo(2));
        Assert.That(decisions[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
        Assert.That(decisions[1].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
    }

    [Test]
    public void BehaviorConsequencePlan_ArbitrationDeciderSelectsDeterministicConflictWinner()
    {
        using var inputs = new NativeList<BehaviorPlanArbitrationInput>(Allocator.Temp);
        using var conflictKeys = new NativeList<BehaviorPlanArbitrationConflictKey>(Allocator.Temp);
        var highId = CreateRequestId(103);
        var lowId = CreateRequestId(104);
        var target = new Entity { Index = 203, Version = 1 };
        var highPlanId = AddArbitrationInput(inputs, new Entity { Index = 103, Version = 1 }, highId, priority: 5, stableSortKey: 9);
        var lowPlanId = AddArbitrationInput(inputs, new Entity { Index = 104, Version = 1 }, lowId, priority: 1, stableSortKey: 1);
        AddArbitrationKey(conflictKeys, 0, highPlanId, BehaviorMovementGridPlanStaticIds.WriteGridPositionKey, target, default);
        AddArbitrationKey(conflictKeys, 1, lowPlanId, BehaviorMovementGridPlanStaticIds.WriteGridPositionKey, target, default);

        using var decisions = BehaviorPlanArbitrationDecider.Decide(inputs.AsArray(), conflictKeys.AsArray(), Allocator.Temp);

        Assert.That(decisions[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
        Assert.That(decisions[1].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Rejected));
        Assert.That(decisions[1].Detail.ConflictKind, Is.EqualTo(BehaviorPlanConflictKind.TargetEntity));
        Assert.That(decisions[1].Detail.ConflictingTarget, Is.EqualTo(target));
        Assert.That(decisions[1].Detail.PlanId.LocalSequence, Is.EqualTo(lowPlanId.LocalSequence));
    }

    [Test]
    public void BehaviorConsequencePlan_ArbitrationDeciderRejectsSamePlanDuplicateTargetCell()
    {
        using var inputs = new NativeList<BehaviorPlanArbitrationInput>(Allocator.Temp);
        using var conflictKeys = new NativeList<BehaviorPlanArbitrationConflictKey>(Allocator.Temp);
        var requestId = CreateRequestId(207);
        var request = new Entity { Index = 207, Version = 1 };
        var planId = AddArbitrationInput(inputs, request, requestId, priority: 1, stableSortKey: 1);
        AddArbitrationKey(conflictKeys, 0, planId, BehaviorMovementGridPlanStaticIds.OccupyGridCellKey, Entity.Null, new int2(4, 3));
        AddArbitrationKey(conflictKeys, 0, planId, BehaviorMovementGridPlanStaticIds.OccupyGridCellKey, Entity.Null, new int2(4, 3));

        using var decisions = BehaviorPlanArbitrationDecider.Decide(inputs.AsArray(), conflictKeys.AsArray(), Allocator.Temp);

        Assert.That(decisions.Length, Is.EqualTo(1));
        Assert.That(decisions[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Rejected));
        Assert.That(decisions[0].Detail.ConflictKind, Is.EqualTo(BehaviorPlanConflictKind.TargetCell));
        Assert.That(decisions[0].Detail.ConflictingCell, Is.EqualTo(new int2(4, 3)));
    }

    [Test]
    public void BehaviorConsequencePlan_ArbitrationKeysUseFactAndEffectIds()
    {
        using var inputs = new NativeList<BehaviorPlanArbitrationInput>(Allocator.Temp);
        using var conflictKeys = new NativeList<BehaviorPlanArbitrationConflictKey>(Allocator.Temp);
        var firstId = CreateRequestId(205);
        var secondId = CreateRequestId(206);
        var target = new Entity { Index = 303, Version = 1 };
        var firstPlanId = AddArbitrationInput(inputs, new Entity { Index = 205, Version = 1 }, firstId, priority: 1, stableSortKey: 1);
        var secondPlanId = AddArbitrationInput(inputs, new Entity { Index = 206, Version = 1 }, secondId, priority: 1, stableSortKey: 2);
        AddArbitrationKey(conflictKeys, 0, firstPlanId, BehaviorMovementGridPlanStaticIds.WriteGridPositionKey, target, default);
        AddArbitrationKey(
            conflictKeys,
            1,
            secondPlanId,
            BehaviorMovementGridPlanStaticIds.WriteGridPositionKey,
            target,
            default,
            BehaviorMovementGridPlanStaticIds.MoveTargetEffect);

        using var decisions = BehaviorPlanArbitrationDecider.Decide(inputs.AsArray(), conflictKeys.AsArray(), Allocator.Temp);

        Assert.That(decisions[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
        Assert.That(decisions[1].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
    }

    [Test]
    public void BehaviorConsequencePlan_ArbitrationDeciderRejectsSameRequestMultiplePlans()
    {
        using var inputs = new NativeList<BehaviorPlanArbitrationInput>(Allocator.Temp);
        using var conflictKeys = new NativeList<BehaviorPlanArbitrationConflictKey>(Allocator.Temp);
        var requestId = CreateRequestId(105);
        var requestEntity = new Entity { Index = 105, Version = 1 };
        AddArbitrationInput(inputs, requestEntity, requestId, priority: 1, stableSortKey: 1, localPlanSequence: 1);
        AddArbitrationInput(inputs, requestEntity, requestId, priority: 1, stableSortKey: 1, localPlanSequence: 2);

        using var decisions = BehaviorPlanArbitrationDecider.Decide(inputs.AsArray(), conflictKeys.AsArray(), Allocator.Temp);

        Assert.That(decisions.Length, Is.EqualTo(2));
        Assert.That(decisions[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Rejected));
        Assert.That(decisions[1].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Rejected));
        Assert.That(decisions[0].Detail.ConflictKind, Is.EqualTo(BehaviorPlanConflictKind.MultiplePlansForRequest));
        Assert.That(decisions[1].Detail.ConflictKind, Is.EqualTo(BehaviorPlanConflictKind.MultiplePlansForRequest));
    }

    [Test]
    public void BehaviorConsequencePlan_ArbitrationAcceptsNonConflictingPlans()
    {
        var firstId = CreateRequestId(8);
        var secondId = CreateRequestId(9);
        var firstTarget = CreateGridEntity(new int2(0, 0), stableId: 1);
        var secondTarget = CreateGridEntity(new int2(4, 0), stableId: 2);
        var first = CreateRequest(firstId);
        var second = CreateRequest(secondId);
        AddGeneratedPlan(first, firstId, firstTarget, new int2(0, 0), new int2(1, 0), priority: 1, stableSortKey: 1);
        AddGeneratedPlan(second, secondId, secondTarget, new int2(4, 0), new int2(5, 0), priority: 1, stableSortKey: 2);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(first)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(second)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(first), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(second), Is.False);
    }

    [Test]
    public void BehaviorConsequencePlan_SameTargetConflictSelectsDeterministicWinner()
    {
        var target = CreateGridEntity(new int2(0, 0), stableId: 1);
        var highId = CreateRequestId(10);
        var lowId = CreateRequestId(11);
        var high = CreateRequest(highId, priority: 5);
        var low = CreateRequest(lowId, priority: 1);
        AddGeneratedPlan(high, highId, target, new int2(0, 0), new int2(1, 0), priority: 5, stableSortKey: 2);
        AddGeneratedPlan(low, lowId, target, new int2(0, 0), new int2(0, 1), priority: 1, stableSortKey: 1);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(high)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(low)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Rejected));
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(low);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Rejected));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.PlanRejected));
        Assert.That(terminal.Detail.ToString().StartsWith("PlanConflict:TargetEntity"), Is.True);
    }

    [Test]
    public void BehaviorConsequencePlan_RejectedReductionPlanRejectsAssociatedSources()
    {
        var target = CreateGridEntity(new int2(0, 0), stableId: 1);
        var winnerId = CreateRequestId(36);
        var loserId = CreateRequestId(37);
        var sourceId = CreateRequestId(38);
        var winner = CreateRequest(winnerId, priority: 2);
        var loser = CreateRequest(loserId, priority: 1);
        var source = CreateRequest(sourceId, priority: 1);
        var winnerPlanId = AddPlan(winner, winnerId, BehaviorConsequencePlanStatus.Proposed, priority: 2, stableSortKey: 1);
        var loserPlanId = AddPlan(loser, loserId, BehaviorConsequencePlanStatus.Proposed, priority: 1, stableSortKey: 1);
        AddEffect(winner, winnerPlanId, target, new int2(0, 0), new int2(1, 0));
        AddEffect(loser, loserPlanId, target, new int2(0, 0), new int2(0, 1));
        AddPlanSource(loser, loserPlanId, loserId, loserId, loser, BehaviorConsequencePlanSourceRole.Representative);
        AddPlanSource(loser, loserPlanId, loserId, sourceId, source, BehaviorConsequencePlanSourceRole.Associated);
        entityManager.AddComponentData(winner, new BehaviorConsequencePlanGenerated { Tick = 10 });
        entityManager.AddComponentData(loser, new BehaviorConsequencePlanGenerated { Tick = 10 });
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(loser)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Rejected));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(loser).ReasonId, Is.EqualTo(BehaviorResultReasons.PlanRejected));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(source).ReasonId, Is.EqualTo(BehaviorResultReasons.PlanRejected));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorConsequencePlan_RejectedReductionPlanDoesNotOverwriteTerminalSource()
    {
        var target = CreateGridEntity(new int2(0, 0), stableId: 1);
        var winnerId = CreateRequestId(39);
        var loserId = CreateRequestId(40);
        var sourceId = CreateRequestId(41);
        var winner = CreateRequest(winnerId, priority: 2);
        var loser = CreateRequest(loserId, priority: 1);
        var source = CreateRequest(sourceId, priority: 1);
        var winnerPlanId = AddPlan(winner, winnerId, BehaviorConsequencePlanStatus.Proposed, priority: 2, stableSortKey: 1);
        var loserPlanId = AddPlan(loser, loserId, BehaviorConsequencePlanStatus.Proposed, priority: 1, stableSortKey: 1);
        AddEffect(winner, winnerPlanId, target, new int2(0, 0), new int2(1, 0));
        AddEffect(loser, loserPlanId, target, new int2(0, 0), new int2(0, 1));
        AddPlanSource(loser, loserPlanId, loserId, sourceId, source, BehaviorConsequencePlanSourceRole.Associated);
        entityManager.AddComponentData(source, new BehaviorRequestTerminal
        {
            ResultClassId = BehaviorResultClasses.Failed,
            ReasonId = BehaviorResultReasons.ResolverFailed,
            Detail = new FixedString64Bytes("AlreadyTerminal"),
            ResultEmitted = 0,
            TerminalTick = 9
        });
        entityManager.AddComponentData(winner, new BehaviorConsequencePlanGenerated { Tick = 10 });
        entityManager.AddComponentData(loser, new BehaviorConsequencePlanGenerated { Tick = 10 });
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(source);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ResolverFailed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("AlreadyTerminal"));
    }

    [Test]
    public void BehaviorConsequencePlan_SameTargetCellConflictSelectsStableWinner()
    {
        var firstTarget = CreateGridEntity(new int2(0, 0), stableId: 1);
        var secondTarget = CreateGridEntity(new int2(0, 1), stableId: 2);
        var firstId = CreateRequestId(12);
        var secondId = CreateRequestId(13);
        var first = CreateRequest(firstId, priority: 3);
        var second = CreateRequest(secondId, priority: 3);
        AddGeneratedPlan(first, firstId, firstTarget, new int2(0, 0), new int2(1, 0), priority: 3, stableSortKey: 1);
        AddGeneratedPlan(second, secondId, secondTarget, new int2(0, 1), new int2(1, 0), priority: 3, stableSortKey: 9);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(first)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(second)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Rejected));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(second).Detail.ToString(), Is.EqualTo("PlanConflict:Cell:1,0"));
    }

    [Test]
    public void BehaviorConsequencePlan_SamePlanDuplicateTargetCellRejectsRequest()
    {
        var firstTarget = CreateGridEntity(new int2(0, 0), stableId: 1);
        var secondTarget = CreateGridEntity(new int2(0, 1), stableId: 2);
        var requestId = CreateRequestId(42);
        var request = CreateRequest(requestId, priority: 1);
        var planId = AddPlan(request, requestId, BehaviorConsequencePlanStatus.Proposed, priority: 1, stableSortKey: 1);
        AddEffect(request, planId, firstTarget, new int2(0, 0), new int2(1, 0));
        AddEffect(request, planId, secondTarget, new int2(0, 1), new int2(1, 0));
        entityManager.AddComponentData(request, new BehaviorConsequencePlanGenerated { Tick = 10 });
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(request)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Rejected));
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Rejected));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.PlanRejected));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("PlanConflict:Cell:1,0"));
    }

    [Test]
    public void BehaviorConsequencePlan_MoveTargetConflictSelectsDeterministicWinner()
    {
        var target = CreateGridEntity(new int2(0, 0), stableId: 1);
        var firstId = CreateRequestId(31);
        var secondId = CreateRequestId(32);
        var first = CreateRequest(firstId, priority: 2);
        var second = CreateRequest(secondId, priority: 1);
        var firstPlanId = AddPlan(first, firstId, BehaviorConsequencePlanStatus.Proposed, priority: 2, stableSortKey: 1);
        var secondPlanId = AddPlan(second, secondId, BehaviorConsequencePlanStatus.Proposed, priority: 1, stableSortKey: 1);
        AddEffect(first, firstPlanId, target, new int2(0, 0), new int2(1, 0), addKeys: false);
        AddEffect(second, secondPlanId, target, new int2(2, 0), new int2(3, 0), addKeys: false);
        AddConflictKey(first, firstPlanId, BehaviorMovementGridPlanStaticIds.MoveTargetKey, target, default);
        AddConflictKey(second, secondPlanId, BehaviorMovementGridPlanStaticIds.MoveTargetKey, target, default);
        entityManager.AddComponentData(first, new BehaviorConsequencePlanGenerated { Tick = 10 });
        entityManager.AddComponentData(second, new BehaviorConsequencePlanGenerated { Tick = 10 });
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(first)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(second)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Rejected));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(second).Detail.ToString().StartsWith("PlanConflict:TargetEntity"), Is.True);
    }

    [Test]
    public void BehaviorConsequencePlan_ArbitrationUsesConflictKeysNotEffectGuessing()
    {
        var firstTarget = CreateGridEntity(new int2(0, 0), stableId: 1);
        var secondTarget = CreateGridEntity(new int2(0, 1), stableId: 2);
        var firstId = CreateRequestId(33);
        var secondId = CreateRequestId(34);
        var first = CreateRequest(firstId, priority: 1);
        var second = CreateRequest(secondId, priority: 1);
        AddGeneratedPlan(first, firstId, firstTarget, new int2(0, 0), new int2(1, 0), priority: 1, stableSortKey: 1, addKeys: false);
        AddGeneratedPlan(second, secondId, secondTarget, new int2(0, 1), new int2(1, 0), priority: 1, stableSortKey: 2, addKeys: false);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(first)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Proposed));
        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(second)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Proposed));
        Assert.That(entityManager.HasComponent<BehaviorConsequencePlanArbitrated>(first), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorConsequencePlanArbitrated>(second), Is.False);
    }

    [Test]
    public void BehaviorConsequencePlan_ArbitrationIgnoresRawMovementContributions()
    {
        var requestId = CreateRequestId(43);
        var target = CreateGridEntity(new int2(0, 0), stableId: 1);
        var body = CreateRigidBody(target);
        var request = CreateRequest(requestId);
        var contributions = entityManager.AddBuffer<BehaviorMovementContribution>(body);
        contributions.Add(new BehaviorMovementContribution
        {
            RequestId = requestId,
            SourceRequestEntity = request,
            SubjectBody = body,
            Direction = new int2(1, 0),
            Strength = 1,
            SourceKind = BehaviorMovementContributionSourceKind.Test,
            Tick = 10,
            Priority = 1,
            StableSortKey = 1
        });
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorPlanConflictKey>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorConsequencePlanArbitrated>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(new int2(0, 0)));
    }

    [Test]
    public void BehaviorConsequencePlan_SameRequestMultiplePlansRejectsRequest()
    {
        var requestId = CreateRequestId(14);
        var target = CreateGridEntity(new int2(0, 0), stableId: 1);
        var request = CreateRequest(requestId);
        var firstPlanId = AddPlan(request, requestId, BehaviorConsequencePlanStatus.Proposed, priority: 1, stableSortKey: 1, localSequence: 1);
        var secondPlanId = AddPlan(request, requestId, BehaviorConsequencePlanStatus.Proposed, priority: 1, stableSortKey: 1, localSequence: 2);
        AddEffect(request, firstPlanId, target, new int2(0, 0), new int2(1, 0));
        AddEffect(request, secondPlanId, target, new int2(0, 0), new int2(0, 1));
        entityManager.AddComponentData(request, new BehaviorConsequencePlanGenerated { Tick = 10 });
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Rejected));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.PlanRejected));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("PlanConflict:Request"));
    }

    [Test]
    public void BehaviorConsequencePlan_LoserUsesRequestResultLifecycle()
    {
        var target = CreateGridEntity(new int2(0, 0), stableId: 1);
        var winnerId = CreateRequestId(15);
        var loserId = CreateRequestId(16);
        var winner = CreateRequest(winnerId, priority: 2);
        var loser = CreateRequest(loserId, priority: 1);
        AddGeneratedPlan(winner, winnerId, target, new int2(0, 0), new int2(1, 0), priority: 2, stableSortKey: 1);
        AddGeneratedPlan(loser, loserId, target, new int2(0, 0), new int2(0, 1), priority: 1, stableSortKey: 1);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        arbitrationSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));

        lifecycleSystem.Update();

        var result = GetSingleBehaviorResult();
        Assert.That(result.RequestId.LocalSequence, Is.EqualTo(loserId.LocalSequence));
        Assert.That(result.ClassId, Is.EqualTo(BehaviorResultClasses.Rejected));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(loser).ResultEmitted, Is.EqualTo((byte)1));
    }

    [Test]
    public void BehaviorConsequencePlan_CommitWritesMultiMemberGridPosition()
    {
        var requestId = CreateRequestId(17);
        var first = CreateGridEntity(new int2(0, 0), stableId: 1);
        var second = CreateGridEntity(new int2(1, 0), stableId: 2);
        var body = CreateRigidBody(first, second);
        var request = CreateRequest(requestId);
        AddResolvedBody(request, body, first, second);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();
        AddGridDisplacementInput(request, new int2(1, 0));

        RunMovementResolve();
        arbitrationSystem.Update();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(first).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(second).Value, Is.EqualTo(new int2(2, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
    }

    [Test]
    public void BehaviorConsequencePlan_ResolveAndArbitrationDoNotWriteAuthorityFacts()
    {
        var requestId = CreateRequestId(18);
        var first = CreateGridEntity(new int2(0, 0), stableId: 1);
        var second = CreateGridEntity(new int2(1, 0), stableId: 2);
        var body = CreateRigidBody(first, second);
        var edge = entityManager.CreateEntity();
        var parent = entityManager.CreateEntity();
        entityManager.AddComponentData(first, new TreeChild { Parent = parent, NextSibling = Entity.Null });
        entityManager.AddComponentData(edge, new GraphEdge { A = first, B = parent });
        var request = CreateRequest(requestId);
        AddResolvedBody(request, body, first, second);
        var bodyMemberCount = Count<BodyMember>();
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();
        AddGridDisplacementInput(request, new int2(1, 0));

        RunMovementResolve();
        arbitrationSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(first).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(second).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<TreeChild>(first).Parent, Is.EqualTo(parent));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(first));
        Assert.That(Count<BodyMember>(), Is.EqualTo(bodyMemberCount));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    private Entity CreateGridEntity(int2 cell, ulong stableId)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new GridPresenceTag());
        entityManager.AddComponentData(entity, new GridBlockerTag());
        entityManager.AddComponentData(entity, new StableEntityId { Value = stableId });
        return entity;
    }

    private Entity CreateRigidBody(params Entity[] members)
    {
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(body, new BodyTag());
        entityManager.AddComponentData(body, new BodyTag<RigidBodyScopeTag>());
        var buffer = entityManager.AddBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            buffer.Add(new BodyMember { Member = members[i] });
        }

        return body;
    }

    private Entity CreateRequest(BehaviorRequestId requestId, int priority = 0)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = requestId,
            Runtime = entityManager.CreateEntity(),
            Owner = Entity.Null,
            Anchor = Entity.Null,
            Actor = Entity.Null,
            Target = Entity.Null,
            RequestTypeId = TestRequestType,
            CreatedTick = 1,
            Priority = priority
        });
        return request;
    }

    private void AddResolvedBody(Entity request, Entity body, params Entity[] members)
    {
        if (!entityManager.HasComponent<BehaviorResolveResult>(request))
        {
            entityManager.AddComponentData(request, new BehaviorResolveResult
            {
                Status = BehaviorResolveStatus.Succeeded,
                IsTerminal = 0
            });
        }

        entityManager.AddBuffer<BehaviorResolvedBody>(request).Add(new BehaviorResolvedBody { Body = body });
        var resolvedMembers = entityManager.AddBuffer<BehaviorResolvedMember>(request);

        for (int i = 0; i < members.Length; i++)
        {
            resolvedMembers.Add(new BehaviorResolvedMember
            {
                Body = body,
                Member = members[i]
            });
        }
    }

    private void AddGeneratedPlan(
        Entity request,
        BehaviorRequestId requestId,
        Entity target,
        int2 fromCell,
        int2 toCell,
        int priority,
        ulong stableSortKey,
        bool addKeys = true)
    {
        var planId = AddPlan(request, requestId, BehaviorConsequencePlanStatus.Proposed, priority, stableSortKey);
        AddEffect(request, planId, target, fromCell, toCell, addKeys);
        entityManager.AddComponentData(request, new BehaviorConsequencePlanGenerated { Tick = 10 });
    }

    private BehaviorConsequencePlanId AddPlan(
        Entity request,
        BehaviorRequestId requestId,
        BehaviorConsequencePlanStatus status,
        int priority,
        ulong stableSortKey,
        uint localSequence = 1)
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
            CreatedTick = 10,
            StableSortKey = stableSortKey
        });
        return planId;
    }

    private void AddEffect(
        Entity request,
        BehaviorConsequencePlanId planId,
        Entity target,
        int2 fromCell,
        int2 toCell,
        bool addKeys = true)
    {
        EnsureEffectBuffer(request);

        if (addKeys)
        {
            EnsureConflictKeyBuffer(request);
        }

        var effects = entityManager.GetBuffer<BehaviorGridDisplacementEffect>(request);
        effects.Add(new BehaviorGridDisplacementEffect
        {
            PlanId = planId,
            RequestId = planId.RequestId,
            Target = target,
            FromCell = fromCell,
            ToCell = toCell
        });

        if (addKeys)
        {
            var conflictKeys = entityManager.GetBuffer<BehaviorPlanConflictKey>(request);
            AddConflictKey(conflictKeys, planId, BehaviorMovementGridPlanStaticIds.WriteGridPositionKey, target, default);
            AddConflictKey(conflictKeys, planId, BehaviorMovementGridPlanStaticIds.OccupyGridCellKey, Entity.Null, toCell);
            AddConflictKey(conflictKeys, planId, BehaviorMovementGridPlanStaticIds.MoveTargetKey, target, default);
        }
    }

    private void AddConflictKey(
        Entity request,
        BehaviorConsequencePlanId planId,
        BehaviorPlanConflictKeyKindId kind,
        Entity target,
        int2 cell)
    {
        EnsureConflictKeyBuffer(request);
        var conflictKeys = entityManager.GetBuffer<BehaviorPlanConflictKey>(request);
        AddConflictKey(conflictKeys, planId, kind, target, cell);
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

    private static BehaviorConsequencePlanId AddArbitrationInput(
        NativeList<BehaviorPlanArbitrationInput> inputs,
        Entity requestEntity,
        BehaviorRequestId requestId,
        int priority,
        ulong stableSortKey,
        uint localPlanSequence = 1)
    {
        var planId = new BehaviorConsequencePlanId
        {
            RequestId = requestId,
            LocalSequence = localPlanSequence
        };
        inputs.Add(new BehaviorPlanArbitrationInput
        {
            RequestEntity = requestEntity,
            RequestId = requestId,
            PlanId = planId,
            PlanIndex = inputs.Length,
            Priority = priority,
            StableSortKey = stableSortKey
        });
        return planId;
    }

    private static void AddArbitrationKey(
        NativeList<BehaviorPlanArbitrationConflictKey> conflictKeys,
        int inputIndex,
        BehaviorConsequencePlanId planId,
        BehaviorPlanConflictKeyKindId kind,
        Entity target,
        int2 cell)
    {
        AddArbitrationKey(conflictKeys, inputIndex, planId, kind, target, cell, ToEffectKind(kind));
    }

    private static void AddArbitrationKey(
        NativeList<BehaviorPlanArbitrationConflictKey> conflictKeys,
        int inputIndex,
        BehaviorConsequencePlanId planId,
        BehaviorPlanConflictKeyKindId kind,
        Entity target,
        int2 cell,
        BehaviorFinalEffectKindId effectKindId)
    {
        conflictKeys.Add(new BehaviorPlanArbitrationConflictKey
        {
            InputIndex = inputIndex,
            PlanId = planId,
            KeyKindId = kind,
            FactKindId = BehaviorMovementGridPlanStaticIds.GridPositionFact,
            EffectKindId = effectKindId,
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

    private BehaviorResult GetSingleBehaviorResult()
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorResult));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entityManager.GetComponentData<BehaviorResult>(entities[0]);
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

    private void BuildGridIndex()
    {
        var tickEvent = entityManager.GetComponentData<TickPipelineEvent>(GetSingletonEntity<TickPipelineEvent>());
        tickEvent.Flags |= TickPipelineFlags.ActiveGameplay;
        entityManager.SetComponentData(GetSingletonEntity<TickPipelineEvent>(), tickEvent);
        gridSpatialIndexSystem.Update();
    }

    private void AddGridDisplacementInput(Entity request, int2 direction)
    {
        entityManager.AddComponentData(request, new BehaviorGridDisplacementInput { Direction = direction });
    }

    private void RunMovementResolve()
    {
        consequenceReadySystem.Update();
        contributionSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        planBuildSystem.Update();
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

    private Entity GetSingletonEntity<T>()
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.GetSingletonEntity();
    }

    private static BehaviorRequestId CreateRequestId(uint localSequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 202 },
            LocalSequence = localSequence
        };
    }
}



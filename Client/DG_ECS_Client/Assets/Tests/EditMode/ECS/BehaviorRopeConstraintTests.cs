using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BehaviorRopeConstraintTests
{
    private World world;
    private EntityManager entityManager;
    private BehaviorRopeConstraintSystem ropeSystem;
    private BehaviorMovementContributionReducerSystem reducerSystem;
    private BehaviorMovementSolveSystem solveSystem;
    private BehaviorMovementPlanBuildSystem planBuildSystem;
    private BehaviorPlanArbitrationSystem arbitrationSystem;
    private BehaviorGridPositionCommitSystem commitSystem;
    private GridSpatialIndexBuildSystem spatialIndexSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorRopeConstraintTests");
        entityManager = world.EntityManager;
        ropeSystem = world.CreateSystemManaged<BehaviorRopeConstraintSystem>();
        reducerSystem = world.CreateSystemManaged<BehaviorMovementContributionReducerSystem>();
        solveSystem = world.CreateSystemManaged<BehaviorMovementSolveSystem>();
        planBuildSystem = world.CreateSystemManaged<BehaviorMovementPlanBuildSystem>();
        arbitrationSystem = world.CreateSystemManaged<BehaviorPlanArbitrationSystem>();
        commitSystem = world.CreateSystemManaged<BehaviorGridPositionCommitSystem>();
        spatialIndexSystem = world.CreateSystemManaged<GridSpatialIndexBuildSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void RopeConstraint_NoContributionProducesNoCorrection()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(1, 0), 2, ropeable: true);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        CreateRopeEdge(a, b);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        ropeSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(aBody), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(bBody), Is.False);
    }

    [Test]
    public void RopeDefinition_InvalidLengthCombinationIsRejected()
    {
        var invalid = BehaviorRopeDefinitionRegistry.DefaultDefinition;
        invalid.Id = new RopeDefinitionId { Value = 999001 };
        invalid.RestLengthCells = 3;
        invalid.MaxLengthCells = 2;

        Assert.That(BehaviorRopeDefinitionRegistry.IsValid(invalid), Is.False);
        Assert.Throws<System.ArgumentException>(() => BehaviorRopeDefinitionRegistry.Register(invalid));
    }

    [Test]
    public void RopeDefinition_MissingReferenceResolvesDefaultDefinition()
    {
        var definition = BehaviorRopeDefinitionRegistry.Resolve(default);

        Assert.That(definition.Id.Value, Is.EqualTo(BehaviorRopeDefinitionRegistry.DefaultId.Value));
        Assert.That(definition.RestLengthCells, Is.EqualTo(1));
        Assert.That(definition.MaxLengthCells, Is.EqualTo(1));
        Assert.That(definition.RequiredEndpointTag.Value, Is.EqualTo(GameplayEffectStaticIds.RopeableTag.Value));
    }

    [Test]
    public void RopeConstraint_NoRopeEdgeProducesNoCorrection()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(1, 0), 2, ropeable: true);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(11);
        AddContribution(aBody, request, new int2(0, 1), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        ropeSystem.Update();

        Assert.That(GetContributionCount(aBody), Is.EqualTo(1));
        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(bBody), Is.False);
    }

    [Test]
    public void RopeConstraint_SlackMovementProducesNoCorrection()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(1, 0), 2, ropeable: true);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(12);
        CreateRopeEdge(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        ropeSystem.Update();

        Assert.That(GetContributionCount(aBody), Is.EqualTo(1));
        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(bBody), Is.False);
    }

    [Test]
    public void RopeConstraint_ViolatedRopeCreatesPassiveCorrection()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(1, 0), 2, ropeable: true);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(13);
        CreateRopeEdge(a, b);
        AddContribution(aBody, request, new int2(-1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        ropeSystem.Update();

        var contribution = entityManager.GetBuffer<BehaviorMovementContribution>(bBody)[0];
        Assert.That(contribution.Direction, Is.EqualTo(new int2(-1, 0)));
        Assert.That(contribution.SourceKind, Is.EqualTo(BehaviorMovementContributionSourceKind.RopeConstraint));
        Assert.That(contribution.SourceRequestEntity, Is.EqualTo(request));
    }

    [Test]
    public void RopeConstraint_ImmovableEndpointBlocksRelatedMovement()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(1, 0), 2, ropeable: false);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(14);
        CreateRopeEdge(a, b);
        AddContribution(aBody, request, new int2(-1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        ropeSystem.Update();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceBlocked));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("RopeEndpointNotRopeable"));
        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(bBody), Is.False);
    }

    [Test]
    public void RopeConstraint_ReadsOwnedGameplayTagWithoutConcreteRopeableTag()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: false);
        var b = CreateGridEntity(new int2(1, 0), 2, ropeable: false);
        AddOwnedTag(a, GameplayEffectStaticIds.RopeableTag);
        AddOwnedTag(b, GameplayEffectStaticIds.RopeableTag);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(22);
        CreateRopeEdge(a, b);
        AddContribution(aBody, request, new int2(-1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        ropeSystem.Update();

        var contribution = entityManager.GetBuffer<BehaviorMovementContribution>(bBody)[0];
        Assert.That(contribution.Direction, Is.EqualTo(new int2(-1, 0)));
        Assert.That(entityManager.HasComponent<RopeableTag>(a), Is.False);
        Assert.That(entityManager.HasComponent<RopeableTag>(b), Is.False);
    }

    [Test]
    public void RopeConstraint_SameEndpointSameDirectionCorrectionsMerge()
    {
        using var inputs = new NativeArray<BehaviorRopeConstraintContributionInput>(
            new[]
            {
                Input(new Entity { Index = 1, Version = 1 }, 1, new int2(-1, 0)),
                Input(new Entity { Index = 2, Version = 1 }, 2, new int2(-1, 0))
            },
            Allocator.Temp);
        using var endpoints = new NativeArray<BehaviorRopeConstraintEndpointSnapshot>(
            new[]
            {
                Endpoint(new Entity { Index = 11, Version = 1 }, new Entity { Index = 1, Version = 1 }, new int2(0, 0)),
                Endpoint(new Entity { Index = 12, Version = 1 }, new Entity { Index = 2, Version = 1 }, new int2(2, 0)),
                Endpoint(new Entity { Index = 13, Version = 1 }, new Entity { Index = 3, Version = 1 }, new int2(1, 0))
            },
            Allocator.Temp);
        using var edges = new NativeArray<BehaviorRopeConstraintEdgeSnapshot>(
            new[]
            {
                Edge(11, 13),
                Edge(12, 13)
            },
            Allocator.Temp);
        using var corrections = new NativeList<BehaviorRopeConstraintCorrectionOutput>(Allocator.Temp);
        using var terminals = new NativeList<BehaviorRopeConstraintTerminalOutput>(Allocator.Temp);

        BehaviorRopeConstraintDecider.Decide(inputs, endpoints, edges, 10, corrections, terminals);

        Assert.That(terminals.Length, Is.EqualTo(0));
        Assert.That(corrections.Length, Is.EqualTo(1));
        Assert.That(corrections[0].SubjectBody.Index, Is.EqualTo(3));
        Assert.That(corrections[0].Direction, Is.EqualTo(new int2(-1, 0)));
    }

    [Test]
    public void RopeConstraint_OpposingCorrectionsBecomeUnresolved()
    {
        using var inputs = new NativeArray<BehaviorRopeConstraintContributionInput>(
            new[]
            {
                Input(new Entity { Index = 1, Version = 1 }, 1, new int2(-1, 0)),
                Input(new Entity { Index = 2, Version = 1 }, 2, new int2(1, 0))
            },
            Allocator.Temp);
        using var endpoints = new NativeArray<BehaviorRopeConstraintEndpointSnapshot>(
            new[]
            {
                Endpoint(new Entity { Index = 11, Version = 1 }, new Entity { Index = 1, Version = 1 }, new int2(0, 0)),
                Endpoint(new Entity { Index = 12, Version = 1 }, new Entity { Index = 2, Version = 1 }, new int2(2, 0)),
                Endpoint(new Entity { Index = 13, Version = 1 }, new Entity { Index = 3, Version = 1 }, new int2(1, 0))
            },
            Allocator.Temp);
        using var edges = new NativeArray<BehaviorRopeConstraintEdgeSnapshot>(
            new[]
            {
                Edge(11, 13),
                Edge(12, 13)
            },
            Allocator.Temp);
        using var corrections = new NativeList<BehaviorRopeConstraintCorrectionOutput>(Allocator.Temp);
        using var terminals = new NativeList<BehaviorRopeConstraintTerminalOutput>(Allocator.Temp);

        BehaviorRopeConstraintDecider.Decide(inputs, endpoints, edges, 10, corrections, terminals);

        Assert.That(corrections.Length, Is.EqualTo(0));
        Assert.That(terminals.Length, Is.EqualTo(1));
        Assert.That(terminals[0].Detail, Is.EqualTo(BehaviorRopeConstraintTerminalDetail.ConflictingCorrection));
    }

    [Test]
    public void RopeConstraint_PerpendicularCorrectionsBecomeUnresolvedWithoutDiagonal()
    {
        using var inputs = new NativeArray<BehaviorRopeConstraintContributionInput>(
            new[]
            {
                Input(new Entity { Index = 1, Version = 1 }, 1, new int2(-1, 0)),
                Input(new Entity { Index = 2, Version = 1 }, 2, new int2(0, -1))
            },
            Allocator.Temp);
        using var endpoints = new NativeArray<BehaviorRopeConstraintEndpointSnapshot>(
            new[]
            {
                Endpoint(new Entity { Index = 11, Version = 1 }, new Entity { Index = 1, Version = 1 }, new int2(0, 1)),
                Endpoint(new Entity { Index = 12, Version = 1 }, new Entity { Index = 2, Version = 1 }, new int2(1, 0)),
                Endpoint(new Entity { Index = 13, Version = 1 }, new Entity { Index = 3, Version = 1 }, new int2(1, 1))
            },
            Allocator.Temp);
        using var edges = new NativeArray<BehaviorRopeConstraintEdgeSnapshot>(
            new[]
            {
                Edge(11, 13),
                Edge(12, 13)
            },
            Allocator.Temp);
        using var corrections = new NativeList<BehaviorRopeConstraintCorrectionOutput>(Allocator.Temp);
        using var terminals = new NativeList<BehaviorRopeConstraintTerminalOutput>(Allocator.Temp);

        BehaviorRopeConstraintDecider.Decide(inputs, endpoints, edges, 10, corrections, terminals);

        Assert.That(corrections.Length, Is.EqualTo(0));
        Assert.That(terminals.Length, Is.EqualTo(1));
        Assert.That(terminals[0].Detail, Is.EqualTo(BehaviorRopeConstraintTerminalDetail.ConflictingCorrection));
    }

    [Test]
    public void RopeConstraint_ChainPropagationCreatesFollowupCorrections()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(1, 0), 2, ropeable: true);
        var c = CreateGridEntity(new int2(2, 0), 3, ropeable: true);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var cBody = CreateRigidBody(c);
        var request = CreateRequest(15);
        CreateRopeEdge(a, b);
        CreateRopeEdge(b, c);
        AddContribution(aBody, request, new int2(-1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        ropeSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(bBody)[0].Direction, Is.EqualTo(new int2(-1, 0)));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(cBody)[0].Direction, Is.EqualTo(new int2(-1, 0)));
    }

    [Test]
    public void RopeConstraint_CycleBudgetDoesNotHangAndMarksUnresolved()
    {
        using var inputs = new NativeArray<BehaviorRopeConstraintContributionInput>(
            new[]
            {
                Input(new Entity { Index = 1, Version = 1 }, 1, new int2(-1, 0))
            },
            Allocator.Temp);
        using var endpoints = new NativeArray<BehaviorRopeConstraintEndpointSnapshot>(
            new[]
            {
                Endpoint(new Entity { Index = 11, Version = 1 }, new Entity { Index = 1, Version = 1 }, new int2(0, 0)),
                Endpoint(new Entity { Index = 12, Version = 1 }, new Entity { Index = 2, Version = 1 }, new int2(1, 0)),
                Endpoint(new Entity { Index = 13, Version = 1 }, new Entity { Index = 3, Version = 1 }, new int2(2, 0))
            },
            Allocator.Temp);
        using var edges = new NativeArray<BehaviorRopeConstraintEdgeSnapshot>(
            new[]
            {
                Edge(11, 12, solverBudget: 1),
                Edge(12, 13, solverBudget: 1),
                Edge(13, 11, solverBudget: 1)
            },
            Allocator.Temp);
        using var corrections = new NativeList<BehaviorRopeConstraintCorrectionOutput>(Allocator.Temp);
        using var terminals = new NativeList<BehaviorRopeConstraintTerminalOutput>(Allocator.Temp);

        BehaviorRopeConstraintDecider.Decide(inputs, endpoints, edges, 10, corrections, terminals);

        Assert.That(corrections.Length, Is.EqualTo(0));
        Assert.That(terminals.Length, Is.EqualTo(1));
        Assert.That(terminals[0].Detail, Is.EqualTo(BehaviorRopeConstraintTerminalDetail.UnstableWithinBudget));
    }

    [Test]
    public void RopeConstraint_CorrectionEntersMovementReducer()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(1, 0), 2, ropeable: true);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(16);
        CreateRopeEdge(a, b);
        AddContribution(aBody, request, new int2(-1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        ropeSystem.Update();
        reducerSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorMovementReduction>(bBody), Is.True);
        var reduction = entityManager.GetBuffer<BehaviorMovementReduction>(bBody)[0];
        Assert.That(reduction.Status, Is.EqualTo(BehaviorMovementReductionStatus.Resolved));
        Assert.That(reduction.Direction, Is.EqualTo(new int2(-1, 0)));
    }

    [Test]
    public void RopeConstraint_DoesNotCreateDeleteOrRetagGraphEdge()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(1, 0), 2, ropeable: true);
        var aBody = CreateRigidBody(a);
        var request = CreateRequest(17);
        var edge = CreateRopeEdge(a, b);
        AddContribution(aBody, request, new int2(-1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        var beforeGraphEdges = Count<GraphEdge>();

        ropeSystem.Update();

        Assert.That(Count<GraphEdge>(), Is.EqualTo(beforeGraphEdges));
        Assert.That(entityManager.HasComponent<GraphEdge>(edge), Is.True);
        Assert.That(entityManager.HasComponent<RopeEdgeTag>(edge), Is.True);
        Assert.That(entityManager.HasComponent<PendingDestroy>(edge), Is.False);
    }

    [Test]
    public void RopeConstraint_DoesNotWriteGridPlanResultOrTransientEvent()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(1, 0), 2, ropeable: true);
        var aBody = CreateRigidBody(a);
        var request = CreateRequest(18);
        CreateRopeEdge(a, b);
        AddContribution(aBody, request, new int2(-1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        ropeSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
    }

    [Test]
    public void RopeConstraint_CorrectionsCanShareOneMovementPlanAndCommitTogether()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(1, 0), 2, ropeable: true);
        var c = CreateGridEntity(new int2(2, 0), 3, ropeable: true);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var cBody = CreateRigidBody(c);
        var request = CreateRequest(19);
        CreateRopeEdge(a, b);
        CreateRopeEdge(b, c);
        AddContribution(aBody, request, new int2(-1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        ropeSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        planBuildSystem.Update();
        arbitrationSystem.Update();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(-1, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(c).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
    }

    [Test]
    public void RopeConstraint_WallBlocksRequiredCorrectionAndPreventsPartialCommit()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(2, 0), 2, ropeable: true);
        CreateGridEntity(new int2(1, 0), 3, ropeable: false);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(30);
        CreateRopeEdge(a, b, BehaviorRopeDefinitionRegistry.LengthTwoId);
        AddContribution(aBody, request, new int2(-1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        ropeSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        planBuildSystem.Update();
        arbitrationSystem.Update();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(2, 0)));
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceBlocked));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorMovementReduction>(bBody), Is.True);
        var reduction = entityManager.GetBuffer<BehaviorMovementReduction>(bBody);
        Assert.That(reduction.Length, Is.EqualTo(1));
        Assert.That(reduction[0].Direction, Is.EqualTo(new int2(-1, 0)));
    }

    [Test]
    public void RopeConstraint_ChainWallBlockPreventsPartialCommit()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(2, 0), 2, ropeable: true);
        var c = CreateGridEntity(new int2(4, 0), 3, ropeable: true);
        CreateGridEntity(new int2(3, 0), 4, ropeable: false);
        var aBody = CreateRigidBody(a);
        var request = CreateRequest(31);
        CreateRopeEdge(a, b, BehaviorRopeDefinitionRegistry.LengthTwoId);
        CreateRopeEdge(b, c, BehaviorRopeDefinitionRegistry.LengthTwoId);
        AddContribution(aBody, request, new int2(-1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        ropeSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        planBuildSystem.Update();
        arbitrationSystem.Update();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(2, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(c).Value, Is.EqualTo(new int2(4, 0)));
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceFailed));
    }

    [Test]
    public void RopeConstraint_ArbitrationConflictRejectsRelatedSetWithoutPartialCommit()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(2, 0), 2, ropeable: true);
        var d = CreateGridEntity(new int2(1, 1), 3, ropeable: false);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        var dBody = CreateRigidBody(d);
        var ropeRequest = CreateRequest(32);
        var winnerRequest = CreateRequest(33);
        SetRequestPriority(winnerRequest, 2);
        CreateRopeEdge(a, b, BehaviorRopeDefinitionRegistry.LengthTwoId);
        AddContribution(aBody, ropeRequest, new int2(-1, 0), 10);
        AddContribution(dBody, winnerRequest, new int2(0, -1), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildGridIndex();

        ropeSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        planBuildSystem.Update();
        arbitrationSystem.Update();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(2, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(ropeRequest).ResultClassId, Is.EqualTo(BehaviorResultClasses.Rejected));
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(ropeRequest), Is.False);
    }

    [Test]
    public void RopeConstraint_LengthTwoDefinitionAllowsSlackMovement()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(2, 0), 2, ropeable: true);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(20);
        CreateRopeEdge(a, b, BehaviorRopeDefinitionRegistry.LengthTwoId);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        ropeSystem.Update();

        Assert.That(GetContributionCount(aBody), Is.EqualTo(1));
        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(bBody), Is.False);
    }

    [Test]
    public void RopeConstraint_LengthTwoDefinitionCreatesCorrectionAfterMaxLengthViolation()
    {
        var a = CreateGridEntity(new int2(0, 0), 1, ropeable: true);
        var b = CreateGridEntity(new int2(2, 0), 2, ropeable: true);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(21);
        CreateRopeEdge(a, b, BehaviorRopeDefinitionRegistry.LengthTwoId);
        AddContribution(aBody, request, new int2(-1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        ropeSystem.Update();

        var contribution = entityManager.GetBuffer<BehaviorMovementContribution>(bBody)[0];
        Assert.That(contribution.Direction, Is.EqualTo(new int2(-1, 0)));
        Assert.That(contribution.SourceKind, Is.EqualTo(BehaviorMovementContributionSourceKind.RopeConstraint));
    }

    private Entity CreateGridEntity(int2 cell, ulong stableId, bool ropeable)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new GridPresenceTag());
        entityManager.AddComponentData(entity, new GridBlockerTag());
        entityManager.AddComponentData(entity, new StableEntityId { Value = stableId });

        if (ropeable)
        {
            entityManager.AddComponentData(entity, new RopeableTag());
        }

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
            entityManager.AddComponentData(members[i], new BodyMemberOwner<RigidBodyScopeTag> { Body = body });
        }

        return body;
    }

    private Entity CreateRopeEdge(Entity a, Entity b, RopeDefinitionId definitionId = default)
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = a, B = b });
        entityManager.AddComponentData(edge, new RopeEdgeTag());

        if (definitionId.Value != 0)
        {
            entityManager.AddComponentData(edge, new RopeEdgeDefinitionRef { DefinitionId = definitionId });
        }

        return edge;
    }

    private void AddOwnedTag(Entity target, GameplayTagId tag)
    {
        var buffer = entityManager.HasBuffer<OwnedGameplayTag>(target)
            ? entityManager.GetBuffer<OwnedGameplayTag>(target)
            : entityManager.AddBuffer<OwnedGameplayTag>(target);
        buffer.Add(new OwnedGameplayTag { Tag = tag, Count = 1 });
    }

    private Entity CreateRequest(uint sequence)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = CreateRequestId(sequence),
            Runtime = Entity.Null,
            Owner = Entity.Null,
            Anchor = Entity.Null,
            Actor = Entity.Null,
            Target = Entity.Null,
            RequestTypeId = BehaviorMovePushRequestTypes.MoveRequest,
            CreatedTick = 1,
            Priority = 1
        });
        return request;
    }

    private void SetRequestPriority(Entity request, int priority)
    {
        var behaviorRequest = entityManager.GetComponentData<BehaviorRequest>(request);
        behaviorRequest.Priority = priority;
        entityManager.SetComponentData(request, behaviorRequest);
    }

    private void AddContribution(Entity body, Entity request, int2 direction, uint tick)
    {
        var behaviorRequest = entityManager.GetComponentData<BehaviorRequest>(request);
        var contributions = entityManager.HasBuffer<BehaviorMovementContribution>(body)
            ? entityManager.GetBuffer<BehaviorMovementContribution>(body)
            : entityManager.AddBuffer<BehaviorMovementContribution>(body);
        contributions.Add(new BehaviorMovementContribution
        {
            RequestId = behaviorRequest.RequestId,
            SourceRequestEntity = request,
            SubjectBody = body,
            Direction = direction,
            Strength = 1,
            SourceKind = BehaviorMovementContributionSourceKind.Request,
            Tick = tick,
            Priority = behaviorRequest.Priority,
            StableSortKey = behaviorRequest.RequestId.Value
        });
    }

    private void BuildGridIndex()
    {
        SetTick(10, TickPipelineFlags.BehaviorVm | TickPipelineFlags.ActiveGameplay);
        spatialIndexSystem.Update();
        SetTick(10, TickPipelineFlags.BehaviorVm);
    }

    private int GetContributionCount(Entity body)
    {
        return entityManager.HasBuffer<BehaviorMovementContribution>(body)
            ? entityManager.GetBuffer<BehaviorMovementContribution>(body).Length
            : 0;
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

    private static BehaviorRopeConstraintContributionInput Input(Entity body, uint sequence, int2 direction)
    {
        return new BehaviorRopeConstraintContributionInput
        {
            SubjectBody = body,
            RequestId = CreateRequestId(sequence),
            RequestEntity = new Entity { Index = 200 + (int)sequence, Version = 1 },
            Direction = direction,
            Strength = 1,
            Tick = 10,
            Priority = 1,
            StableSortKey = sequence
        };
    }

    private static BehaviorRopeConstraintEndpointSnapshot Endpoint(Entity endpoint, Entity body, int2 cell)
    {
        return new BehaviorRopeConstraintEndpointSnapshot
        {
            Endpoint = endpoint,
            Body = body,
            Cell = cell,
            IsAvailable = 1,
            HasGridPosition = 1,
            IsRopeable = 1,
            CanTranslate = 1
        };
    }

    private static BehaviorRopeConstraintEdgeSnapshot Edge(int aIndex, int bIndex, int maxLength = 1, int solverBudget = 4)
    {
        return new BehaviorRopeConstraintEdgeSnapshot
        {
            Edge = new Entity { Index = 300 + aIndex + bIndex, Version = 1 },
            A = new Entity { Index = aIndex, Version = 1 },
            B = new Entity { Index = bIndex, Version = 1 },
            MaxLengthCells = maxLength,
            SolverBudget = solverBudget
        };
    }

    private static BehaviorRequestId CreateRequestId(uint sequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 404 },
            LocalSequence = sequence
        };
    }
}

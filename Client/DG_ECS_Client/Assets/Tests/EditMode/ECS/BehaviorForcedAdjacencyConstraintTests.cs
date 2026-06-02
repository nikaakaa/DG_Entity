using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BehaviorForcedAdjacencyConstraintTests
{
    private World world;
    private EntityManager entityManager;
    private BehaviorForcedAdjacencyConstraintSystem forcedAdjacencySystem;
    private BehaviorForcedAdjacencyDistanceValidationSystem forcedAdjacencyDistanceSystem;
    private BehaviorMovementContributionReducerSystem reducerSystem;
    private BehaviorMovementSolveSystem solveSystem;
    private BehaviorMovementPlanBuildSystem planBuildSystem;
    private BehaviorPlanArbitrationSystem arbitrationSystem;
    private BehaviorGridPositionCommitSystem commitSystem;
    private GridSpatialIndexBuildSystem spatialIndexSystem;
    private BehaviorMovePushBlockedByPushableSystem blockedByPushableSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorForcedAdjacencyConstraintTests");
        entityManager = world.EntityManager;
        forcedAdjacencySystem = world.CreateSystemManaged<BehaviorForcedAdjacencyConstraintSystem>();
        forcedAdjacencyDistanceSystem = world.CreateSystemManaged<BehaviorForcedAdjacencyDistanceValidationSystem>();
        reducerSystem = world.CreateSystemManaged<BehaviorMovementContributionReducerSystem>();
        solveSystem = world.CreateSystemManaged<BehaviorMovementSolveSystem>();
        planBuildSystem = world.CreateSystemManaged<BehaviorMovementPlanBuildSystem>();
        arbitrationSystem = world.CreateSystemManaged<BehaviorPlanArbitrationSystem>();
        commitSystem = world.CreateSystemManaged<BehaviorGridPositionCommitSystem>();
        spatialIndexSystem = world.CreateSystemManaged<GridSpatialIndexBuildSystem>();
        blockedByPushableSystem = world.CreateSystemManaged<BehaviorMovePushBlockedByPushableSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void ForcedAdjacencyConstraint_ChainMoveAddsOldCellContributions()
    {
        var a = CreateGridEntity(new int2(0, 0), 1);
        var b = CreateGridEntity(new int2(-1, 0), 2);
        var c = CreateGridEntity(new int2(-2, 0), 3);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var cBody = CreateRigidBody(c);
        var request = CreateRequest(1);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        AddContribution(aBody, request, new int2(0, 1), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        forcedAdjacencySystem.Update();

        Assert.That(GetContribution(bBody, 0).Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(GetContribution(cBody, 0).Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(GetContribution(bBody, 0).SourceKind, Is.EqualTo(BehaviorMovementContributionSourceKind.ForcedAdjacencyConstraint));
        Assert.That(GetContribution(cBody, 0).SourceRequestEntity, Is.EqualTo(request));
    }

    [Test]
    public void ForcedAdjacencyConstraint_ChainTurnCommitsOldCellPropagation()
    {
        var a = CreateGridEntity(new int2(0, 0), 11);
        var b = CreateGridEntity(new int2(-1, 0), 12);
        var c = CreateGridEntity(new int2(-2, 0), 13);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        var request = CreateRequest(11);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        AddContribution(aBody, request, new int2(0, 1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 1));
        AssertCell(b, new int2(0, 0));
        AssertCell(c, new int2(-1, 0));
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_MiddleSidePushMovesChainAsOneBar()
    {
        var a = CreateGridEntity(new int2(0, 0), 21);
        var b = CreateGridEntity(new int2(0, -1), 22);
        var c = CreateGridEntity(new int2(0, -2), 23);
        CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        CreateRigidBody(c);
        var request = CreateRequest(21, BehaviorMovePushRequestTypes.PushRequest);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        AddContribution(bBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(1, 0));
        AssertCell(b, new int2(1, -1));
        AssertCell(c, new int2(1, -2));
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_EndPushUsesOldCellPropagation()
    {
        var a = CreateGridEntity(new int2(0, 0), 131);
        var b = CreateGridEntity(new int2(-1, 0), 132);
        var c = CreateGridEntity(new int2(-2, 0), 133);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        var request = CreateRequest(131, BehaviorMovePushRequestTypes.PushRequest);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        AddContribution(aBody, request, new int2(0, 1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 1));
        AssertCell(b, new int2(0, 0));
        AssertCell(c, new int2(-1, 0));
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_BranchMovesOneOldCellPathAndCarriesSideBranch()
    {
        var a = CreateGridEntity(new int2(-1, 0), 31);
        var b = CreateGridEntity(new int2(0, 0), 32);
        var c = CreateGridEntity(new int2(1, 0), 33);
        var d = CreateGridEntity(new int2(0, -1), 34);
        var e = CreateGridEntity(new int2(1, -1), 35);
        var f = CreateGridEntity(new int2(1, -2), 36);
        CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        CreateRigidBody(e);
        CreateRigidBody(f);
        var request = CreateRequest(31);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(b, d);
        CreateForcedAdjacencyConstraint(d, e);
        CreateForcedAdjacencyConstraint(e, f);
        AddContribution(bBody, request, new int2(-1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(-2, 0));
        AssertCell(b, new int2(-1, 0));
        AssertCell(c, new int2(0, 0));
        AssertCell(d, new int2(-1, -1));
        AssertCell(e, new int2(0, -1));
        AssertCell(f, new int2(1, -1));
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_BranchWithSingleOldCellCandidateStillFollows()
    {
        var a = CreateGridEntity(new int2(-1, -2), 151);
        var b = CreateGridEntity(new int2(0, -2), 152);
        var c = CreateGridEntity(new int2(0, -1), 153);
        var d = CreateGridEntity(new int2(-1, -1), 154);
        CreateRigidBody(a);
        CreateRigidBody(b);
        var cBody = CreateRigidBody(c);
        CreateRigidBody(d);
        var request = CreateRequest(151);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        AddContribution(cBody, request, new int2(-1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, -2));
        AssertCell(b, new int2(0, -1));
        AssertCell(c, new int2(-1, -1));
        AssertCell(d, new int2(-2, -1));
        AssertNoDuplicateCells(a, b, c, d);
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_BentOldCellPropagationFallsBackToCarryWhenTargetCellReserved()
    {
        var a = CreateGridEntity(new int2(4, 4), 141);
        var b = CreateGridEntity(new int2(4, 3), 142);
        var c = CreateGridEntity(new int2(3, 3), 143);
        var d = CreateGridEntity(new int2(3, 2), 144);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        var request = CreateRequest(141);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(c, b);
        CreateForcedAdjacencyConstraint(c, d);
        AddContribution(aBody, request, new int2(0, -1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(4, 3));
        AssertCell(b, new int2(4, 2));
        AssertCell(c, new int2(3, 2));
        AssertCell(d, new int2(3, 1));
        AssertNoDuplicateCells(a, b, c, d);
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_CycleRootEnteringNeighborOldCellCyclicShifts()
    {
        var a = CreateGridEntity(new int2(0, 1), 41);
        var b = CreateGridEntity(new int2(1, 1), 42);
        var c = CreateGridEntity(new int2(1, 0), 43);
        var d = CreateGridEntity(new int2(0, 0), 44);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        var request = CreateRequest(41);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, a);
        AddContribution(aBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(1, 1));
        AssertCell(b, new int2(1, 0));
        AssertCell(c, new int2(0, 0));
        AssertCell(d, new int2(0, 1));
        AssertNoDuplicateCells(a, b, c, d);
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_CycleRootEnteringOppositeNeighborOldCellCyclicShiftsReverse()
    {
        var a = CreateGridEntity(new int2(0, 1), 411);
        var b = CreateGridEntity(new int2(1, 1), 412);
        var c = CreateGridEntity(new int2(1, 0), 413);
        var d = CreateGridEntity(new int2(0, 0), 414);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        var request = CreateRequest(411);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, a);
        AddContribution(aBody, request, new int2(0, -1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 0));
        AssertCell(b, new int2(0, 1));
        AssertCell(c, new int2(1, 1));
        AssertCell(d, new int2(1, 0));
        AssertNoDuplicateCells(a, b, c, d);
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_CycleRootDirectionOutsideNeighborOldCellsTranslatesComponent()
    {
        var a = CreateGridEntity(new int2(0, 1), 421);
        var b = CreateGridEntity(new int2(1, 1), 422);
        var c = CreateGridEntity(new int2(1, 0), 423);
        var d = CreateGridEntity(new int2(0, 0), 424);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        var request = CreateRequest(421);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, a);
        AddContribution(aBody, request, new int2(0, 1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 2));
        AssertCell(b, new int2(1, 2));
        AssertCell(c, new int2(1, 1));
        AssertCell(d, new int2(0, 1));
        AssertNoDuplicateCells(a, b, c, d);
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_CycleTranslationMovesBranchWithComponent()
    {
        var a = CreateGridEntity(new int2(0, 1), 425);
        var b = CreateGridEntity(new int2(1, 1), 426);
        var c = CreateGridEntity(new int2(1, 0), 427);
        var d = CreateGridEntity(new int2(0, 0), 428);
        var x = CreateGridEntity(new int2(2, 1), 429);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        CreateRigidBody(x);
        var request = CreateRequest(425);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, a);
        CreateForcedAdjacencyConstraint(b, x);
        AddContribution(aBody, request, new int2(0, 1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 2));
        AssertCell(b, new int2(1, 2));
        AssertCell(c, new int2(1, 1));
        AssertCell(d, new int2(0, 1));
        AssertCell(x, new int2(2, 2));
        AssertNoDuplicateCells(a, b, c, d, x);
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_CycleBranchFallsBackToCarryWhenOldCellReservedByCore()
    {
        var a = CreateGridEntity(new int2(0, 1), 431);
        var b = CreateGridEntity(new int2(1, 1), 432);
        var c = CreateGridEntity(new int2(1, 0), 433);
        var d = CreateGridEntity(new int2(0, 0), 434);
        var x = CreateGridEntity(new int2(2, 1), 435);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        CreateRigidBody(x);
        var request = CreateRequest(431);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, a);
        CreateForcedAdjacencyConstraint(b, x);
        AddContribution(aBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(1, 1));
        AssertCell(b, new int2(1, 0));
        AssertCell(c, new int2(0, 0));
        AssertCell(d, new int2(0, 1));
        AssertCell(x, new int2(2, 0));
        AssertNoDuplicateCells(a, b, c, d, x);
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_CycleDirectBranchPushRotatesCore()
    {
        var a = CreateGridEntity(new int2(0, 2), 441);
        var b = CreateGridEntity(new int2(0, 1), 442);
        var c = CreateGridEntity(new int2(0, 0), 443);
        var d = CreateGridEntity(new int2(-1, 0), 444);
        var e = CreateGridEntity(new int2(-2, 0), 445);
        var f = CreateGridEntity(new int2(-2, 1), 446);
        var g = CreateGridEntity(new int2(-2, 2), 447);
        var h = CreateGridEntity(new int2(-1, 2), 448);
        var x = CreateGridEntity(new int2(-3, 0), 449);
        CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        CreateRigidBody(e);
        CreateRigidBody(f);
        CreateRigidBody(g);
        CreateRigidBody(h);
        var xBody = CreateRigidBody(x);
        var request = CreateRequest(441);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, e);
        CreateForcedAdjacencyConstraint(e, f);
        CreateForcedAdjacencyConstraint(f, g);
        CreateForcedAdjacencyConstraint(g, h);
        CreateForcedAdjacencyConstraint(h, a);
        CreateForcedAdjacencyConstraint(e, x);
        AddContribution(xBody, request, new int2(0, 1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 1));
        AssertCell(b, new int2(0, 0));
        AssertCell(c, new int2(-1, 0));
        AssertCell(d, new int2(-2, 0));
        AssertCell(e, new int2(-2, 1));
        AssertCell(f, new int2(-2, 2));
        AssertCell(g, new int2(-1, 2));
        AssertCell(h, new int2(0, 2));
        AssertCell(x, new int2(-3, 1));
        AssertNoDuplicateCells(a, b, c, d, e, f, g, h, x);
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_UniqueTractionBranchCyclicShiftsCycle()
    {
        var a = CreateGridEntity(new int2(0, 2), 491);
        var b = CreateGridEntity(new int2(0, 1), 492);
        var c = CreateGridEntity(new int2(0, 0), 493);
        var d = CreateGridEntity(new int2(-1, 0), 494);
        var e = CreateGridEntity(new int2(-2, 0), 495);
        var f = CreateGridEntity(new int2(-2, 1), 496);
        var g = CreateGridEntity(new int2(-2, 2), 497);
        var h = CreateGridEntity(new int2(-1, 2), 498);
        var p = CreateGridEntity(new int2(-3, -2), 499);
        var q = CreateGridEntity(new int2(-3, -1), 500);
        var r = CreateGridEntity(new int2(-3, 0), 501);
        CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        CreateRigidBody(e);
        CreateRigidBody(f);
        CreateRigidBody(g);
        CreateRigidBody(h);
        var pBody = CreateRigidBody(p);
        CreateRigidBody(q);
        CreateRigidBody(r);
        var request = CreateRequest(491);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, e);
        CreateForcedAdjacencyConstraint(e, f);
        CreateForcedAdjacencyConstraint(f, g);
        CreateForcedAdjacencyConstraint(g, h);
        CreateForcedAdjacencyConstraint(h, a);
        CreateForcedAdjacencyConstraint(p, q);
        CreateForcedAdjacencyConstraint(q, r);
        CreateForcedAdjacencyConstraint(r, e);
        AddContribution(pBody, request, new int2(0, 1), 10);

        RunMovementPipeline(10);

        AssertCell(p, new int2(-3, -1));
        AssertCell(q, new int2(-3, 0));
        AssertCell(r, new int2(-3, 1));
        AssertCell(e, new int2(-2, 1));
        AssertCell(f, new int2(-2, 2));
        AssertCell(g, new int2(-1, 2));
        AssertCell(h, new int2(0, 2));
        AssertCell(a, new int2(0, 1));
        AssertCell(b, new int2(0, 0));
        AssertCell(c, new int2(-1, 0));
        AssertCell(d, new int2(-2, 0));
        AssertNoDuplicateCells(a, b, c, d, e, f, g, h, p, q, r);
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_UniqueTractionBranchTranslatesWhenEntryCannotShift()
    {
        var a = CreateGridEntity(new int2(0, 2), 502);
        var b = CreateGridEntity(new int2(0, 1), 503);
        var c = CreateGridEntity(new int2(0, 0), 504);
        var d = CreateGridEntity(new int2(-1, 0), 505);
        var e = CreateGridEntity(new int2(-2, 0), 506);
        var f = CreateGridEntity(new int2(-2, 1), 507);
        var g = CreateGridEntity(new int2(-2, 2), 508);
        var h = CreateGridEntity(new int2(-1, 2), 509);
        var p = CreateGridEntity(new int2(-3, -2), 510);
        var q = CreateGridEntity(new int2(-3, -1), 511);
        var r = CreateGridEntity(new int2(-3, 0), 512);
        CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        CreateRigidBody(e);
        CreateRigidBody(f);
        CreateRigidBody(g);
        CreateRigidBody(h);
        var pBody = CreateRigidBody(p);
        CreateRigidBody(q);
        CreateRigidBody(r);
        var request = CreateRequest(502);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, e);
        CreateForcedAdjacencyConstraint(e, f);
        CreateForcedAdjacencyConstraint(f, g);
        CreateForcedAdjacencyConstraint(g, h);
        CreateForcedAdjacencyConstraint(h, a);
        CreateForcedAdjacencyConstraint(p, q);
        CreateForcedAdjacencyConstraint(q, r);
        CreateForcedAdjacencyConstraint(r, e);
        AddContribution(pBody, request, new int2(-1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 1));
        AssertCell(b, new int2(0, 0));
        AssertCell(c, new int2(0, -1));
        AssertCell(d, new int2(-1, -1));
        AssertCell(e, new int2(-2, -1));
        AssertCell(f, new int2(-2, 0));
        AssertCell(g, new int2(-2, 1));
        AssertCell(h, new int2(-1, 1));
        AssertCell(p, new int2(-4, -2));
        AssertCell(q, new int2(-3, -2));
        AssertCell(r, new int2(-3, -1));
        AssertNoDuplicateCells(a, b, c, d, e, f, g, h, p, q, r);
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_TractionRingWithPassiveBranchCyclicShifts()
    {
        var a = CreateGridEntity(new int2(4, 6), 548);
        var b = CreateGridEntity(new int2(4, 5), 549);
        var c = CreateGridEntity(new int2(4, 4), 550);
        var r0 = CreateGridEntity(new int2(3, 4), 551);
        var r1 = CreateGridEntity(new int2(3, 3), 552);
        var r2 = CreateGridEntity(new int2(3, 2), 553);
        var r3 = CreateGridEntity(new int2(2, 2), 554);
        var r4 = CreateGridEntity(new int2(1, 2), 555);
        var r5 = CreateGridEntity(new int2(1, 3), 556);
        var r6 = CreateGridEntity(new int2(1, 4), 557);
        var r7 = CreateGridEntity(new int2(2, 4), 558);
        var s0 = CreateGridEntity(new int2(0, 2), 559);
        var s1 = CreateGridEntity(new int2(0, 1), 560);
        var s2 = CreateGridEntity(new int2(0, 0), 561);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(r0);
        CreateRigidBody(r1);
        CreateRigidBody(r2);
        CreateRigidBody(r3);
        CreateRigidBody(r4);
        CreateRigidBody(r5);
        CreateRigidBody(r6);
        CreateRigidBody(r7);
        CreateRigidBody(s0);
        CreateRigidBody(s1);
        CreateRigidBody(s2);
        var request = CreateRequest(548);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, r0);
        CreateForcedAdjacencyConstraint(r0, r1);
        CreateForcedAdjacencyConstraint(r1, r2);
        CreateForcedAdjacencyConstraint(r2, r3);
        CreateForcedAdjacencyConstraint(r3, r4);
        CreateForcedAdjacencyConstraint(r4, r5);
        CreateForcedAdjacencyConstraint(r5, r6);
        CreateForcedAdjacencyConstraint(r6, r7);
        CreateForcedAdjacencyConstraint(r7, r0);
        CreateForcedAdjacencyConstraint(r4, s0);
        CreateForcedAdjacencyConstraint(s0, s1);
        CreateForcedAdjacencyConstraint(s1, s2);
        AddContribution(aBody, request, new int2(0, -1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(4, 5));
        AssertCell(b, new int2(4, 4));
        AssertCell(c, new int2(4, 3));
        AssertCell(r0, new int2(3, 3));
        AssertCell(r1, new int2(3, 2));
        AssertCell(r2, new int2(2, 2));
        AssertCell(r3, new int2(1, 2));
        AssertCell(r4, new int2(1, 3));
        AssertCell(r5, new int2(1, 4));
        AssertCell(r6, new int2(2, 4));
        AssertCell(r7, new int2(3, 4));
        AssertCell(s0, new int2(0, 3));
        AssertCell(s1, new int2(0, 2));
        AssertCell(s2, new int2(0, 1));
        AssertNoDuplicateCells(a, b, c, r0, r1, r2, r3, r4, r5, r6, r7, s0, s1, s2);
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_TractionRingWithPassiveBranchUsesAnchorFallback()
    {
        var a = CreateGridEntity(new int2(4, 6), 562);
        var b = CreateGridEntity(new int2(4, 5), 563);
        var c = CreateGridEntity(new int2(4, 4), 564);
        var r0 = CreateGridEntity(new int2(3, 4), 565);
        var r1 = CreateGridEntity(new int2(3, 3), 566);
        var r2 = CreateGridEntity(new int2(3, 2), 567);
        var r3 = CreateGridEntity(new int2(2, 2), 568);
        var r4 = CreateGridEntity(new int2(1, 2), 569);
        var r5 = CreateGridEntity(new int2(1, 3), 570);
        var r6 = CreateGridEntity(new int2(1, 4), 571);
        var r7 = CreateGridEntity(new int2(2, 4), 572);
        var s0 = CreateGridEntity(new int2(0, 2), 573);
        var s1 = CreateGridEntity(new int2(0, 1), 574);
        var s2 = CreateGridEntity(new int2(0, 0), 575);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(r0);
        CreateRigidBody(r1);
        CreateRigidBody(r2);
        CreateRigidBody(r3);
        CreateRigidBody(r4);
        CreateRigidBody(r5);
        CreateRigidBody(r6);
        CreateRigidBody(r7);
        CreateRigidBody(s0);
        CreateRigidBody(s1);
        CreateRigidBody(s2);
        var request = CreateRequest(562);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, r0);
        CreateForcedAdjacencyConstraint(r0, r1);
        CreateForcedAdjacencyConstraint(r1, r2);
        CreateForcedAdjacencyConstraint(r2, r3);
        CreateForcedAdjacencyConstraint(r3, r4);
        CreateForcedAdjacencyConstraint(r4, r5);
        CreateForcedAdjacencyConstraint(r5, r6);
        CreateForcedAdjacencyConstraint(r6, r7);
        CreateForcedAdjacencyConstraint(r7, r0);
        CreateForcedAdjacencyConstraint(r4, s0);
        CreateForcedAdjacencyConstraint(s0, s1);
        CreateForcedAdjacencyConstraint(s1, s2);
        AddContribution(aBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(5, 6));
        AssertCell(b, new int2(4, 6));
        AssertCell(c, new int2(4, 5));
        AssertCell(r0, new int2(3, 5));
        AssertCell(r1, new int2(3, 4));
        AssertCell(r2, new int2(3, 3));
        AssertCell(r3, new int2(2, 3));
        AssertCell(r4, new int2(1, 3));
        AssertCell(r5, new int2(1, 4));
        AssertCell(r6, new int2(1, 5));
        AssertCell(r7, new int2(2, 5));
        AssertCell(s0, new int2(0, 3));
        AssertCell(s1, new int2(0, 2));
        AssertCell(s2, new int2(0, 1));
        AssertNoDuplicateCells(a, b, c, r0, r1, r2, r3, r4, r5, r6, r7, s0, s1, s2);
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_BranchingTractionPathFails()
    {
        var a = CreateGridEntity(new int2(0, 2), 513);
        var b = CreateGridEntity(new int2(0, 1), 514);
        var c = CreateGridEntity(new int2(0, 0), 515);
        var d = CreateGridEntity(new int2(-1, 0), 516);
        var e = CreateGridEntity(new int2(-2, 0), 517);
        var f = CreateGridEntity(new int2(-2, 1), 518);
        var g = CreateGridEntity(new int2(-2, 2), 519);
        var h = CreateGridEntity(new int2(-1, 2), 520);
        var p = CreateGridEntity(new int2(-3, -2), 521);
        var q = CreateGridEntity(new int2(-3, -1), 522);
        var r = CreateGridEntity(new int2(-3, 0), 523);
        var s = CreateGridEntity(new int2(-4, -1), 524);
        CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        CreateRigidBody(e);
        CreateRigidBody(f);
        CreateRigidBody(g);
        CreateRigidBody(h);
        var pBody = CreateRigidBody(p);
        CreateRigidBody(q);
        CreateRigidBody(r);
        CreateRigidBody(s);
        var request = CreateRequest(513);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, e);
        CreateForcedAdjacencyConstraint(e, f);
        CreateForcedAdjacencyConstraint(f, g);
        CreateForcedAdjacencyConstraint(g, h);
        CreateForcedAdjacencyConstraint(h, a);
        CreateForcedAdjacencyConstraint(p, q);
        CreateForcedAdjacencyConstraint(q, r);
        CreateForcedAdjacencyConstraint(q, s);
        CreateForcedAdjacencyConstraint(r, e);
        AddContribution(pBody, request, new int2(0, 1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 2));
        AssertCell(e, new int2(-2, 0));
        AssertCell(p, new int2(-3, -2));
        AssertCell(q, new int2(-3, -1));
        AssertCell(r, new int2(-3, 0));
        AssertCell(s, new int2(-4, -1));
        AssertTerminal(request, BehaviorResultClasses.Failed, "ForcedAdjacencyInvalidCorrection");
    }

    [Test]
    public void ForcedAdjacencyConstraint_MultiEntryTractionPathFails()
    {
        var a = CreateGridEntity(new int2(0, 2), 525);
        var b = CreateGridEntity(new int2(0, 1), 526);
        var c = CreateGridEntity(new int2(0, 0), 527);
        var d = CreateGridEntity(new int2(-1, 0), 528);
        var e = CreateGridEntity(new int2(-2, 0), 529);
        var f = CreateGridEntity(new int2(-2, 1), 530);
        var g = CreateGridEntity(new int2(-2, 2), 531);
        var h = CreateGridEntity(new int2(-1, 2), 532);
        var p = CreateGridEntity(new int2(-3, -2), 533);
        var q = CreateGridEntity(new int2(-3, -1), 534);
        var r = CreateGridEntity(new int2(-3, 0), 535);
        var s = CreateGridEntity(new int2(-3, 1), 536);
        CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        CreateRigidBody(e);
        CreateRigidBody(f);
        CreateRigidBody(g);
        CreateRigidBody(h);
        var pBody = CreateRigidBody(p);
        CreateRigidBody(q);
        CreateRigidBody(r);
        CreateRigidBody(s);
        var request = CreateRequest(525);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, e);
        CreateForcedAdjacencyConstraint(e, f);
        CreateForcedAdjacencyConstraint(f, g);
        CreateForcedAdjacencyConstraint(g, h);
        CreateForcedAdjacencyConstraint(h, a);
        CreateForcedAdjacencyConstraint(p, q);
        CreateForcedAdjacencyConstraint(q, r);
        CreateForcedAdjacencyConstraint(q, s);
        CreateForcedAdjacencyConstraint(r, e);
        CreateForcedAdjacencyConstraint(s, f);
        AddContribution(pBody, request, new int2(0, 1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 2));
        AssertCell(e, new int2(-2, 0));
        AssertCell(f, new int2(-2, 1));
        AssertCell(p, new int2(-3, -2));
        AssertCell(q, new int2(-3, -1));
        AssertCell(r, new int2(-3, 0));
        AssertCell(s, new int2(-3, 1));
        AssertTerminal(request, BehaviorResultClasses.Failed, "ForcedAdjacencyInvalidCorrection");
    }

    [Test]
    public void ForcedAdjacencyConstraint_TractionPathWithMultipleRootsFails()
    {
        var a = CreateGridEntity(new int2(0, 2), 537);
        var b = CreateGridEntity(new int2(0, 1), 538);
        var c = CreateGridEntity(new int2(0, 0), 539);
        var d = CreateGridEntity(new int2(-1, 0), 540);
        var e = CreateGridEntity(new int2(-2, 0), 541);
        var f = CreateGridEntity(new int2(-2, 1), 542);
        var g = CreateGridEntity(new int2(-2, 2), 543);
        var h = CreateGridEntity(new int2(-1, 2), 544);
        var p = CreateGridEntity(new int2(-3, -2), 545);
        var q = CreateGridEntity(new int2(-3, -1), 546);
        var r = CreateGridEntity(new int2(-3, 0), 547);
        CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        CreateRigidBody(e);
        CreateRigidBody(f);
        CreateRigidBody(g);
        CreateRigidBody(h);
        var pBody = CreateRigidBody(p);
        var qBody = CreateRigidBody(q);
        CreateRigidBody(r);
        var request = CreateRequest(537);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, e);
        CreateForcedAdjacencyConstraint(e, f);
        CreateForcedAdjacencyConstraint(f, g);
        CreateForcedAdjacencyConstraint(g, h);
        CreateForcedAdjacencyConstraint(h, a);
        CreateForcedAdjacencyConstraint(p, q);
        CreateForcedAdjacencyConstraint(q, r);
        CreateForcedAdjacencyConstraint(r, e);
        AddContribution(pBody, request, new int2(0, 1), 10);
        AddContribution(qBody, request, new int2(0, 1), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 2));
        AssertCell(e, new int2(-2, 0));
        AssertCell(p, new int2(-3, -2));
        AssertCell(q, new int2(-3, -1));
        AssertCell(r, new int2(-3, 0));
        AssertTerminal(request, BehaviorResultClasses.Failed, "ForcedAdjacencyInvalidCorrection");
    }

    [Test]
    public void ForcedAdjacencyConstraint_CycleBranchCarryConflictFails()
    {
        var a = CreateGridEntity(new int2(0, 1), 451);
        var b = CreateGridEntity(new int2(1, 1), 452);
        var c = CreateGridEntity(new int2(1, 0), 453);
        var d = CreateGridEntity(new int2(0, 0), 454);
        var x = CreateGridEntity(new int2(2, 1), 455);
        var y = CreateGridEntity(new int2(2, 0), 456);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        CreateRigidBody(x);
        CreateRigidBody(y);
        var request = CreateRequest(451);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, a);
        CreateForcedAdjacencyConstraint(b, x);
        CreateForcedAdjacencyConstraint(c, y);
        AddContribution(aBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 1));
        AssertCell(b, new int2(1, 1));
        AssertCell(c, new int2(1, 0));
        AssertCell(d, new int2(0, 0));
        AssertCell(x, new int2(2, 1));
        AssertCell(y, new int2(2, 0));
        AssertTerminal(request, BehaviorResultClasses.Failed, "ForcedAdjacencyInvalidCorrection");
    }

    [Test]
    public void ForcedAdjacencyConstraint_CycleWithChordFails()
    {
        var a = CreateGridEntity(new int2(0, 1), 461);
        var b = CreateGridEntity(new int2(1, 1), 462);
        var c = CreateGridEntity(new int2(1, 0), 463);
        var d = CreateGridEntity(new int2(0, 0), 464);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(c);
        CreateRigidBody(d);
        var request = CreateRequest(461);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        CreateForcedAdjacencyConstraint(c, d);
        CreateForcedAdjacencyConstraint(d, a);
        CreateForcedAdjacencyConstraint(a, c);
        AddContribution(aBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 1));
        AssertCell(b, new int2(1, 1));
        AssertCell(c, new int2(1, 0));
        AssertCell(d, new int2(0, 0));
        AssertTerminal(request, BehaviorResultClasses.Failed, "ForcedAdjacencyInvalidCorrection");
    }

    [Test]
    public void ForcedAdjacencyConstraint_RigidBodyEndpointMovesWholeBodyAndLinkedBody()
    {
        var a = CreateGridEntity(new int2(0, 0), 51);
        var carrier = CreateGridEntity(new int2(0, 1), 52);
        var b = CreateGridEntity(new int2(-1, 0), 53);
        var compositeBody = CreateRigidBody(a, carrier);
        CreateRigidBody(b);
        var request = CreateRequest(51);
        CreateForcedAdjacencyConstraint(a, b);
        AddContribution(compositeBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(1, 0));
        AssertCell(carrier, new int2(1, 1));
        AssertCell(b, new int2(0, 0));
        AssertSucceeded(request);
    }

    [Test]
    public void ForcedAdjacencyConstraint_SameBodyEdgeIgnored()
    {
        var a = CreateGridEntity(new int2(0, 0), 61);
        var b = CreateGridEntity(new int2(0, 1), 62);
        var body = CreateRigidBody(a, b);
        var request = CreateRequest(61);
        CreateForcedAdjacencyConstraint(a, b);
        AddContribution(body, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        forcedAdjacencySystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(body).Length, Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
    }

    [Test]
    public void ForcedAdjacencyConstraint_MultipleRootsDifferentDirectionsConflict()
    {
        var a = CreateGridEntity(new int2(0, 0), 71);
        var b = CreateGridEntity(new int2(-1, 0), 72);
        var c = CreateGridEntity(new int2(-2, 0), 73);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        var cBody = CreateRigidBody(c);
        var requestA = CreateRequest(71);
        var requestC = CreateRequest(72);
        CreateForcedAdjacencyConstraint(a, b);
        CreateForcedAdjacencyConstraint(b, c);
        AddContribution(aBody, requestA, new int2(1, 0), 10);
        AddContribution(cBody, requestC, new int2(0, 1), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        forcedAdjacencySystem.Update();

        AssertTerminal(requestA, BehaviorResultClasses.Failed, "ForcedAdjacencyConflictingCorrection");
        AssertTerminal(requestC, BehaviorResultClasses.Failed, "ForcedAdjacencyConflictingCorrection");
    }

    [Test]
    public void ForcedAdjacencyConstraint_SameRequestSameDirectionDoesNotDuplicateContribution()
    {
        var a = CreateGridEntity(new int2(0, 0), 81);
        var b = CreateGridEntity(new int2(-1, 0), 82);
        var aBody = CreateRigidBody(a);
        var bBody = CreateRigidBody(b);
        var request = CreateRequest(81);
        CreateForcedAdjacencyConstraint(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);
        AddContribution(bBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        forcedAdjacencySystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(aBody).Length, Is.EqualTo(1));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(bBody).Length, Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
    }

    [Test]
    public void ForcedAdjacencyConstraint_SeparatedEdgeTouchedByMoveFails()
    {
        var a = CreateGridEntity(new int2(0, 0), 91);
        var b = CreateGridEntity(new int2(3, 0), 92);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        var request = CreateRequest(91);
        CreateForcedAdjacencyConstraint(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 0));
        AssertCell(b, new int2(3, 0));
        AssertTerminal(request, BehaviorResultClasses.Failed, "ForcedAdjacencyInvalidCorrection");
    }

    [Test]
    public void ForcedAdjacencyConstraint_WallBlockerPreventsPartialCommit()
    {
        var a = CreateGridEntity(new int2(0, 0), 101);
        var b = CreateGridEntity(new int2(-1, 0), 102);
        CreateGridEntity(new int2(1, 0), 103);
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        var request = CreateRequest(101);
        CreateForcedAdjacencyConstraint(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10);

        AssertCell(a, new int2(0, 0));
        AssertCell(b, new int2(-1, 0));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
    }

    [Test]
    public void ForcedAdjacencyConstraint_PushableBlockerCreatesPushRequestWithoutPartialCommit()
    {
        var a = CreateGridEntity(new int2(0, 0), 111);
        var b = CreateGridEntity(new int2(-1, 0), 112);
        var box = CreateGridEntity(new int2(1, 0), 113);
        entityManager.AddComponentData(box, new PushableTag());
        var aBody = CreateRigidBody(a);
        CreateRigidBody(b);
        CreateRigidBody(box);
        var request = CreateRequest(111, BehaviorMovePushRequestTypes.PushRequest);
        CreateForcedAdjacencyConstraint(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);

        RunMovementPipeline(10, runDownstream: true, commit: false);

        AssertCell(a, new int2(0, 0));
        AssertCell(b, new int2(-1, 0));
        AssertCell(box, new int2(1, 0));
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(Count<BehaviorPushRequestInput>(), Is.EqualTo(1));
    }

    [Test]
    public void ForcedAdjacencyConstraint_DependentPushableBlockerCreatesPushRequestWithoutDistanceTerminal()
    {
        var root = CreateGridEntity(new int2(-3, 3), 161);
        var vertical0 = CreateGridEntity(new int2(-3, 2), 162);
        var vertical1 = CreateGridEntity(new int2(-3, 1), 163);
        var tail = CreateGridEntity(new int2(-3, 0), 164);
        var box = CreateGridEntity(new int2(-3, -1), 165);
        entityManager.AddComponentData(box, new PushableTag());
        var rootBody = CreateRigidBody(root);
        CreateRigidBody(vertical0);
        CreateRigidBody(vertical1);
        CreateRigidBody(tail);
        CreateRigidBody(box);
        var request = CreateRequest(161, BehaviorMovePushRequestTypes.PushRequest);
        CreateForcedAdjacencyConstraint(root, vertical0);
        CreateForcedAdjacencyConstraint(vertical0, vertical1);
        CreateForcedAdjacencyConstraint(vertical1, tail);
        AddContribution(rootBody, request, new int2(0, -1), 10);

        RunMovementPipeline(10, runDownstream: true, commit: false);

        AssertCell(root, new int2(-3, 3));
        AssertCell(vertical0, new int2(-3, 2));
        AssertCell(vertical1, new int2(-3, 1));
        AssertCell(tail, new int2(-3, 0));
        AssertCell(box, new int2(-3, -1));
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(Count<BehaviorPushRequestInput>(), Is.EqualTo(1));
    }

    [Test]
    public void ForcedAdjacencyConstraint_DoesNotWriteGridGraphPlanResultOrPresentationFacts()
    {
        var a = CreateGridEntity(new int2(0, 0), 121);
        var b = CreateGridEntity(new int2(-1, 0), 122);
        var aBody = CreateRigidBody(a);
        var request = CreateRequest(121);
        var edge = CreateForcedAdjacencyConstraint(a, b);
        AddContribution(aBody, request, new int2(1, 0), 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        var beforeGraphEdges = Count<GraphEdge>();

        forcedAdjacencySystem.Update();

        Assert.That(Count<GraphEdge>(), Is.EqualTo(beforeGraphEdges));
        Assert.That(entityManager.HasComponent<GraphEdge>(edge), Is.True);
        Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(edge), Is.True);
        AssertCell(a, new int2(0, 0));
        AssertCell(b, new int2(-1, 0));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
    }

    private void RunMovementPipeline(uint tick, bool runDownstream = false, bool commit = true)
    {
        SetTick(tick, TickPipelineFlags.BehaviorVm);
        BuildGridIndex(tick);
        forcedAdjacencySystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        forcedAdjacencyDistanceSystem.Update();
        planBuildSystem.Update();

        if (runDownstream)
        {
            blockedByPushableSystem.Update();
        }

        arbitrationSystem.Update();

        if (commit)
        {
            SetTick(tick, TickPipelineFlags.Commit);
            commitSystem.Update();
        }
    }

    private BehaviorMovementContribution GetContribution(Entity body, int index)
    {
        return entityManager.GetBuffer<BehaviorMovementContribution>(body)[index];
    }

    private void AssertCell(Entity entity, int2 expected)
    {
        Assert.That(entityManager.GetComponentData<GridPosition>(entity).Value, Is.EqualTo(expected));
    }

    private void AssertSucceeded(Entity request)
    {
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
    }

    private void AssertNoDuplicateCells(params Entity[] entities)
    {
        for (int i = 0; i < entities.Length; i++)
        {
            var left = entityManager.GetComponentData<GridPosition>(entities[i]).Value;

            for (int j = i + 1; j < entities.Length; j++)
            {
                var right = entityManager.GetComponentData<GridPosition>(entities[j]).Value;
                Assert.That(right, Is.Not.EqualTo(left));
            }
        }
    }

    private void AssertTerminal(Entity request, BehaviorResultClassId resultClass, string detail)
    {
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(resultClass));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo(detail));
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

        for (int i = 0; i < members.Length; i++)
        {
            entityManager.AddComponentData(members[i], new BodyMemberOwner<RigidBodyScopeTag> { Body = body });
        }

        return body;
    }

    private Entity CreateForcedAdjacencyConstraint(Entity endpointA, Entity endpointB)
    {
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = endpointA, B = endpointB });
        entityManager.AddComponentData(edge, new ForcedAdjacencyConstraintEdgeTag());
        return edge;
    }

    private Entity CreateRequest(uint sequence)
    {
        return CreateRequest(sequence, new BehaviorRequestTypeId { Value = 1001 });
    }

    private Entity CreateRequest(uint sequence, BehaviorRequestTypeId requestTypeId)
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
            RequestTypeId = requestTypeId,
            CreatedTick = 1,
            Priority = 1
        });
        return request;
    }

    private void AddContribution(Entity body, Entity request, int2 direction, uint tick)
    {
        AddContribution(body, request, direction, tick, BehaviorMovementContributionLinkMode.DrivesLinkedMovement);
    }

    private void AddContribution(
        Entity body,
        Entity request,
        int2 direction,
        uint tick,
        BehaviorMovementContributionLinkMode linkMode)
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
            LinkMode = linkMode,
            Tick = tick,
            Priority = behaviorRequest.Priority,
            StableSortKey = behaviorRequest.RequestId.Value
        });
    }

    private void BuildGridIndex(uint tick)
    {
        SetTick(tick, TickPipelineFlags.BehaviorVm | TickPipelineFlags.ActiveGameplay);
        spatialIndexSystem.Update();
        SetTick(tick, TickPipelineFlags.BehaviorVm);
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
            RuntimeId = new BehaviorRuntimeId { Value = 405 },
            LocalSequence = sequence
        };
    }
}

using NUnit.Framework;
using System.IO;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

public sealed class BehaviorMovePushTests
{
    private World world;
    private EntityManager entityManager;
    private GridSpatialIndexBuildSystem gridSpatialIndexSystem;
    private RigidBodyMemberOwnerIndexSystem rigidBodyOwnerIndexSystem;
    private BehaviorConsequenceRequestReadySystem consequenceReadySystem;
    private BehaviorRequestReadyTickGateSystem readyTickGateSystem;
    private BehaviorMoveRequestDeclarationSystem moveDeclarationSystem;
    private BehaviorPushRequestDeclarationSystem pushDeclarationSystem;
    private BehaviorResolverDeclarationCountResetSystem declarationCountResetSystem;
    private TargetScopedBodyStrategyDeclarationSystem targetStrategyDeclarationSystem;
    private RigidBodyScopeDeclarationSystem rigidScopeDeclarationSystem;
    private BehaviorPropagationResolverSystem resolverValidationSystem;
    private RigidTargetScopedBodyResolverSystem rigidResolverSystem;
    private BehaviorClaimCandidateSystem claimCandidateSystem;
    private BehaviorClaimArbitrationSystem claimArbitrationSystem;
    private BehaviorMovePushMovementContributionSystem contributionSystem;
    private BehaviorMovementContributionReducerSystem reducerSystem;
    private BehaviorMovementSolveSystem solveSystem;
    private BehaviorMovementPlanBuildSystem planBuildSystem;
    private BehaviorMovePushBlockedByPushableSystem blockedByPushableSystem;
    private BehaviorPlanArbitrationSystem planArbitrationSystem;
    private BehaviorGridPositionCommitSystem commitSystem;
    private BehaviorRequestResultLifecycleSystem lifecycleSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorMovePushTests");
        entityManager = world.EntityManager;
        gridSpatialIndexSystem = world.CreateSystemManaged<GridSpatialIndexBuildSystem>();
        rigidBodyOwnerIndexSystem = world.CreateSystemManaged<RigidBodyMemberOwnerIndexSystem>();
        consequenceReadySystem = world.CreateSystemManaged<BehaviorConsequenceRequestReadySystem>();
        readyTickGateSystem = world.CreateSystemManaged<BehaviorRequestReadyTickGateSystem>();
        moveDeclarationSystem = world.CreateSystemManaged<BehaviorMoveRequestDeclarationSystem>();
        pushDeclarationSystem = world.CreateSystemManaged<BehaviorPushRequestDeclarationSystem>();
        declarationCountResetSystem = world.CreateSystemManaged<BehaviorResolverDeclarationCountResetSystem>();
        targetStrategyDeclarationSystem = world.CreateSystemManaged<TargetScopedBodyStrategyDeclarationSystem>();
        rigidScopeDeclarationSystem = world.CreateSystemManaged<RigidBodyScopeDeclarationSystem>();
        resolverValidationSystem = world.CreateSystemManaged<BehaviorPropagationResolverSystem>();
        rigidResolverSystem = world.CreateSystemManaged<RigidTargetScopedBodyResolverSystem>();
        claimCandidateSystem = world.CreateSystemManaged<BehaviorClaimCandidateSystem>();
        claimArbitrationSystem = world.CreateSystemManaged<BehaviorClaimArbitrationSystem>();
        contributionSystem = world.CreateSystemManaged<BehaviorMovePushMovementContributionSystem>();
        reducerSystem = world.CreateSystemManaged<BehaviorMovementContributionReducerSystem>();
        solveSystem = world.CreateSystemManaged<BehaviorMovementSolveSystem>();
        planBuildSystem = world.CreateSystemManaged<BehaviorMovementPlanBuildSystem>();
        blockedByPushableSystem = world.CreateSystemManaged<BehaviorMovePushBlockedByPushableSystem>();
        planArbitrationSystem = world.CreateSystemManaged<BehaviorPlanArbitrationSystem>();
        commitSystem = world.CreateSystemManaged<BehaviorGridPositionCommitSystem>();
        lifecycleSystem = world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void MovePushRequestDataUsesStableTypesAndExplicitPushMetadata()
    {
        var box = CreateGridEntity(new int2(2, 2), 9, pushable: true);
        var push = CreatePushRequest(14, box, new int2(0, 1), readyTick: 80);

        var request = entityManager.GetComponentData<BehaviorRequest>(push);
        var input = entityManager.GetComponentData<BehaviorPushRequestInput>(push);

        Assert.That(BehaviorMovePushRequestTypes.IsMove(BehaviorMovePushRequestTypes.MoveRequest), Is.True);
        Assert.That(BehaviorMovePushRequestTypes.IsPush(BehaviorMovePushRequestTypes.PushRequest), Is.True);
        Assert.That(BehaviorMovePushRequestTypes.IsMoveOrPush(request.RequestTypeId), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorRequestReadyTick>(push).ReadyTick, Is.EqualTo(80));
        Assert.That(input.Direction, Is.EqualTo(new int2(0, 1)));
        Assert.That(input.SourceRequestId.LocalSequence, Is.EqualTo(914));
        Assert.That(input.SourceEntity, Is.EqualTo(Entity.Null));
        Assert.That(input.CausalityTick, Is.EqualTo(79));
        Assert.That(input.CausalityId, Is.EqualTo(14));
    }

    [Test]
    public void MovePushDeclarationSystemsDoNotProduceConsequencesOrAuthorityFacts()
    {
        var actor = CreateGridEntity(new int2(0, 0), 36);
        var body = CreateRigidBody(actor);
        var request = CreateMoveRequest(22, actor, GridDirection.Right);
        SetTick(113, TickPipelineFlags.BehaviorVm);

        moveDeclarationSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestDeclaration>(request), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorGridDisplacementInput>(request), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorResolveWithTargetScopedBody>(request), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorResolveScope<RigidBodyScopeTag>>(request), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(body), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorGridDisplacementEffect>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorPlanConflictKey>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
    }

    [Test]
    public void GeneratedStaticCatalogDeclaresMoveIdsWithoutRuntimeValues()
    {
        Assert.That(BehaviorGeneratedStaticRequestCatalog.TryGetRequestDeclaration(
            BehaviorMovePushRequestTypes.MoveRequest,
            out var declaration), Is.True);

        Assert.That(declaration.RequestTypeId.Value, Is.EqualTo(BehaviorMovePushRequestTypes.Move));
        Assert.That(declaration.ModuleId.Value, Is.EqualTo(100));
        Assert.That(declaration.RequiredInputSlotId.Value, Is.EqualTo(BehaviorMovePushStaticIds.GridDisplacementInput.Value));
        Assert.That(declaration.ResolverContractId.Value, Is.EqualTo(BehaviorMovePushStaticIds.TargetScopedRigidBodyResolver.Value));
        Assert.That(declaration.PolicyId.Value, Is.EqualTo(BehaviorCoreStaticIds.NonePolicy.Value));
        Assert.That(declaration.ClaimResourceId.Value, Is.EqualTo(BehaviorCoreStaticIds.NoneClaimResource.Value));
        Assert.That(declaration.MissingInputReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceFailed));
        Assert.That(declaration.TraceLabel.ToString(), Is.EqualTo("Move"));
    }

    [Test]
    public void GeneratedStaticCatalogDeclaresPushIdsWithoutRuntimeValues()
    {
        Assert.That(BehaviorGeneratedStaticRequestCatalog.TryGetRequestDeclaration(
            BehaviorMovePushRequestTypes.PushRequest,
            out var declaration), Is.True);

        Assert.That(declaration.RequestTypeId.Value, Is.EqualTo(BehaviorMovePushRequestTypes.Push));
        Assert.That(declaration.ModuleId.Value, Is.EqualTo(100));
        Assert.That(declaration.RequiredInputSlotId.Value, Is.EqualTo(BehaviorMovePushStaticIds.GridDisplacementInput.Value));
        Assert.That(declaration.ResolverContractId.Value, Is.EqualTo(BehaviorMovePushStaticIds.TargetScopedRigidBodyResolver.Value));
        Assert.That(declaration.PolicyId.Value, Is.EqualTo(BehaviorCoreStaticIds.NonePolicy.Value));
        Assert.That(declaration.ClaimResourceId.Value, Is.EqualTo(BehaviorCoreStaticIds.NoneClaimResource.Value));
        Assert.That(declaration.MissingInputReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceFailed));
        Assert.That(declaration.TraceLabel.ToString(), Is.EqualTo("Push"));
    }

    [Test]
    public void GeneratedStaticCatalogDoesNotIntroduceRuntimeRegistryReflectionOrQueues()
    {
        var catalogText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/BehaviorGeneratedStaticRequestCatalog.cs");
        var contractText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Components/BehaviorStaticConfigComponents.cs");
        var combined = catalogText + contractText;

        Assert.That(combined, Does.Not.Contain("Dictionary<"));
        Assert.That(combined, Does.Not.Contain("NativeHashMap"));
        Assert.That(combined, Does.Not.Contain("Queue<"));
        Assert.That(combined, Does.Not.Contain("Enqueue("));
        Assert.That(combined, Does.Not.Contain("EventBus"));
        Assert.That(combined, Does.Not.Contain("Activator."));
        Assert.That(combined, Does.Not.Contain("GetTypes("));
        Assert.That(combined, Does.Not.Contain("TypeCache"));
        Assert.That(combined, Does.Not.Contain("Direction"));
        Assert.That(combined, Does.Not.Contain("TargetEntity"));
        Assert.That(combined, Does.Not.Contain("Blocker"));
        Assert.That(combined, Does.Not.Contain("Winner"));
        Assert.That(combined, Does.Not.Contain("GridPosition"));
    }

    [Test]
    public void GeneratedStaticConfigDoesNotLiveUnderPipelineFolder()
    {
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/BehaviorGeneratedStaticRequestCatalog.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Components/BehaviorStaticConfigComponents.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Systems/BehaviorGeneratedRequestDeclarationSystem.cs"), Is.True);
        Assert.That(Directory.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Core/Generated"), Is.False);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Core/Components/BehaviorStaticConfigComponents.cs"), Is.False);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Core/Systems/BehaviorGeneratedRequestDeclarationSystem.cs"), Is.False);
    }

    [Test]
    public void CoreStaticIdsDoNotOwnMovementOrRigidBodyIds()
    {
        var staticConfigText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Components/BehaviorStaticConfigComponents.cs");
        var movePushText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Components/BehaviorMovePushRequestComponents.cs");

        Assert.That(staticConfigText, Does.Not.Contain("GridDisplacementInput"));
        Assert.That(staticConfigText, Does.Not.Contain("TargetScopedRigidBodyResolver"));
        Assert.That(movePushText, Does.Contain("BehaviorMovePushStaticIds"));
        Assert.That(movePushText, Does.Contain("GridDisplacementInput"));
        Assert.That(movePushText, Does.Contain("TargetScopedRigidBodyResolver"));
    }

    [Test]
    public void PipelineResultReasonsDoNotOwnMovePushReason()
    {
        var lifecycleText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/Components/BehaviorRequestLifecycleComponents.cs");
        var movePushText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Components/BehaviorMovePushRequestComponents.cs");

        Assert.That(lifecycleText, Does.Not.Contain("PushRequestCreated"));
        Assert.That(movePushText, Does.Contain("BehaviorMovePushResultReasons"));
        Assert.That(BehaviorMovePushResultReasons.PushRequestCreated.Value, Is.EqualTo(9));
        Assert.That(BehaviorMovePushResultReasons.PushRequestCreated.ToString(), Is.EqualTo("9"));
    }

    [Test]
    public void GeneratedIdRegistryMatchesModuleOwnedBoundaryIds()
    {
        AssertGeneratedId("TraceStage", "移动推动Trace阶段", "MovePush", BehaviorMovePushStaticIds.TraceStage.Value);
        AssertGeneratedId("TraceKind", "移动推动声明Trace", "MovePush", BehaviorMovePushStaticIds.DeclaredTraceKind.Value);
        AssertGeneratedId("TraceKind", "推动请求创建Trace", "MovePush", BehaviorMovePushStaticIds.PushRequestCreatedTraceKind.Value);
        AssertGeneratedId("PlanKind", "网格位移计划", "MovementGrid", BehaviorMovementGridPlanStaticIds.GridDisplacementPlan.Value);
        AssertGeneratedId("PlanConflictKey", "写入网格位置冲突键", "MovementGrid", BehaviorMovementGridPlanStaticIds.WriteGridPositionKey.Value);
        AssertGeneratedId("PlanConflictKey", "占用网格单元冲突键", "MovementGrid", BehaviorMovementGridPlanStaticIds.OccupyGridCellKey.Value);
        AssertGeneratedId("PlanConflictKey", "移动目标冲突键", "MovementGrid", BehaviorMovementGridPlanStaticIds.MoveTargetKey.Value);
        AssertGeneratedId("AuthorityFact", "网格位置事实", "MovementGrid", BehaviorMovementGridPlanStaticIds.GridPositionFact.Value);
        AssertGeneratedId("FinalEffect", "写入网格位置效果", "MovementGrid", BehaviorMovementGridPlanStaticIds.WriteGridPositionEffect.Value);
        AssertGeneratedId("FinalEffect", "占用网格单元效果", "MovementGrid", BehaviorMovementGridPlanStaticIds.OccupyGridCellEffect.Value);
        AssertGeneratedId("FinalEffect", "移动目标效果", "MovementGrid", BehaviorMovementGridPlanStaticIds.MoveTargetEffect.Value);
    }

    [Test]
    public void GeneratedDefinitionPushCreatedTransitionMatchesMovePushReasonId()
    {
        var found = false;

        for (int definitionIndex = 0; definitionIndex < BehaviorGeneratedDefinitionCatalog.DefinitionCount; definitionIndex++)
        {
            var definition = BehaviorGeneratedDefinitionCatalog.GetDefinition(definitionIndex);

            for (int i = 0; i < definition.TransitionCount; i++)
            {
                var transition = BehaviorGeneratedDefinitionCatalog.GetTransition(definition.TransitionStart + i);

                if (transition.ResultClassId == BehaviorResultClasses.Succeeded
                    && transition.ReasonMatchMode == BehaviorResultReasonMatchMode.Exact
                    && transition.ReasonId == BehaviorMovePushResultReasons.PushRequestCreated)
                {
                    found = true;
                    break;
                }
            }
        }

        Assert.That(found, Is.True);
    }

    [Test]
    public void MovePushInputTransferAdapterDoesNotProduceConsequencesOrAuthorityFacts()
    {
        var runtime = entityManager.CreateEntity();
        var carrier = entityManager.CreateEntity();
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(runtime, new BehaviorRuntime
        {
            Owner = Entity.Null,
            Anchor = Entity.Null,
            State = BehaviorRuntimeState.Running
        });
        entityManager.AddComponentData(runtime, new BehaviorRuntimeRequestInputTarget
        {
            RequestTypeId = BehaviorMovePushRequestTypes.MoveRequest,
            Target = Entity.Null
        });
        entityManager.AddComponentData(carrier, new BehaviorRuntimeInputCarrier { Runtime = runtime });
        entityManager.AddComponentData(carrier, new MoveDirection { Value = GridDirection.Right });
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            Runtime = runtime,
            RequestTypeId = BehaviorMovePushRequestTypes.MoveRequest
        });
        SetTick(120, TickPipelineFlags.BehaviorVm);

        var startTransfer = world.CreateSystemManaged<BehaviorMovePushStartInputTransferSystem>();
        var requestTransfer = world.CreateSystemManaged<BehaviorMovePushRequestInputTransferSystem>();
        startTransfer.Update();
        requestTransfer.Update();

        Assert.That(entityManager.HasComponent<MoveDirection>(runtime), Is.True);
        Assert.That(entityManager.HasComponent<MoveDirection>(request), Is.True);
        Assert.That(entityManager.GetComponentData<MoveDirection>(request).Value, Is.EqualTo(GridDirection.Right));
        Assert.That(entityManager.HasComponent<GridPosition>(runtime), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorResolveResult>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorPushRequestInput>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorResult>(request), Is.False);
    }

    [Test]
    public void MovePushDeclarationUsesGeneratedStaticCatalogAsRuntimePath()
    {
        var declarationText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Systems/BehaviorMovePushRequestDeclarationSystems.cs");

        Assert.That(declarationText, Does.Contain("BehaviorGeneratedStaticRequestCatalog.TryGetRequestDeclaration"));
        Assert.That(declarationText, Does.Not.Contain("BehaviorMovePushStaticCatalog.TryGetRequestDeclaration"));
    }

    [Test]
    public void MovePushDeclarationMissingRuntimeInputUsesLifecycleTerminalWithoutGuessingDirection()
    {
        var actor = CreateGridEntity(new int2(0, 0), 136);
        var request = CreateMoveRequest(122, actor, GridDirection.Right);
        entityManager.RemoveComponent<MoveDirection>(request);
        SetTick(213, TickPipelineFlags.BehaviorVm);

        moveDeclarationSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestDeclaration>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorGridDisplacementInput>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.True);
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceFailed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("MissingInput:GridDisplacement"));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void GeneratedCatalogMissingModuleDeclarationUsesLifecycleTerminal()
    {
        var actor = CreateGridEntity(new int2(0, 0), 236);
        var request = CreateMoveRequest(222, actor, GridDirection.Right);
        var generatedDeclarationSystem = world.CreateSystemManaged<BehaviorGeneratedRequestDeclarationSystem>();
        SetTick(313, TickPipelineFlags.BehaviorVm);

        generatedDeclarationSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestDeclaration>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorGridDisplacementInput>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.True);
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceFailed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("MissingModuleDeclaration"));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void MissingGeneratedCatalogEntryUsesLifecycleTerminal()
    {
        var actor = CreateGridEntity(new int2(0, 0), 237);
        var request = CreateRequest(223, actor, new BehaviorRequestTypeId { Value = 999999 });
        var generatedDeclarationSystem = world.CreateSystemManaged<BehaviorGeneratedRequestDeclarationSystem>();
        SetTick(314, TickPipelineFlags.BehaviorVm);

        generatedDeclarationSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestDeclaration>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.True);
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceFailed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("MissingRequestDeclarationCatalog"));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void MovePushDeclarationUsesSharedResolverContractWriter()
    {
        var declarationText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Systems/BehaviorMovePushRequestDeclarationSystems.cs");
        var writerText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Declaration/BehaviorResolverContractWriter.cs");

        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Declaration/BehaviorResolverContractWriter.cs"), Is.True);
        Assert.That(declarationText, Does.Contain("BehaviorResolverContractWriter.RequireTargetScopedBody<RigidBodyScopeTag>"));
        Assert.That(declarationText, Does.Not.Contain("new BehaviorResolveWithTargetScopedBody()"));
        Assert.That(declarationText, Does.Not.Contain("new BehaviorResolveScope<RigidBodyScopeTag>()"));
        Assert.That(writerText, Does.Contain("public static void RequireTargetScopedBody<TScope>"));
        Assert.That(writerText, Does.Not.Contain("BehaviorMovePushRequestTypes"));
        Assert.That(writerText, Does.Not.Contain("BehaviorPushRequestInput"));
        Assert.That(writerText, Does.Not.Contain("BehaviorResolveResult"));
        Assert.That(writerText, Does.Not.Contain("BehaviorRequestTerminal"));
        Assert.That(writerText, Does.Not.Contain("BehaviorConsequencePlan"));
        Assert.That(writerText, Does.Not.Contain("BehaviorResult"));
    }

    [Test]
    public void MovePushProducerCreatesMovementContributionsWithoutFinalPlan()
    {
        var actor = CreateGridEntity(new int2(0, 0), 37);
        var box = CreateGridEntity(new int2(3, 0), 38, pushable: true);
        var actorBody = CreateRigidBody(actor);
        var boxBody = CreateRigidBody(box);
        var move = CreateMoveRequest(23, actor, GridDirection.Right);
        var push = CreatePushRequest(24, box, new int2(1, 0), readyTick: 114);
        SetTick(114, TickPipelineFlags.BehaviorVm);
        moveDeclarationSystem.Update();
        pushDeclarationSystem.Update();
        AddResolvedBody(move, actorBody, actor);
        AddResolvedBody(push, boxBody, box);

        consequenceReadySystem.Update();
        contributionSystem.Update();

        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(actorBody).Length, Is.EqualTo(1));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(boxBody).Length, Is.EqualTo(1));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(actorBody)[0].SourceKind, Is.EqualTo(BehaviorMovementContributionSourceKind.Request));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(actorBody)[0].LinkMode, Is.EqualTo(BehaviorMovementContributionLinkMode.DrivesLinkedMovement));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(boxBody)[0].Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetBuffer<BehaviorMovementContribution>(boxBody)[0].LinkMode, Is.EqualTo(BehaviorMovementContributionLinkMode.DrivesLinkedMovement));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(move), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(push), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(move), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(push), Is.False);
        Assert.That(CountPushRequestsForTarget(box, new int2(1, 0)), Is.EqualTo(1));
    }

    [Test]
    public void MovePushProducerRequiresUnifiedConsequenceReadyInput()
    {
        var actor = CreateGridEntity(new int2(0, 0), 137);
        var body = CreateRigidBody(actor);
        var move = CreateMoveRequest(123, actor, GridDirection.Right);
        SetTick(123, TickPipelineFlags.BehaviorVm);
        moveDeclarationSystem.Update();
        AddResolvedBody(move, body, actor);

        contributionSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(body), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorMovementContributionGenerated>(move), Is.False);

        consequenceReadySystem.Update();
        contributionSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(body), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorMovementContributionGenerated>(move), Is.True);
    }

    [Test]
    public void DiagonalMoveDirectionFailsWithoutContribution()
    {
        var actor = CreateGridEntity(new int2(0, 0), 39);
        var body = CreateRigidBody(actor);
        var request = CreateMoveRequest(25, actor, GridDirection.UpRight);
        SetTick(115, TickPipelineFlags.BehaviorVm);
        moveDeclarationSystem.Update();
        AddResolvedBody(request, body, actor);

        consequenceReadySystem.Update();
        contributionSystem.Update();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceFailed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("MissingDirection"));
        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(body), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
    }

    [Test]
    public void ReadyTickGateRequiresBehaviorVmAndDoesNotReopenTerminalRequest()
    {
        var box = CreateGridEntity(new int2(1, 0), 29, pushable: true);
        CreateRigidBody(box);
        var push = CreatePushRequest(15, box, new int2(1, 0), readyTick: 91);

        SetTick(90, TickPipelineFlags.ActiveGameplay);
        readyTickGateSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(push), Is.False);

        SetTick(90, TickPipelineFlags.BehaviorVm);
        readyTickGateSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(push), Is.True);

        entityManager.AddComponentData(push, new BehaviorRequestTerminal
        {
            ResultClassId = BehaviorResultClasses.Blocked,
            ReasonId = BehaviorResultReasons.ConsequenceBlocked,
            Detail = new FixedString64Bytes("AlreadyTerminal"),
            ResultEmitted = 0,
            TerminalTick = 90
        });
        SetTick(91, TickPipelineFlags.BehaviorVm);
        readyTickGateSystem.Update();
        pushDeclarationSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorRequestDeclaration>(push), Is.False);
    }

    [Test]
    public void CommitDoesNotConsumeReadyTickCausalityOrDedupeData()
    {
        var actor = CreateGridEntity(new int2(0, 0), 30);
        var box = CreateGridEntity(new int2(1, 0), 31, pushable: true);
        CreateRigidBody(actor);
        CreateRigidBody(box);
        CreateMoveRequest(16, actor, GridDirection.Right);
        SetTick(100, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        RunBehaviorVmThroughPlan();
        var push = FindPushRequestByTarget(box);

        SetTick(101, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        RunBehaviorVmThroughPlan();
        SetTick(101, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(2, 0)));
        Assert.That(entityManager.HasComponent<BehaviorRequestReadyTick>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorPushRequestInput>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorPushRequestDedupeKey>(push), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorPushCausalitySample>(push), Is.True);
        Assert.That(entityManager.GetBuffer<BehaviorPushCausalitySample>(push).Length, Is.EqualTo(1));
    }

    [Test]
    public void MoveIntoEmptyCellCreatesPlanAndCommitMovesActor()
    {
        var actor = CreateGridEntity(new int2(0, 0), 10);
        CreateRigidBody(actor);
        var request = CreateMoveRequest(1, actor, GridDirection.Right);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();

        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.True);
        Assert.That(entityManager.GetBuffer<BehaviorGridDisplacementEffect>(request)[0].ToCell, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetBuffer<BehaviorPlanConflictKey>(request).Length, Is.EqualTo(3));

        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
    }

    [Test]
    public void MoveIntoNonPushableBlockerIsBlocked()
    {
        var actor = CreateGridEntity(new int2(0, 0), 11);
        var blocker = CreateGridEntity(new int2(1, 0), 12);
        CreateRigidBody(actor);
        var request = CreateMoveRequest(2, actor, GridDirection.Right);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceBlocked));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.GetComponentData<GridPosition>(blocker).Value, Is.EqualTo(new int2(1, 0)));
    }

    [Test]
    public void MoveIntoPushableBlockerCreatesReadyPushWithoutDownstreamPlan()
    {
        var actor = CreateGridEntity(new int2(0, 0), 13);
        var box = CreateGridEntity(new int2(1, 0), 14, pushable: true);
        CreateRigidBody(actor);
        CreateRigidBody(box);
        var request = CreateMoveRequest(3, actor, GridDirection.Right);
        SetTick(20, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        var push = GetSinglePushRequestEntity();
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.GetComponentData<BehaviorRequest>(push).Target, Is.EqualTo(box));
        Assert.That(entityManager.GetComponentData<BehaviorRequestReadyTick>(push).ReadyTick, Is.EqualTo(21));
        Assert.That(entityManager.GetComponentData<BehaviorPushRequestInput>(push).Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorPushRequestInput>(push).SourceEntity, Is.EqualTo(request));
        Assert.That(entityManager.HasComponent<BehaviorPushRequestDedupeKey>(push), Is.True);
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));
    }

    [Test]
    public void MoveIntoGameplayPushableTagBlockerCreatesReadyPush()
    {
        var actor = CreateGridEntity(new int2(0, 0), 113);
        var box = CreateGridEntity(new int2(1, 0), 114);
        AddOwnedTag(box, MovementGameplayTags.Pushable);
        CreateRigidBody(actor);
        CreateRigidBody(box);
        var request = CreateMoveRequest(103, actor, GridDirection.Right);
        SetTick(120, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        var push = GetSinglePushRequestEntity();
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(entityManager.GetComponentData<BehaviorRequest>(push).Target, Is.EqualTo(box));
        Assert.That(entityManager.HasComponent<PushableTag>(box), Is.False);
    }

    [Test]
    public void MovementTranslationLockedMemberBlocksWholeRigidBody()
    {
        var actor = CreateGridEntity(new int2(0, 0), 213);
        var linked = CreateGridEntity(new int2(0, 1), 214);
        AddOwnedTag(linked, MovementGameplayTags.TranslationLocked);
        var body = CreateRigidBody(actor, linked);
        var request = CreateMoveRequest(203, actor, GridDirection.Right);
        SetTick(121, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        AddResolvedBody(request, body, actor, linked);
        entityManager.AddComponentData(request, new BehaviorGridDisplacementInput { Direction = new int2(1, 0) });

        RunMovementResolve();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("TranslationLocked"));
        Assert.That(entityManager.HasComponent<BodyMember>(body), Is.True);
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(linked), Is.False);
    }

    [Test]
    public void FuturePushWaitsUntilReadyTickAndThenPassesGate()
    {
        var box = CreateGridEntity(new int2(1, 0), 15, pushable: true);
        CreateRigidBody(box);
        var push = CreatePushRequest(4, box, new int2(1, 0), readyTick: 6);
        SetTick(5, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        readyTickGateSystem.Update();
        moveDeclarationSystem.Update();
        pushDeclarationSystem.Update();
        declarationCountResetSystem.Update();
        targetStrategyDeclarationSystem.Update();
        rigidScopeDeclarationSystem.Update();
        resolverValidationSystem.Update();
        rigidResolverSystem.Update();
        claimCandidateSystem.Update();
        claimArbitrationSystem.Update();
        RunMovementResolve();
        planArbitrationSystem.Update();
        SetTick(5, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorRequestDeclaration>(push), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorResolveResult>(push), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorClaimCandidate>(push), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(push), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(push), Is.False);
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));

        SetTick(6, TickPipelineFlags.BehaviorVm);
        readyTickGateSystem.Update();
        pushDeclarationSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(push), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestDeclaration>(push), Is.True);
        var declaration = entityManager.GetComponentData<BehaviorRequestDeclaration>(push);
        Assert.That(declaration.RequestTypeId.Value, Is.EqualTo(BehaviorMovePushRequestTypes.Push));
        Assert.That(entityManager.GetComponentData<BehaviorGridDisplacementInput>(push).Direction, Is.EqualTo(new int2(1, 0)));
    }

    [Test]
    public void ReadyPushRunsThroughPipelineAndCommitsItsOwnMove()
    {
        var box = CreateGridEntity(new int2(1, 0), 16, pushable: true);
        CreateRigidBody(box);
        var push = CreatePushRequest(5, box, new int2(1, 0), readyTick: 10);
        SetTick(10, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();
        SetTick(10, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorResolveResult>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorClaimArbitrated>(push), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorConsequencePlanArbitrated>(push), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(push), Is.True);
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(2, 0)));
    }

    [Test]
    public void PushIntoNonPushableBlockerIsBlocked()
    {
        var box = CreateGridEntity(new int2(1, 0), 17, pushable: true);
        var blocker = CreateGridEntity(new int2(2, 0), 18);
        CreateRigidBody(box);
        var push = CreatePushRequest(6, box, new int2(1, 0), readyTick: 12);
        SetTick(12, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(push);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceBlocked));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(blocker).Value, Is.EqualTo(new int2(2, 0)));
    }

    [Test]
    public void PushIntoPushableBlockerCreatesNextReadyPush()
    {
        var box = CreateGridEntity(new int2(1, 0), 19, pushable: true);
        var next = CreateGridEntity(new int2(2, 0), 20, pushable: true);
        CreateRigidBody(box);
        CreateRigidBody(next);
        var push = CreatePushRequest(7, box, new int2(1, 0), readyTick: 30);
        SetTick(30, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();

        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(push);
        var nextPush = FindPushRequestByTarget(next);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(nextPush, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<BehaviorRequestReadyTick>(nextPush).ReadyTick, Is.EqualTo(31));
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(push), Is.False);
    }

    [Test]
    public void DownstreamPushUsesCurrentReadyTickFacts()
    {
        var box = CreateGridEntity(new int2(1, 0), 21, pushable: true);
        CreateRigidBody(box);
        var push = CreatePushRequest(8, box, new int2(1, 0), readyTick: 40);
        SetTick(39, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        readyTickGateSystem.Update();
        entityManager.SetComponentData(box, new GridPosition { Value = new int2(3, 0) });
        SetTick(40, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();
        SetTick(40, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(4, 0)));
        Assert.That(entityManager.GetBuffer<BehaviorGridDisplacementEffect>(push)[0].FromCell, Is.EqualTo(new int2(3, 0)));
    }

    [Test]
    public void DownstreamBlockedDoesNotRollbackUpstreamPushCreatedSuccess()
    {
        var actor = CreateGridEntity(new int2(0, 0), 22);
        var box = CreateGridEntity(new int2(1, 0), 23, pushable: true);
        var blocker = CreateGridEntity(new int2(2, 0), 24);
        CreateRigidBody(actor);
        CreateRigidBody(box);
        var move = CreateMoveRequest(9, actor, GridDirection.Right);
        SetTick(50, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        RunBehaviorVmThroughPlan();
        lifecycleSystem.Update();
        var push = FindPushRequestByTarget(box);

        SetTick(51, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        RunBehaviorVmThroughPlan();

        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(move).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(move).ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(push).ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(blocker).Value, Is.EqualTo(new int2(2, 0)));
    }

    [Test]
    public void SameTickPushChainDoesNotMoveIntoUncommittedMovingBodyCell()
    {
        var rear = CreateGridEntity(new int2(1, 0), 250, pushable: true);
        var front = CreateGridEntity(new int2(2, 0), 251, pushable: true);
        var wall = CreateGridEntity(new int2(3, 0), 252);
        CreateRigidBody(rear);
        CreateRigidBody(front);
        var rearPush = CreatePushRequest(101, rear, new int2(1, 0), readyTick: 100);
        var frontPush = CreatePushRequest(102, front, new int2(1, 0), readyTick: 100);
        SetTick(100, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();
        SetTick(100, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(rearPush), Is.False);
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(rearPush).ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(frontPush).ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(entityManager.GetComponentData<GridPosition>(rear).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(front).Value, Is.EqualTo(new int2(2, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(wall).Value, Is.EqualTo(new int2(3, 0)));
    }

    [Test]
    public void EquivalentDownstreamPushRequestsAreDeduplicatedButOpposingDirectionsAreNotCancelled()
    {
        var box = CreateGridEntity(new int2(1, 0), 25, pushable: true);
        var firstActor = CreateGridEntity(new int2(0, 0), 26);
        var opposingActor = CreateGridEntity(new int2(2, 0), 28);
        CreateRigidBody(box);
        var firstBody = CreateRigidBody(firstActor);
        var opposingBody = CreateRigidBody(opposingActor);
        var first = CreateMoveRequest(10, firstActor, GridDirection.Right);
        var duplicate = CreateMoveRequest(11, firstActor, GridDirection.Right);
        var opposing = CreateMoveRequest(12, opposingActor, GridDirection.Left);
        SetTick(60, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        AddResolvedBody(first, firstBody, firstActor);
        AddResolvedBody(duplicate, firstBody, firstActor);
        AddResolvedBody(opposing, opposingBody, opposingActor);
        entityManager.AddComponentData(first, new BehaviorGridDisplacementInput { Direction = new int2(1, 0) });
        entityManager.AddComponentData(duplicate, new BehaviorGridDisplacementInput { Direction = new int2(1, 0) });
        entityManager.AddComponentData(opposing, new BehaviorGridDisplacementInput { Direction = new int2(-1, 0) });

        RunMovementResolve();

        Assert.That(CountPushRequestsForTarget(box, new int2(1, 0)), Is.EqualTo(1));
        Assert.That(CountPushRequestsForTarget(box, new int2(-1, 0)), Is.EqualTo(1));
        Assert.That(entityManager.GetBuffer<BehaviorPushCausalitySample>(FindPushRequestByTargetAndDirection(box, new int2(1, 0))).Length, Is.EqualTo(2));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(first).ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(duplicate).ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(opposing).ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
    }

    [Test]
    public void SameBodySameTickSameDirectionContributionsCreateOnePlanAndCommitCompletesSources()
    {
        var actor = CreateGridEntity(new int2(0, 0), 32);
        var body = CreateRigidBody(actor);
        var first = CreateMoveRequest(17, actor, GridDirection.Right);
        var second = CreateMoveRequest(18, actor, GridDirection.Right);
        SetTick(110, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        RunBehaviorVmThroughPlan();

        var firstHasPlan = entityManager.HasBuffer<BehaviorConsequencePlan>(first);
        var secondHasPlan = entityManager.HasBuffer<BehaviorConsequencePlan>(second);
        Assert.That(firstHasPlan || secondHasPlan, Is.True);
        Assert.That(firstHasPlan && secondHasPlan, Is.False);
        var representative = firstHasPlan ? first : second;
        var nonRepresentative = firstHasPlan ? second : first;
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(representative), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(nonRepresentative), Is.False);
        var sources = entityManager.GetBuffer<BehaviorConsequencePlanSource>(representative);
        Assert.That(sources.Length, Is.EqualTo(2));
        Assert.That(ContainsPlanSource(sources, representative, BehaviorConsequencePlanSourceRole.Representative), Is.True);
        Assert.That(ContainsPlanSource(sources, nonRepresentative, BehaviorConsequencePlanSourceRole.Associated), Is.True);
        Assert.That(Count<BehaviorMovementReduction>(), Is.EqualTo(1));
        Assert.That(entityManager.GetBuffer<BehaviorMovementReduction>(body)[0].Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.HasComponent<BehaviorClaimArbitrated>(first), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorClaimArbitrated>(second), Is.False);

        SetTick(110, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(first).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(second).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(1, 0)));

        SetTick(110, TickPipelineFlags.BehaviorVm);
        lifecycleSystem.Update();

        Assert.That(Count<BehaviorResult>(), Is.EqualTo(2));
    }

    [Test]
    public void MovementReductionDecider_ReducesSameDirectionAndSelectsRepresentative()
    {
        var body = new Entity { Index = 100, Version = 1 };
        var first = new Entity { Index = 101, Version = 1 };
        var second = new Entity { Index = 102, Version = 1 };
        using var inputs = new NativeArray<BehaviorMovementReductionInput>(
            new[]
            {
                new BehaviorMovementReductionInput
                {
                    RequestId = CreateRequestId(40),
                    RequestEntity = first,
                    Direction = new int2(1, 0),
                    Strength = 1,
                    Tick = 200,
                    Priority = 1,
                    StableSortKey = 2
                },
                new BehaviorMovementReductionInput
                {
                    RequestId = CreateRequestId(41),
                    RequestEntity = second,
                    Direction = new int2(1, 0),
                    Strength = 2,
                    Tick = 200,
                    Priority = 3,
                    StableSortKey = 1
                }
            },
            Allocator.Temp);
        using var sources = new NativeList<BehaviorMovementReductionSource>(Allocator.Temp);

        var hasDecision = BehaviorMovementReductionDecider.TryDecide(
            inputs,
            body,
            200,
            out var reduction,
            sources);

        Assert.That(hasDecision, Is.True);
        Assert.That(reduction.Status, Is.EqualTo(BehaviorMovementReductionStatus.Resolved));
        Assert.That(reduction.Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(reduction.Strength, Is.EqualTo(3));
        Assert.That(reduction.RepresentativeRequestEntity, Is.EqualTo(second));
        Assert.That(sources.Length, Is.EqualTo(2));
    }

    [Test]
    public void MovementReductionDecider_NeutralizesOpposingAndRejectsPerpendicular()
    {
        using var opposing = new NativeArray<BehaviorMovementReductionInput>(
            new[]
            {
                BuildReductionInput(50, new int2(1, 0), 1, 210),
                BuildReductionInput(51, new int2(-1, 0), 1, 210)
            },
            Allocator.Temp);
        using var perpendicular = new NativeArray<BehaviorMovementReductionInput>(
            new[]
            {
                BuildReductionInput(52, new int2(1, 0), 1, 211),
                BuildReductionInput(53, new int2(0, 1), 1, 211)
            },
            Allocator.Temp);
        using var opposingSources = new NativeList<BehaviorMovementReductionSource>(Allocator.Temp);
        using var perpendicularSources = new NativeList<BehaviorMovementReductionSource>(Allocator.Temp);
        var body = new Entity { Index = 110, Version = 1 };

        BehaviorMovementReductionDecider.TryDecide(opposing, body, 210, out var neutralized, opposingSources);
        BehaviorMovementReductionDecider.TryDecide(perpendicular, body, 211, out var unresolved, perpendicularSources);

        Assert.That(neutralized.Status, Is.EqualTo(BehaviorMovementReductionStatus.Neutralized));
        Assert.That(unresolved.Status, Is.EqualTo(BehaviorMovementReductionStatus.Unresolved));
        Assert.That(opposingSources.Length, Is.EqualTo(2));
        Assert.That(perpendicularSources.Length, Is.EqualTo(2));
    }

    [Test]
    public void MovementReductionDecider_ClearsReusedSourceOutput()
    {
        using var firstTick = new NativeArray<BehaviorMovementReductionInput>(
            new[]
            {
                BuildReductionInput(54, new int2(1, 0), 1, 212)
            },
            Allocator.Temp);
        using var secondTick = new NativeArray<BehaviorMovementReductionInput>(0, Allocator.Temp);
        using var sources = new NativeList<BehaviorMovementReductionSource>(Allocator.Temp);
        var body = new Entity { Index = 111, Version = 1 };

        BehaviorMovementReductionDecider.TryDecide(firstTick, body, 212, out _, sources);
        var hasSecondDecision = BehaviorMovementReductionDecider.TryDecide(secondTick, body, 213, out _, sources);

        Assert.That(hasSecondDecision, Is.False);
        Assert.That(sources.Length, Is.EqualTo(0));
    }

    [Test]
    public void MovementReducerSystem_ClearsContributionBufferAfterCurrentTickReduction()
    {
        var actor = CreateGridEntity(new int2(0, 0), 302);
        var body = CreateRigidBody(actor);
        var request = CreateRequest(302, actor, BehaviorMovePushRequestTypes.MoveRequest);
        var contributions = entityManager.AddBuffer<BehaviorMovementContribution>(body);
        contributions.Add(new BehaviorMovementContribution
        {
            RequestId = CreateRequestId(302),
            SourceRequestEntity = request,
            SubjectBody = body,
            Direction = new int2(1, 0),
            Strength = 1,
            SourceKind = BehaviorMovementContributionSourceKind.Test,
            Tick = 51,
            Priority = 1,
            StableSortKey = 302
        });
        SetTick(51, TickPipelineFlags.BehaviorVm);

        reducerSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(body), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorMovementReduction>(body), Is.True);
        Assert.That(entityManager.GetBuffer<BehaviorMovementReduction>(body)[0].Tick, Is.EqualTo(51));
        Assert.That(entityManager.GetBuffer<BehaviorMovementReductionSource>(body).Length, Is.EqualTo(1));
    }

    [Test]
    public void MovementReducerSystem_RemovesStaleContributionBufferWhenBodyHasNoCurrentTickInput()
    {
        var actor = CreateGridEntity(new int2(0, 0), 303);
        var body = CreateRigidBody(actor);
        var request = CreateRequest(303, actor, BehaviorMovePushRequestTypes.MoveRequest);
        var contributions = entityManager.AddBuffer<BehaviorMovementContribution>(body);
        contributions.Add(new BehaviorMovementContribution
        {
            RequestId = CreateRequestId(303),
            SourceRequestEntity = request,
            SubjectBody = body,
            Direction = new int2(1, 0),
            Strength = 1,
            SourceKind = BehaviorMovementContributionSourceKind.Test,
            Tick = 52,
            Priority = 1,
            StableSortKey = 303
        });
        entityManager.AddComponentData(body, new BehaviorMovementReductionGenerated { Tick = 52 });
        SetTick(53, TickPipelineFlags.BehaviorVm);

        reducerSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(body), Is.False);
    }

    [Test]
    public void MovementReductionJob_IsBurstCompileMarked()
    {
        Assert.That(HasAttribute<BehaviorMovementReductionJob>("BurstCompileAttribute"), Is.True);
    }

    [Test]
    public void MovementReductionJob_MatchesDeciderOutput()
    {
        var body = new Entity { Index = 112, Version = 1 };
        using var inputs = new NativeArray<BehaviorMovementReductionInput>(
            new[]
            {
                BuildReductionInput(55, new int2(1, 0), 1, 214),
                BuildReductionInput(56, new int2(1, 0), 2, 214),
                BuildReductionInput(57, new int2(-1, 0), 1, 215),
                BuildReductionInput(58, new int2(0, 1), 1, 216)
            },
            Allocator.TempJob);
        using var sameDirection = new NativeArray<BehaviorMovementReductionInput>(new[] { inputs[0], inputs[1] }, Allocator.TempJob);
        using var opposing = new NativeArray<BehaviorMovementReductionInput>(new[] { inputs[0], inputs[2] }, Allocator.TempJob);
        using var perpendicular = new NativeArray<BehaviorMovementReductionInput>(new[] { inputs[0], inputs[3] }, Allocator.TempJob);

        AssertReductionJobMatchesDecider(sameDirection, body, 214);
        AssertReductionJobMatchesDecider(opposing, body, 214);
        AssertReductionJobMatchesDecider(perpendicular, body, 214);
    }


    [Test]
    public void SameBodyOpposingContributionsNeutralizeWithoutPlan()
    {
        var actor = CreateGridEntity(new int2(0, 0), 33);
        var body = CreateRigidBody(actor);
        var right = CreateMoveRequest(19, actor, GridDirection.Right);
        var left = CreateMoveRequest(20, actor, GridDirection.Left);
        SetTick(111, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        AddResolvedBody(right, body, actor);
        AddResolvedBody(left, body, actor);
        entityManager.AddComponentData(right, new BehaviorGridDisplacementInput { Direction = new int2(1, 0) });
        entityManager.AddComponentData(left, new BehaviorGridDisplacementInput { Direction = new int2(-1, 0) });

        RunMovementResolve();

        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(right), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(left), Is.False);
        Assert.That(entityManager.GetBuffer<BehaviorMovementReduction>(body)[0].Status, Is.EqualTo(BehaviorMovementReductionStatus.Neutralized));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(right).Detail.ToString(), Is.EqualTo("MovementNeutralized"));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(left).Detail.ToString(), Is.EqualTo("MovementNeutralized"));
    }

    [Test]
    public void SameBodyPerpendicularContributionsAreUnresolvedWithoutDiagonalWinner()
    {
        var actor = CreateGridEntity(new int2(0, 0), 40);
        var body = CreateRigidBody(actor);
        var right = CreateMoveRequest(26, actor, GridDirection.Right);
        var up = CreateMoveRequest(27, actor, GridDirection.Up);
        SetTick(116, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        AddResolvedBody(right, body, actor);
        AddResolvedBody(up, body, actor);
        entityManager.AddComponentData(right, new BehaviorGridDisplacementInput { Direction = new int2(1, 0) });
        entityManager.AddComponentData(up, new BehaviorGridDisplacementInput { Direction = new int2(0, 1) });

        RunMovementResolve();

        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(right), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(up), Is.False);
        Assert.That(entityManager.GetBuffer<BehaviorMovementReduction>(body)[0].Status, Is.EqualTo(BehaviorMovementReductionStatus.Unresolved));
        Assert.That(entityManager.GetComponentData<BehaviorMovementSolveOutcome>(body).Status, Is.EqualTo(BehaviorMovementSolveOutcomeStatus.Unresolved));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(right).Detail.ToString(), Is.EqualTo("MovementUnresolved"));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(up).Detail.ToString(), Is.EqualTo("MovementUnresolved"));
    }

    [Test]
    public void MovementCorePushableOutcomeDoesNotCreatePushRequestUntilMovePushHandlerRuns()
    {
        var actor = CreateGridEntity(new int2(0, 0), 34);
        var box = CreateGridEntity(new int2(1, 0), 35, pushable: true);
        var body = CreateRigidBody(actor);
        CreateRigidBody(box);
        var request = CreateMoveRequest(21, actor, GridDirection.Right);
        SetTick(112, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        AddResolvedBody(request, body, actor);
        entityManager.AddComponentData(request, new BehaviorGridDisplacementInput { Direction = new int2(1, 0) });

        consequenceReadySystem.Update();
        contributionSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();

        Assert.That(entityManager.GetComponentData<BehaviorMovementSolveOutcome>(body).Status, Is.EqualTo(BehaviorMovementSolveOutcomeStatus.BlockedByPushable));
        Assert.That(CountPushRequestsForTarget(box, new int2(1, 0)), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));

        blockedByPushableSystem.Update();

        Assert.That(CountPushRequestsForTarget(box, new int2(1, 0)), Is.EqualTo(1));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
    }

    [Test]
    public void MovementSolveDecider_UsesSampledBlockerSemantics()
    {
        var blocker = new Entity { Index = 200, Version = 1 };
        var blockerBody = new Entity { Index = 201, Version = 1 };
        using var members = new NativeArray<BehaviorMovementSolveMemberSnapshot>(
            new[]
            {
                new BehaviorMovementSolveMemberSnapshot
                {
                    Member = new Entity { Index = 202, Version = 1 },
                    FromCell = int2.zero,
                    ToCell = new int2(1, 0),
                    IsAvailable = 1,
                    HasGridPosition = 1
                }
            },
            Allocator.Temp);
        using var blockers = new NativeArray<BehaviorMovementSolveBlockerSnapshot>(
            new[]
            {
                new BehaviorMovementSolveBlockerSnapshot
                {
                    Blocker = blocker,
                    BlockerBody = blockerBody,
                    Cell = new int2(1, 0),
                    CanBePushed = 1
                }
            },
            Allocator.Temp);
        using var pushableBlockers = new NativeList<BehaviorMovementSolveBlocker>(Allocator.Temp);

        var decision = BehaviorMovementSolveDecider.Decide(
            BuildSolveInput(BehaviorMovementReductionStatus.Resolved, new int2(1, 0), hasResolvedBody: 1, canTranslate: 1, hasIndex: 1),
            members,
            blockers,
            220,
            pushableBlockers);

        Assert.That(decision.Status, Is.EqualTo(BehaviorMovementSolveOutcomeStatus.BlockedByPushable));
        Assert.That(decision.TerminalDetail, Is.EqualTo(BehaviorMovementSolveTerminalDetail.None));
        Assert.That(pushableBlockers.Length, Is.EqualTo(1));
        Assert.That(pushableBlockers[0].Blocker, Is.EqualTo(blocker));
        Assert.That(pushableBlockers[0].BlockerBody, Is.EqualTo(blockerBody));
    }

    [Test]
    public void MovementSolveDecider_ReportsTranslationLockMissingGridAndObstacle()
    {
        using var members = new NativeArray<BehaviorMovementSolveMemberSnapshot>(
            new[]
            {
                new BehaviorMovementSolveMemberSnapshot
                {
                    Member = new Entity { Index = 210, Version = 1 },
                    IsAvailable = 1,
                    HasGridPosition = 1
                }
            },
            Allocator.Temp);
        using var emptyBlockers = new NativeArray<BehaviorMovementSolveBlockerSnapshot>(0, Allocator.Temp);
        using var obstacleBlockers = new NativeArray<BehaviorMovementSolveBlockerSnapshot>(
            new[]
            {
                new BehaviorMovementSolveBlockerSnapshot
                {
                    Blocker = new Entity { Index = 211, Version = 1 },
                    BlockerBody = new Entity { Index = 211, Version = 1 },
                    CanBePushed = 0
                }
            },
            Allocator.Temp);
        using var pushableBlockers = new NativeList<BehaviorMovementSolveBlocker>(Allocator.Temp);

        var locked = BehaviorMovementSolveDecider.Decide(
            BuildSolveInput(BehaviorMovementReductionStatus.Resolved, new int2(1, 0), hasResolvedBody: 1, canTranslate: 0, hasIndex: 1),
            members,
            emptyBlockers,
            221,
            pushableBlockers);
        var missingIndex = BehaviorMovementSolveDecider.Decide(
            BuildSolveInput(BehaviorMovementReductionStatus.Resolved, new int2(1, 0), hasResolvedBody: 1, canTranslate: 1, hasIndex: 0),
            members,
            emptyBlockers,
            221,
            pushableBlockers);
        var obstacle = BehaviorMovementSolveDecider.Decide(
            BuildSolveInput(BehaviorMovementReductionStatus.Resolved, new int2(1, 0), hasResolvedBody: 1, canTranslate: 1, hasIndex: 1),
            members,
            obstacleBlockers,
            221,
            pushableBlockers);

        Assert.That(locked.Status, Is.EqualTo(BehaviorMovementSolveOutcomeStatus.BlockedByObstacle));
        Assert.That(locked.TerminalDetail, Is.EqualTo(BehaviorMovementSolveTerminalDetail.TranslationLocked));
        Assert.That(missingIndex.Status, Is.EqualTo(BehaviorMovementSolveOutcomeStatus.Invalid));
        Assert.That(missingIndex.TerminalDetail, Is.EqualTo(BehaviorMovementSolveTerminalDetail.MissingGridSpatialIndex));
        Assert.That(obstacle.Status, Is.EqualTo(BehaviorMovementSolveOutcomeStatus.BlockedByObstacle));
        Assert.That(obstacle.TerminalDetail, Is.EqualTo(BehaviorMovementSolveTerminalDetail.ExternalGridBlocker));
    }

    [Test]
    public void MovementSolveDecider_ClearsReusedPushableOutput()
    {
        var blocker = new Entity { Index = 220, Version = 1 };
        using var members = new NativeArray<BehaviorMovementSolveMemberSnapshot>(
            new[]
            {
                new BehaviorMovementSolveMemberSnapshot
                {
                    Member = new Entity { Index = 221, Version = 1 },
                    IsAvailable = 1,
                    HasGridPosition = 1
                }
            },
            Allocator.Temp);
        using var pushableBlocker = new NativeArray<BehaviorMovementSolveBlockerSnapshot>(
            new[]
            {
                new BehaviorMovementSolveBlockerSnapshot
                {
                    Blocker = blocker,
                    BlockerBody = blocker,
                    CanBePushed = 1
                }
            },
            Allocator.Temp);
        using var emptyBlockers = new NativeArray<BehaviorMovementSolveBlockerSnapshot>(0, Allocator.Temp);
        using var pushableBlockers = new NativeList<BehaviorMovementSolveBlocker>(Allocator.Temp);

        BehaviorMovementSolveDecider.Decide(
            BuildSolveInput(BehaviorMovementReductionStatus.Resolved, new int2(1, 0), hasResolvedBody: 1, canTranslate: 1, hasIndex: 1),
            members,
            pushableBlocker,
            222,
            pushableBlockers);
        var clearDecision = BehaviorMovementSolveDecider.Decide(
            BuildSolveInput(BehaviorMovementReductionStatus.Resolved, new int2(1, 0), hasResolvedBody: 1, canTranslate: 1, hasIndex: 1),
            members,
            emptyBlockers,
            223,
            pushableBlockers);

        Assert.That(clearDecision.Status, Is.EqualTo(BehaviorMovementSolveOutcomeStatus.CanMove));
        Assert.That(pushableBlockers.Length, Is.EqualTo(0));
    }

    [Test]
    public void MovementSolveSystem_RemovesStaleReductionBuffersWhenBodyHasNoCurrentTickReduction()
    {
        var actor = CreateGridEntity(new int2(0, 0), 301);
        var body = CreateRigidBody(actor);
        var request = CreateRequest(301, actor, BehaviorMovePushRequestTypes.MoveRequest);
        var reductions = entityManager.AddBuffer<BehaviorMovementReduction>(body);
        reductions.Add(new BehaviorMovementReduction
        {
            SubjectBody = body,
            Direction = new int2(1, 0),
            Strength = 1,
            Status = BehaviorMovementReductionStatus.Resolved,
            Tick = 41,
            RepresentativeRequestId = CreateRequestId(301),
            RepresentativeRequestEntity = request,
            Priority = 1,
            StableSortKey = 301
        });
        var sources = entityManager.AddBuffer<BehaviorMovementReductionSource>(body);
        sources.Add(new BehaviorMovementReductionSource
        {
            RequestId = CreateRequestId(301),
            RequestEntity = request,
            SubjectBody = body,
            Tick = 41
        });
        entityManager.AddComponentData(body, new BehaviorMovementReductionGenerated { Tick = 41 });
        SetTick(42, TickPipelineFlags.BehaviorVm);

        solveSystem.Update();

        Assert.That(entityManager.HasBuffer<BehaviorMovementReduction>(body), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorMovementReductionSource>(body), Is.False);
    }

[Test]
    public void MovementSolveJob_IsBurstCompileMarked()
    {
        Assert.That(HasAttribute<BehaviorMovementSolveJob>("BurstCompileAttribute"), Is.True);
    }

    [Test]
    public void MovementSolveJob_MatchesDeciderOutput()
    {
        var blocker = new Entity { Index = 230, Version = 1 };
        var blockerBody = new Entity { Index = 231, Version = 1 };
        using var members = new NativeArray<BehaviorMovementSolveMemberSnapshot>(
            new[]
            {
                new BehaviorMovementSolveMemberSnapshot
                {
                    Member = new Entity { Index = 232, Version = 1 },
                    FromCell = int2.zero,
                    ToCell = new int2(1, 0),
                    IsAvailable = 1,
                    HasGridPosition = 1
                }
            },
            Allocator.TempJob);
        using var pushableBlocker = new NativeArray<BehaviorMovementSolveBlockerSnapshot>(
            new[]
            {
                new BehaviorMovementSolveBlockerSnapshot
                {
                    Blocker = blocker,
                    BlockerBody = blockerBody,
                    Cell = new int2(1, 0),
                    CanBePushed = 1
                }
            },
            Allocator.TempJob);
        using var obstacleBlocker = new NativeArray<BehaviorMovementSolveBlockerSnapshot>(
            new[]
            {
                new BehaviorMovementSolveBlockerSnapshot
                {
                    Blocker = blocker,
                    BlockerBody = blocker,
                    Cell = new int2(1, 0),
                    CanBePushed = 0
                }
            },
            Allocator.TempJob);
        using var emptyBlockers = new NativeArray<BehaviorMovementSolveBlockerSnapshot>(0, Allocator.TempJob);

        AssertSolveJobMatchesDecider(
            BuildSolveInput(BehaviorMovementReductionStatus.Resolved, new int2(1, 0), hasResolvedBody: 1, canTranslate: 1, hasIndex: 1),
            members,
            emptyBlockers,
            224);
        AssertSolveJobMatchesDecider(
            BuildSolveInput(BehaviorMovementReductionStatus.Resolved, new int2(1, 0), hasResolvedBody: 1, canTranslate: 1, hasIndex: 1),
            members,
            pushableBlocker,
            225);
        AssertSolveJobMatchesDecider(
            BuildSolveInput(BehaviorMovementReductionStatus.Resolved, new int2(1, 0), hasResolvedBody: 1, canTranslate: 1, hasIndex: 1),
            members,
            obstacleBlocker,
            226);
        AssertSolveJobMatchesDecider(
            BuildSolveInput(BehaviorMovementReductionStatus.Resolved, new int2(1, 0), hasResolvedBody: 1, canTranslate: 0, hasIndex: 1),
            members,
            emptyBlockers,
            227);
    }

[Test]
    public void MovementPlanDraftJob_IsBurstCompileMarked()
    {
        Assert.That(HasAttribute<BehaviorMovementPlanDraftJob>("BurstCompileAttribute"), Is.True);
    }

    [Test]
    public void MovementPlanDraftJob_MatchesBuilderOutput()
    {
        var request = new Entity { Index = 240, Version = 1 };
        var body = new Entity { Index = 241, Version = 1 };
        var input = new BehaviorMovementPlanDraftInput
        {
            Outcome = new BehaviorMovementSolveOutcome
            {
                SubjectBody = body,
                Status = BehaviorMovementSolveOutcomeStatus.CanMove,
                Direction = new int2(1, 0),
                Tick = 228,
                RepresentativeRequestId = CreateRequestId(60),
                RepresentativeRequestEntity = request
            },
            PlanRequestId = CreateRequestId(60),
            PlanRequestEntity = request,
            Tick = 228
        };
        using var validMembers = new NativeArray<BehaviorMovementPlanDraftMemberInput>(
            new[]
            {
                new BehaviorMovementPlanDraftMemberInput
                {
                    Member = new Entity { Index = 242, Version = 1 },
                    FromCell = int2.zero,
                    ToCell = new int2(1, 0),
                    IsAvailable = 1,
                    HasGridPosition = 1
                },
                new BehaviorMovementPlanDraftMemberInput
                {
                    Member = new Entity { Index = 243, Version = 1 },
                    FromCell = new int2(0, 1),
                    ToCell = new int2(1, 1),
                    IsAvailable = 1,
                    HasGridPosition = 1
                }
            },
            Allocator.TempJob);
        using var invalidMembers = new NativeArray<BehaviorMovementPlanDraftMemberInput>(
            new[]
            {
                new BehaviorMovementPlanDraftMemberInput
                {
                    Member = new Entity { Index = 244, Version = 1 },
                    IsAvailable = 1,
                    HasGridPosition = 0
                }
            },
            Allocator.TempJob);
        using var sources = new NativeArray<BehaviorMovementPlanDraftSource>(
            new[]
            {
                new BehaviorMovementPlanDraftSource
                {
                    SourceRequestId = CreateRequestId(60),
                    SourceRequestEntity = request,
                    SourceRole = BehaviorConsequencePlanSourceRole.Representative
                },
                new BehaviorMovementPlanDraftSource
                {
                    SourceRequestId = CreateRequestId(61),
                    SourceRequestEntity = new Entity { Index = 245, Version = 1 },
                    SourceRole = BehaviorConsequencePlanSourceRole.Associated
                }
            },
            Allocator.TempJob);

        AssertPlanDraftJobMatchesBuilder(input, validMembers, sources);
        AssertPlanDraftJobMatchesBuilder(input, invalidMembers, sources);
    }



    [Test]
    public void RequestCoreFolderDoesNotContainMovePushSpecificImplementation()
    {
        var coreComponents = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Core/Components/BehaviorRequestComponents.cs");
        Assert.That(coreComponents, Does.Not.Contain("BehaviorMovePushRequestTypes"));
        Assert.That(coreComponents, Does.Not.Contain("BehaviorPushRequestInput"));
        Assert.That(coreComponents, Does.Not.Contain("BehaviorPushRequestDedupeKey"));
        Assert.That(coreComponents, Does.Not.Contain("BehaviorPushCausalitySample"));
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Core/Systems/BehaviorMovePushRequestDeclarationSystems.cs"), Is.False);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Systems/BehaviorMovePushRequestDeclarationSystems.cs"), Is.True);
    }

    [Test]
    public void MovementCoreFolderDoesNotContainMovePushSpecificImplementation()
    {
        var coreFiles = Directory.GetFiles("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core", "*.cs", SearchOption.AllDirectories);

        for (int i = 0; i < coreFiles.Length; i++)
        {
            var text = File.ReadAllText(coreFiles[i]);
            Assert.That(text, Does.Not.Contain("BehaviorMovePushRequestTypes"), coreFiles[i]);
            Assert.That(text, Does.Not.Contain("BehaviorPushRequestInput"), coreFiles[i]);
            Assert.That(text, Does.Not.Contain("BehaviorPushRequestDedupeKey"), coreFiles[i]);
            Assert.That(text, Does.Not.Contain("BehaviorPushCausalitySample"), coreFiles[i]);
            Assert.That(text, Does.Not.Contain("PushRequestCreated"), coreFiles[i]);
            Assert.That(text, Does.Not.Contain("BehaviorMovePushMovementContributionSystem"), coreFiles[i]);
            Assert.That(text, Does.Not.Contain("BehaviorMovementAggregator"), coreFiles[i]);
            Assert.That(text, Does.Not.Contain("BehaviorMovementAggregate"), coreFiles[i]);
        }
    }

    [Test]
    public void BehaviorPipelineFoldersDoNotOwnConcreteMovePushAdapters()
    {
        var pipelineFiles = Directory.GetFiles("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline", "*.cs", SearchOption.AllDirectories);

        for (int i = 0; i < pipelineFiles.Length; i++)
        {
            var path = pipelineFiles[i].Replace('\\', '/');
            var text = File.ReadAllText(pipelineFiles[i]);

            Assert.That(text, Does.Not.Contain("BehaviorMovePushRequestTypes"), path);
            Assert.That(text, Does.Not.Contain("MoveDirection"), path);
            Assert.That(text, Does.Not.Contain("BehaviorPushRequestInput"), path);
            Assert.That(text, Does.Not.Contain("BehaviorGridPositionCommitSystem"), path);
            Assert.That(text, Does.Not.Contain("BehaviorConsequenceGridDisplacementPlanWriter"), path);
            Assert.That(text, Does.Not.Contain("BehaviorPlanStaticIds"), path);
            Assert.That(text, Does.Not.Contain("BehaviorMovementGridPlanStaticIds"), path);
            Assert.That(text, Does.Not.Contain("BehaviorTraceStage.MovePush"), path);
            Assert.That(text, Does.Not.Contain("BehaviorTraceKind.PushRequestCreated"), path);

            if (path.Contains("/Pipeline/Resolver/"))
            {
                continue;
            }

            Assert.That(text, Does.Not.Contain("RigidBodyScopeTag"), path);
        }
    }

    [Test]
    public void BehaviorPipelinePlanArbitrationDoesNotReadTypedGridEffects()
    {
        var text = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/Systems/BehaviorPlanArbitrationSystem.cs");

        Assert.That(text, Does.Not.Contain("BehaviorGridDisplacementEffect"));
        Assert.That(text, Does.Not.Contain("GridDisplacement"));
        Assert.That(text, Does.Not.Contain("GridPosition"));
        Assert.That(text, Does.Not.Contain("BehaviorMovementGridPlanStaticIds"));
        Assert.That(text, Does.Contain("BehaviorPlanConflictKey"));
    }

    [Test]
    public void BehaviorPipelineRuntimeDoesNotReferenceConcreteTypedInputs()
    {
        var runtimeFiles = Directory.GetFiles("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime", "*.cs", SearchOption.AllDirectories);

        for (int i = 0; i < runtimeFiles.Length; i++)
        {
            var text = File.ReadAllText(runtimeFiles[i]);
            Assert.That(text, Does.Not.Contain("MoveDirection"), runtimeFiles[i]);
            Assert.That(text, Does.Not.Contain("BehaviorPushRequestInput"), runtimeFiles[i]);
            Assert.That(text, Does.Not.Contain("BehaviorGridDisplacementInput"), runtimeFiles[i]);
            Assert.That(text, Does.Not.Contain("BehaviorGridDisplacementEffect"), runtimeFiles[i]);
        }
    }

    [Test]
    public void BehaviorPipelineTraceDoesNotContainMovePushSpecificTraceKind()
    {
        var traceFiles = Directory.GetFiles("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace", "*.cs", SearchOption.AllDirectories);

        for (int i = 0; i < traceFiles.Length; i++)
        {
            var text = File.ReadAllText(traceFiles[i]);
            Assert.That(text, Does.Not.Contain("MovePush"), traceFiles[i]);
            Assert.That(text, Does.Not.Contain("PushRequestCreated"), traceFiles[i]);
        }
    }

    [Test]
    public void BehaviorPipelineCommitFolderDoesNotOwnGridCommitAdapter()
    {
        var commitFiles = Directory.GetFiles("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Commit", "*.cs", SearchOption.AllDirectories);

        for (int i = 0; i < commitFiles.Length; i++)
        {
            var text = File.ReadAllText(commitFiles[i]);
            Assert.That(text, Does.Not.Contain("BehaviorGridDisplacementEffect"), commitFiles[i]);
            Assert.That(text, Does.Not.Contain("GridPosition"), commitFiles[i]);
            Assert.That(text, Does.Not.Contain("BehaviorMovementGridPlanStaticIds"), commitFiles[i]);
        }
    }

    [Test]
    public void GridPlanCommitAndMotionAdaptersLiveUnderMovementGridModule()
    {
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorGridPositionCommitSystem.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorPresentationNodeEmissionSystem.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorPresentationBodyMotionBridgeSystem.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementGridPlanWriter.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Components/BehaviorMovementGridPlanComponents.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Commit/Systems/BehaviorGridPositionCommitSystem.cs"), Is.False);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Presentation/Systems/BehaviorPresentationNodeEmissionSystem.cs"), Is.False);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Presentation/Systems/BehaviorPresentationBodyMotionBridgeSystem.cs"), Is.False);
    }

    [Test]
    public void LegacyAbilityComponentContainerDoesNotOwnMovementDebugOrFutureFields()
    {
        Assert.That(Directory.Exists("Assets/Game/Runtime/AOT/Domain/Ability"), Is.False);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Domain/Ability/Components/AbilityComponents.cs"), Is.False);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Components/BehaviorMovePushRequestComponents.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/Components/MovementSemanticCompatibilityComponents.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Presentation/Debug/Components/DebugPlayerInputComponents.cs"), Is.True);

        var movePushRequestText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Components/BehaviorMovePushRequestComponents.cs");
        var movementSemanticText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/Components/MovementSemanticCompatibilityComponents.cs");
        var debugInputText = File.ReadAllText("Assets/Game/Runtime/AOT/Presentation/Debug/Components/DebugPlayerInputComponents.cs");

        Assert.That(movePushRequestText, Does.Contain("public enum GridDirection"));
        Assert.That(movePushRequestText, Does.Contain("public struct MoveDirection"));
        Assert.That(movementSemanticText, Does.Contain("public struct PushableTag"));
        Assert.That(debugInputText, Does.Contain("public struct PlayerControllerBodySource"));

        var guardedFiles = Directory.GetFiles("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush", "*.cs", SearchOption.AllDirectories);
        for (int i = 0; i < guardedFiles.Length; i++)
        {
            var text = File.ReadAllText(guardedFiles[i]);
            Assert.That(text, Does.Not.Contain("PushWeight"), guardedFiles[i]);
            Assert.That(text, Does.Not.Contain("PushPower"), guardedFiles[i]);
            Assert.That(text, Does.Not.Contain("RopeableTag"), guardedFiles[i]);
            Assert.That(text, Does.Not.Contain("FacingDirection"), guardedFiles[i]);
            Assert.That(text, Does.Not.Contain("struct Facing"), guardedFiles[i]);
        }
    }

    [Test]
    public void BehaviorFolderExposesPipelineAndMovementModuleLayout()
    {
        Assert.That(Directory.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline"), Is.True);
        Assert.That(Directory.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Declaration/BehaviorResolverContractWriter.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Components/BehaviorConsequenceReadyComponents.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Components/BehaviorConsequenceComponents.cs"), Is.False);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Systems/BehaviorConsequenceRequestReadySystem.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Systems/BehaviorConsequenceWriters.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Result/Components/BehaviorResultComponents.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Result/Systems/BehaviorResultResolveSystem.cs"), Is.True);
        Assert.That(Directory.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Result"), Is.False);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Components/BehaviorMovementComponents.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Systems/BehaviorMovementAggregatorSystem.cs"), Is.False);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Systems/BehaviorMovementContributionReducerSystem.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Components/BehaviorRuleInputComponents.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementSolveSystem.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementPlanBuildSystem.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/Components/MovementSemanticCompatibilityComponents.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/MovementCapabilityQuery.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/Tags/MovementGameplayTags.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Components/BehaviorMovePushRequestComponents.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Systems/BehaviorMovePushRequestDeclarationSystems.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushMovementContributionSystem.cs"), Is.True);
        Assert.That(File.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushBlockedByPushableSystem.cs"), Is.True);
        Assert.That(Directory.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Wind"), Is.False);
        Assert.That(Directory.Exists("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Conveyor"), Is.False);
    }

    [Test]
    public void PipelineFolderDoesNotReferenceMovePushConcreteTypes()
    {
        var files = Directory.GetFiles("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline", "*.cs", SearchOption.AllDirectories);

        for (int i = 0; i < files.Length; i++)
        {
            var text = File.ReadAllText(files[i]);
            Assert.That(text, Does.Not.Contain("BehaviorMovePushRequestTypes"), files[i]);
            Assert.That(text, Does.Not.Contain("BehaviorPushRequestInput"), files[i]);
            Assert.That(text, Does.Not.Contain("BehaviorPushRequestDedupeKey"), files[i]);
            Assert.That(text, Does.Not.Contain("BehaviorPushCausalitySample"), files[i]);
        }
    }

    [Test]
    public void ModulesDoNotIntroducePrivateCommitResultOrTickPipeline()
    {
        var files = Directory.GetFiles("Assets/Game/Runtime/AOT/Service/Behavior/Modules", "*.cs", SearchOption.AllDirectories);
        const string approvedGridCommitAdapter = "Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorGridPositionCommitSystem.cs";

        for (int i = 0; i < files.Length; i++)
        {
            var path = files[i].Replace('\\', '/');
            var text = File.ReadAllText(files[i]);

            if (!path.Contains("/MovePush/Consequence/") && !path.Contains("/MovePush/Request/"))
            {
                Assert.That(text, Does.Not.Contain("BehaviorMovePushRequestTypes"), files[i]);
            }

            Assert.That(text, Does.Not.Contain("CreateEntity();\r\n        EntityManager.AddComponentData(resultEntity, new BehaviorResult"), files[i]);
            if (path != approvedGridCommitAdapter)
            {
                Assert.That(text, Does.Not.Contain("UpdateInGroup(typeof(BehaviorCommitSystemGroup))"), files[i]);
            }

            Assert.That(text, Does.Not.Contain("UpdateInGroup(typeof(TickServiceSystemGroup))"), files[i]);
        }
    }

    [Test]
    public void MovePushSystemsAttachOnlyToApprovedSharedStages()
    {
        var requestText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Systems/BehaviorMovePushRequestDeclarationSystems.cs");
        var contributionText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushMovementContributionSystem.cs");
        var blockedText = File.ReadAllText("Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushBlockedByPushableSystem.cs");

        Assert.That(requestText, Does.Contain("UpdateInGroup(typeof(BehaviorRequestDeclarationSystemGroup))"));
        Assert.That(requestText, Does.Contain("UpdateInGroup(typeof(BehaviorRuntimeStartInputTransferSystemGroup))"));
        Assert.That(requestText, Does.Contain("UpdateInGroup(typeof(BehaviorRuntimeRequestInputTransferSystemGroup))"));
        Assert.That(contributionText, Does.Contain("UpdateInGroup(typeof(BehaviorConsequenceInputSystemGroup))"));
        Assert.That(blockedText, Does.Contain("UpdateInGroup(typeof(BehaviorConsequenceDownstreamRequestSystemGroup))"));
        Assert.That(requestText, Does.Not.Contain("UpdateInGroup(typeof(TickServiceSystemGroup))"));
        Assert.That(contributionText, Does.Not.Contain("UpdateInGroup(typeof(TickServiceSystemGroup))"));
        Assert.That(blockedText, Does.Not.Contain("UpdateInGroup(typeof(TickServiceSystemGroup))"));
        Assert.That(requestText, Does.Not.Contain("UpdateInGroup(typeof(BehaviorCommitSystemGroup))"));
        Assert.That(contributionText, Does.Not.Contain("UpdateInGroup(typeof(BehaviorCommitSystemGroup))"));
        Assert.That(blockedText, Does.Not.Contain("UpdateInGroup(typeof(BehaviorCommitSystemGroup))"));
    }

    [Test]
    public void ModulesDoNotAttachConcreteSystemsDirectlyToConsequenceRoot()
    {
        var files = Directory.GetFiles("Assets/Game/Runtime/AOT/Service/Behavior/Modules", "*.cs", SearchOption.AllDirectories);

        for (int i = 0; i < files.Length; i++)
        {
            var text = File.ReadAllText(files[i]);
            Assert.That(text, Does.Not.Contain("UpdateInGroup(typeof(BehaviorConsequenceResolveSystemGroup))"), files[i]);
        }
    }

    [Test]
    public void ConsequenceResolveGroupOrdersMovementProducerReducerSolveAndHandlers()
    {
        var actor = CreateGridEntity(new int2(0, 0), 41);
        var request = CreateMoveRequest(28, actor, GridDirection.Right);
        SetTick(117, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        AddResolvedBody(request, CreateRigidBody(actor), actor);
        entityManager.AddComponentData(request, new BehaviorGridDisplacementInput { Direction = new int2(1, 0) });
        var consequenceGroup = world.CreateSystemManaged<BehaviorConsequenceResolveSystemGroup>();
        var inputGroup = world.CreateSystemManaged<BehaviorConsequenceInputSystemGroup>();
        var reduceGroup = world.CreateSystemManaged<BehaviorConsequenceReduceSystemGroup>();
        var ruleGroup = world.CreateSystemManaged<BehaviorConsequenceRuleSystemGroup>();
        var planBuildGroup = world.CreateSystemManaged<BehaviorConsequencePlanBuildSystemGroup>();
        var downstreamGroup = world.CreateSystemManaged<BehaviorConsequenceDownstreamRequestSystemGroup>();
        inputGroup.AddSystemToUpdateList(consequenceReadySystem);
        inputGroup.AddSystemToUpdateList(contributionSystem);
        inputGroup.SortSystems();
        reduceGroup.AddSystemToUpdateList(reducerSystem);
        reduceGroup.SortSystems();
        ruleGroup.AddSystemToUpdateList(solveSystem);
        ruleGroup.SortSystems();
        planBuildGroup.AddSystemToUpdateList(planBuildSystem);
        planBuildGroup.SortSystems();
        downstreamGroup.AddSystemToUpdateList(blockedByPushableSystem);
        downstreamGroup.SortSystems();
        consequenceGroup.AddSystemToUpdateList(downstreamGroup);
        consequenceGroup.AddSystemToUpdateList(planBuildGroup);
        consequenceGroup.AddSystemToUpdateList(ruleGroup);
        consequenceGroup.AddSystemToUpdateList(reduceGroup);
        consequenceGroup.AddSystemToUpdateList(inputGroup);
        consequenceGroup.SortSystems();

        consequenceGroup.Update();

        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.True);
        Assert.That(entityManager.GetBuffer<BehaviorGridDisplacementEffect>(request)[0].ToCell, Is.EqualTo(new int2(1, 0)));
    }

    [Test]
    public void GateAndConsequenceDoNotWriteAuthorityFacts()
    {
        var box = CreateGridEntity(new int2(1, 0), 28, pushable: true);
        var parent = entityManager.CreateEntity();
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(box, new TreeChild { Parent = parent, NextSibling = Entity.Null });
        entityManager.AddComponentData(edge, new GraphEdge { A = box, B = parent });
        CreateRigidBody(box);
        var push = CreatePushRequest(13, box, new int2(1, 0), readyTick: 70);
        SetTick(69, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();

        readyTickGateSystem.Update();
        SetTick(70, TickPipelineFlags.BehaviorVm);
        BuildSpatialAndBodyIndexes();
        RunBehaviorVmThroughPlan();

        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<TreeChild>(box).Parent, Is.EqualTo(parent));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(box));
        Assert.That(entityManager.HasComponent<BehaviorCommitApplied>(push), Is.False);

        SetTick(70, TickPipelineFlags.Commit);
        commitSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(2, 0)));
    }

    private void RunBehaviorVmThroughPlan()
    {
        readyTickGateSystem.Update();
        moveDeclarationSystem.Update();
        pushDeclarationSystem.Update();
        declarationCountResetSystem.Update();
        targetStrategyDeclarationSystem.Update();
        rigidScopeDeclarationSystem.Update();
        resolverValidationSystem.Update();
        rigidResolverSystem.Update();
        claimCandidateSystem.Update();
        claimArbitrationSystem.Update();
        RunMovementResolve();
        planArbitrationSystem.Update();
    }

    private void RunMovementResolve()
    {
        consequenceReadySystem.Update();
        contributionSystem.Update();
        reducerSystem.Update();
        solveSystem.Update();
        planBuildSystem.Update();
        blockedByPushableSystem.Update();
    }

    private Entity CreateMoveRequest(uint sequence, Entity target, GridDirection direction)
    {
        var request = CreateRequest(sequence, target, BehaviorMovePushRequestTypes.MoveRequest);
        entityManager.AddComponentData(request, new MoveDirection { Value = direction });
        return request;
    }

    private Entity CreatePushRequest(uint sequence, Entity target, int2 direction, uint readyTick)
    {
        var request = CreateRequest(sequence, target, BehaviorMovePushRequestTypes.PushRequest);
        entityManager.AddComponentData(request, new BehaviorRequestReadyTick { ReadyTick = readyTick });
        entityManager.AddComponentData(request, new BehaviorPushRequestInput
        {
            Direction = direction,
            SourceRequestId = CreateRequestId(900 + sequence),
            SourceEntity = Entity.Null,
            CausalityTick = readyTick - 1,
            CausalityId = sequence
        });
        return request;
    }

    private Entity CreateRequest(uint sequence, Entity target, BehaviorRequestTypeId typeId)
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
            RequestTypeId = typeId,
            CreatedTick = 1,
            Priority = 1
        });
        return request;
    }

    private static void AssertReductionJobMatchesDecider(
        NativeArray<BehaviorMovementReductionInput> inputs,
        Entity body,
        uint tick)
    {
        using var expectedSources = new NativeList<BehaviorMovementReductionSource>(Allocator.TempJob);
        using var actualSources = new NativeList<BehaviorMovementReductionSource>(math.max(1, inputs.Length), Allocator.TempJob);
        using var result = new NativeArray<BehaviorMovementReductionJobResult>(1, Allocator.TempJob);

        var expectedHasDecision = BehaviorMovementReductionDecider.TryDecide(
            inputs,
            body,
            tick,
            out var expectedReduction,
            expectedSources);

        new BehaviorMovementReductionJob
        {
            Inputs = inputs,
            SubjectBody = body,
            Tick = tick,
            Result = result,
            Sources = actualSources
        }.Schedule().Complete();

        Assert.That(result[0].HasDecision != 0, Is.EqualTo(expectedHasDecision));
        Assert.That(result[0].SourceCount, Is.EqualTo(expectedSources.Length));
        Assert.That(actualSources.Length, Is.EqualTo(expectedSources.Length));

        if (expectedHasDecision)
        {
            AssertSameReduction(result[0].Reduction, expectedReduction);
        }

        for (int i = 0; i < expectedSources.Length; i++)
        {
            Assert.That(actualSources[i].RequestId.RuntimeId.Value, Is.EqualTo(expectedSources[i].RequestId.RuntimeId.Value));
            Assert.That(actualSources[i].RequestId.LocalSequence, Is.EqualTo(expectedSources[i].RequestId.LocalSequence));
            Assert.That(actualSources[i].RequestEntity, Is.EqualTo(expectedSources[i].RequestEntity));
            Assert.That(actualSources[i].SubjectBody, Is.EqualTo(expectedSources[i].SubjectBody));
            Assert.That(actualSources[i].Tick, Is.EqualTo(expectedSources[i].Tick));
        }
    }

    private static void AssertSameReduction(BehaviorMovementReduction actual, BehaviorMovementReduction expected)
    {
        Assert.That(actual.SubjectBody, Is.EqualTo(expected.SubjectBody));
        Assert.That(actual.Direction, Is.EqualTo(expected.Direction));
        Assert.That(actual.Strength, Is.EqualTo(expected.Strength));
        Assert.That(actual.Status, Is.EqualTo(expected.Status));
        Assert.That(actual.Tick, Is.EqualTo(expected.Tick));
        Assert.That(actual.RepresentativeRequestId.RuntimeId.Value, Is.EqualTo(expected.RepresentativeRequestId.RuntimeId.Value));
        Assert.That(actual.RepresentativeRequestId.LocalSequence, Is.EqualTo(expected.RepresentativeRequestId.LocalSequence));
        Assert.That(actual.RepresentativeRequestEntity, Is.EqualTo(expected.RepresentativeRequestEntity));
        Assert.That(actual.Priority, Is.EqualTo(expected.Priority));
        Assert.That(actual.StableSortKey, Is.EqualTo(expected.StableSortKey));
    }

    private static bool HasAttribute<T>(string attributeName)
    {
        var attributes = System.Attribute.GetCustomAttributes(typeof(T));

        for (int i = 0; i < attributes.Length; i++)
        {
            if (attributes[i].GetType().Name == attributeName)
            {
                return true;
            }
        }

        return false;
    }

    private static void AssertSolveJobMatchesDecider(
        BehaviorMovementSolveInput input,
        NativeArray<BehaviorMovementSolveMemberSnapshot> members,
        NativeArray<BehaviorMovementSolveBlockerSnapshot> blockers,
        uint tick)
    {
        using var expectedPushable = new NativeList<BehaviorMovementSolveBlocker>(Allocator.TempJob);
        using var actualPushable = new NativeList<BehaviorMovementSolveBlocker>(math.max(1, blockers.Length), Allocator.TempJob);
        using var result = new NativeArray<BehaviorMovementSolveJobResult>(1, Allocator.TempJob);

        var expectedDecision = BehaviorMovementSolveDecider.Decide(
            input,
            members,
            blockers,
            tick,
            expectedPushable);

        new BehaviorMovementSolveJob
        {
            Input = input,
            Members = members,
            Blockers = blockers,
            Tick = tick,
            Result = result,
            PushableBlockers = actualPushable
        }.Schedule().Complete();

        Assert.That(result[0].Decision.Status, Is.EqualTo(expectedDecision.Status));
        Assert.That(result[0].Decision.TerminalDetail, Is.EqualTo(expectedDecision.TerminalDetail));
        Assert.That(result[0].Decision.TraceTargetBlocker, Is.EqualTo(expectedDecision.TraceTargetBlocker));
        Assert.That(result[0].PushableBlockerCount, Is.EqualTo(expectedPushable.Length));
        Assert.That(actualPushable.Length, Is.EqualTo(expectedPushable.Length));

        for (int i = 0; i < expectedPushable.Length; i++)
        {
            Assert.That(actualPushable[i].Blocker, Is.EqualTo(expectedPushable[i].Blocker));
            Assert.That(actualPushable[i].BlockerBody, Is.EqualTo(expectedPushable[i].BlockerBody));
            Assert.That(actualPushable[i].Cell, Is.EqualTo(expectedPushable[i].Cell));
            Assert.That(actualPushable[i].Tick, Is.EqualTo(expectedPushable[i].Tick));
        }
    }

    private static void AssertPlanDraftJobMatchesBuilder(
        BehaviorMovementPlanDraftInput input,
        NativeArray<BehaviorMovementPlanDraftMemberInput> members,
        NativeArray<BehaviorMovementPlanDraftSource> sourceArray)
    {
        using var sourceList = new NativeList<BehaviorMovementPlanDraftSource>(Allocator.TempJob);
        using var expectedEffects = new NativeList<BehaviorMovementPlanDraftEffect>(Allocator.TempJob);
        using var actualEffects = new NativeList<BehaviorMovementPlanDraftEffect>(math.max(1, members.Length), Allocator.TempJob);
        using var result = new NativeArray<BehaviorMovementPlanDraftJobResult>(1, Allocator.TempJob);

        for (int i = 0; i < sourceArray.Length; i++)
        {
            sourceList.Add(sourceArray[i]);
        }

        var expected = BehaviorMovementPlanDraftBuilder.Build(input, members, sourceList, expectedEffects);

        new BehaviorMovementPlanDraftJob
        {
            Input = input,
            Members = members,
            Sources = sourceArray,
            Result = result,
            Effects = actualEffects
        }.Schedule().Complete();

        Assert.That(result[0].Result.Status, Is.EqualTo(expected.Status));
        Assert.That(result[0].EffectCount, Is.EqualTo(expectedEffects.Length));
        Assert.That(result[0].SourceCount, Is.EqualTo(sourceArray.Length));
        Assert.That(actualEffects.Length, Is.EqualTo(expectedEffects.Length));

        for (int i = 0; i < expectedEffects.Length; i++)
        {
            Assert.That(actualEffects[i].Target, Is.EqualTo(expectedEffects[i].Target));
            Assert.That(actualEffects[i].FromCell, Is.EqualTo(expectedEffects[i].FromCell));
            Assert.That(actualEffects[i].ToCell, Is.EqualTo(expectedEffects[i].ToCell));
        }
    }

    private static BehaviorMovementReductionInput BuildReductionInput(
        uint sequence,
        int2 direction,
        int strength,
        uint tick)
    {
        return new BehaviorMovementReductionInput
        {
            RequestId = CreateRequestId(sequence),
            RequestEntity = new Entity { Index = (int)sequence, Version = 1 },
            Direction = direction,
            Strength = strength,
            Tick = tick,
            Priority = 1,
            StableSortKey = sequence
        };
    }

    private static BehaviorMovementSolveInput BuildSolveInput(
        BehaviorMovementReductionStatus status,
        int2 direction,
        byte hasResolvedBody,
        byte canTranslate,
        byte hasIndex)
    {
        return new BehaviorMovementSolveInput
        {
            SubjectBody = new Entity { Index = 300, Version = 1 },
            HasResolvedBody = hasResolvedBody,
            CanTranslate = canTranslate,
            HasGridSpatialIndex = hasIndex,
            Reduction = new BehaviorMovementReduction
            {
                Status = status,
                Direction = direction,
                Strength = 1,
                Tick = 1,
                RepresentativeRequestId = CreateRequestId(1),
                RepresentativeRequestEntity = new Entity { Index = 301, Version = 1 }
            }
        };
    }

    private Entity CreateGridEntity(int2 cell, ulong stableId, bool pushable = false)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new GridPresenceTag());
        entityManager.AddComponentData(entity, new GridBlockerTag());
        entityManager.AddComponentData(entity, new StableEntityId { Value = stableId });

        if (pushable)
        {
            entityManager.AddComponentData(entity, new PushableTag());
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
        }

        return body;
    }

    private void AddOwnedTag(Entity entity, GameplayTagId tag)
    {
        var tags = entityManager.HasBuffer<OwnedGameplayTag>(entity)
            ? entityManager.GetBuffer<OwnedGameplayTag>(entity)
            : entityManager.AddBuffer<OwnedGameplayTag>(entity);
        tags.Add(new OwnedGameplayTag { Tag = tag, Count = 1 });
    }

    private void BuildSpatialAndBodyIndexes()
    {
        var tickEvent = entityManager.HasComponent<TickPipelineEvent>(GetSingletonEntity<TickPipelineEvent>())
            ? entityManager.GetComponentData<TickPipelineEvent>(GetSingletonEntity<TickPipelineEvent>())
            : new TickPipelineEvent { SourceId = 1 };
        tickEvent.Flags |= TickPipelineFlags.ActiveGameplay;
        SetSingleton(tickEvent);
        MarkOwnerIndexDirty<RigidBodyScopeTag>();
        gridSpatialIndexSystem.Update();
        rigidBodyOwnerIndexSystem.Update();
    }

    private void MarkOwnerIndexDirty<TScope>()
        where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyMemberOwnerIndexDirtyTag<TScope>));

        if (query.IsEmptyIgnoreFilter)
        {
            var dirty = entityManager.CreateEntity();
            entityManager.AddComponentData(dirty, new BodyMemberOwnerIndexDirtyTag<TScope>());
        }
    }

    private void AddResolvedBody(Entity request, Entity member)
    {
        if (!entityManager.HasComponent<BehaviorResolveResult>(request))
        {
            entityManager.AddComponentData(request, new BehaviorResolveResult
            {
                Status = BehaviorResolveStatus.Succeeded,
                IsTerminal = 0
            });
        }

        var body = FindRigidBody(member);
        var bodies = entityManager.HasBuffer<BehaviorResolvedBody>(request)
            ? entityManager.GetBuffer<BehaviorResolvedBody>(request)
            : entityManager.AddBuffer<BehaviorResolvedBody>(request);
        bodies.Add(new BehaviorResolvedBody { Body = body });
        var members = entityManager.HasBuffer<BehaviorResolvedMember>(request)
            ? entityManager.GetBuffer<BehaviorResolvedMember>(request)
            : entityManager.AddBuffer<BehaviorResolvedMember>(request);
        members.Add(new BehaviorResolvedMember { Body = body, Member = member });
    }

    private void AddResolvedBody(Entity request, Entity body, params Entity[] bodyMembers)
    {
        if (!entityManager.HasComponent<BehaviorResolveResult>(request))
        {
            entityManager.AddComponentData(request, new BehaviorResolveResult
            {
                Status = BehaviorResolveStatus.Succeeded,
                IsTerminal = 0
            });
        }

        var bodies = entityManager.HasBuffer<BehaviorResolvedBody>(request)
            ? entityManager.GetBuffer<BehaviorResolvedBody>(request)
            : entityManager.AddBuffer<BehaviorResolvedBody>(request);
        bodies.Add(new BehaviorResolvedBody { Body = body });
        var members = entityManager.HasBuffer<BehaviorResolvedMember>(request)
            ? entityManager.GetBuffer<BehaviorResolvedMember>(request)
            : entityManager.AddBuffer<BehaviorResolvedMember>(request);

        for (int i = 0; i < bodyMembers.Length; i++)
        {
            members.Add(new BehaviorResolvedMember { Body = body, Member = bodyMembers[i] });
        }
    }

    private Entity FindRigidBody(Entity member)
    {
        if (entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(member))
        {
            return entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(member).Body;
        }

        using var query = entityManager.CreateEntityQuery(typeof(BodyTag<RigidBodyScopeTag>), typeof(BodyMember));
        using var bodies = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < bodies.Length; i++)
        {
            var members = entityManager.GetBuffer<BodyMember>(bodies[i]);

            for (int j = 0; j < members.Length; j++)
            {
                if (members[j].Member == member)
                {
                    return bodies[i];
                }
            }
        }

        return Entity.Null;
    }

    private Entity GetSinglePushRequestEntity()
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestInput));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private Entity FindPushRequestByTarget(Entity target)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestInput));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var request = entityManager.GetComponentData<BehaviorRequest>(entities[i]);

            if (request.Target == target)
            {
                return entities[i];
            }
        }

        return Entity.Null;
    }

    private Entity FindPushRequestByTargetAndDirection(Entity target, int2 direction)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestInput));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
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

    private int CountPushRequestsForTarget(Entity target, int2 direction)
    {
        var count = 0;
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestInput));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var request = entityManager.GetComponentData<BehaviorRequest>(entities[i]);
            var input = entityManager.GetComponentData<BehaviorPushRequestInput>(entities[i]);

            if (request.Target == target && math.all(input.Direction == direction))
            {
                count++;
            }
        }

        return count;
    }

    private static bool ContainsPlanSource(
        DynamicBuffer<BehaviorConsequencePlanSource> sources,
        Entity sourceRequest,
        BehaviorConsequencePlanSourceRole role)
    {
        for (int i = 0; i < sources.Length; i++)
        {
            if (sources[i].SourceRequestEntity == sourceRequest && sources[i].SourceRole == role)
            {
                return true;
            }
        }

        return false;
    }

    private int Count<T>()
        where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private static void AssertGeneratedId(string kind, string id, string owner, ulong numericId)
    {
        for (int i = 0; i < BehaviorGeneratedIdRegistryCatalog.EntryCount; i++)
        {
            var entry = BehaviorGeneratedIdRegistryCatalog.GetEntry(i);

            if (entry.Kind.ToString() == kind && entry.Id.ToString() == id)
            {
                Assert.That(entry.Owner.ToString(), Is.EqualTo(owner));
                Assert.That(entry.NumericId, Is.EqualTo(numericId));
                return;
            }
        }

        Assert.Fail($"Missing generated id registry entry: {kind}:{id}");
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

    private Entity GetSingletonEntity<T>()
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.GetSingletonEntity();
    }

    private static BehaviorRequestId CreateRequestId(uint sequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 303 },
            LocalSequence = sequence
        };
    }
}

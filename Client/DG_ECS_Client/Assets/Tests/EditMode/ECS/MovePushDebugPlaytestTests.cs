using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Scenes;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
#endif

public sealed class MovePushDebugPlaytestTests
{
    private World world;
    private EntityManager entityManager;

    [SetUp]
    public void SetUp()
    {
        world = new World("MovePushDebugPlaytestTests");
        entityManager = world.EntityManager;
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void RuntimeWorldEditorPushBox_CreatesMinimalGridBodyAndPushableFacts()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Right);

        AssertGridEntity(actor, new int2(0, 0));
        AssertGridEntity(box, new int2(1, 0));
        Assert.That(entityManager.HasComponent<PushableTag>(box), Is.True);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(actor), Is.True);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(box), Is.True);
        Assert.That(Count<BodySourceGrantRequest<RigidBodyScopeTag>>(), Is.EqualTo(2));
        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(1));
    }

    [Test]
    public void RuntimeWorldEditorMoveRight_CreatesBehaviorStartWithoutMovingActor()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);

        var request = RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest(entityManager, actor, RuntimeWorldEditorDirection.Right);

        Assert.That(request, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        var start = entityManager.GetComponentData<BehaviorStartRequest>(request);
        Assert.That(start.Owner, Is.EqualTo(actor));
        Assert.That(start.Anchor, Is.EqualTo(actor));
        Assert.That(RuntimeWorldEditorUtility.TryGetMoveCommandBinding(out var binding), Is.True);
        Assert.That(start.DefinitionId.Value, Is.EqualTo(binding.DefinitionId.Value));
        var target = entityManager.GetComponentData<BehaviorRuntimeRequestInputTarget>(request);
        Assert.That(target.RequestTypeId.Value, Is.EqualTo(binding.RequestTypeId.Value));
        Assert.That(target.Target, Is.EqualTo(actor));
        Assert.That(entityManager.HasComponent<MoveDirection>(request), Is.True);
        Assert.That(entityManager.GetComponentData<MoveDirection>(request).Value, Is.EqualTo(GridDirection.Right));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void RuntimeWorldEditorFullTick_CreatesTickDriverRequestOnly()
    {
        RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Right);

        RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);

        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(1));
        var request = GetSingle<TickDriverRequest>();
        Assert.That(request.Flags, Is.EqualTo(TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm | TickPipelineFlags.Commit | TickPipelineFlags.AdvanceSimulation));
        Assert.That(Count<TickPipelineEvent>(), Is.EqualTo(0));
        Assert.That(Count<SimulationTick>(), Is.EqualTo(0));
    }

    [Test]
    public void RuntimeWorldEditorScenarioSetup_DoesNotCreatePresentationState()
    {
        RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Wall, new int2(1, 0), RuntimeWorldEditorDirection.Right);

        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
        Assert.That(Count<PresentationSource>(), Is.EqualTo(0));
    }

    [Test]
    public void RuntimeWorldEditorInspection_GuidesPushBoxFlowWithoutWritingFacts()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Right);
        var beforeNodeStateCount = Count<PresentationNodeState>();

        var initial = RuntimeWorldEditorUtility.InspectMovePush(entityManager, actor);

        Assert.That(initial.Selected.Exists, Is.True);
        Assert.That(initial.Selected.HasRigidBodyMemberOwner, Is.True);
        Assert.That(initial.LatestMove.Exists, Is.False);
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(beforeNodeStateCount));

        var move = CreateMoveRequest(actor, RuntimeWorldEditorDirection.Right);
        var withMove = RuntimeWorldEditorUtility.InspectMovePush(entityManager, actor);

        Assert.That(withMove.LatestMove.Exists, Is.True);
        Assert.That(withMove.LatestMove.Target, Is.EqualTo(actor));
        Assert.That(withMove.LatestPush.Exists, Is.False);

        AddPushCreatedResult(move, box);
        var withPush = RuntimeWorldEditorUtility.InspectMovePush(entityManager, actor);

        Assert.That(withPush.LatestMove.HasTerminal, Is.True);
        Assert.That(withPush.LatestMove.ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(withPush.LatestMove.TerminalReason, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(withPush.LatestPush.Exists, Is.True);
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));

        entityManager.SetComponentData(box, new GridPosition { Value = new int2(2, 0) });
        var passed = RuntimeWorldEditorUtility.InspectMovePush(entityManager, actor);

        Assert.That(passed.LatestPush.Target, Is.EqualTo(box));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(2, 0)));
    }

    [Test]
    public void RuntimeWorldEditorInspection_ReadsBlockedFlow()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Wall, new int2(1, 0), RuntimeWorldEditorDirection.Right);

        var move = CreateMoveRequest(actor, RuntimeWorldEditorDirection.Right);
        entityManager.AddComponentData(move, new BehaviorRequestTerminal
        {
            ResultClassId = BehaviorResultClasses.Blocked,
            ReasonId = BehaviorResultReasons.ConsequenceBlocked,
            TerminalTick = 1
        });
        var inspection = RuntimeWorldEditorUtility.InspectMovePush(entityManager, actor);

        Assert.That(inspection.LatestMove.HasTerminal, Is.True);
        Assert.That(inspection.LatestMove.ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(inspection.LatestMove.TerminalReason, Is.EqualTo(BehaviorResultReasons.ConsequenceBlocked));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
    }

#if UNITY_EDITOR
    [Test]
    [Explicit("Runs editor setup, scene switching, AssetDatabase refresh and SubScene import; keep out of full automated EditMode.")]
    public void SetupMenu_ConfiguresPresentationCatalogThroughSubScene()
    {
        Assert.That(EditorApplication.ExecuteMenuItem("DG Entity/Debug/Setup Move Push Playtest"), Is.True);

        var activeScenePath = EditorSceneManager.GetActiveScene().path;
        var debugScene = EditorSceneManager.OpenScene("Assets/Scenes/Sandbox/MovePushDebug.unity", OpenSceneMode.Single);
        var subScene = GameObject.Find("MovePushDebugPresentationSubScene").GetComponent<SubScene>();
        var mainCatalog = GameObject.Find("PresentationPrefabCatalog");
        var subSceneAsset = subScene.SceneAsset;
        var subScenePath = AssetDatabase.GetAssetPath(subSceneAsset);
        var catalogScene = EditorSceneManager.OpenScene(subScenePath, OpenSceneMode.Additive);
        var catalogObject = FindRootObject(catalogScene, "PresentationPrefabCatalog");
        var catalog = catalogObject.GetComponent<PresentationPrefabCatalogAuthoring>();
        var camera = Camera.main;
        var debugObject = GameObject.Find("MovePushDebugConsole");
        var runtimeWorldEditor = debugObject.GetComponent<RuntimeWorldEditor>();
        var playerControl = debugObject.GetComponent<MovePushDebugPlayerControl>();

        Assert.That(activeScenePath, Is.EqualTo("Assets/Scenes/BootStrap.unity"));
        Assert.That(debugScene.path, Is.EqualTo("Assets/Scenes/Sandbox/MovePushDebug.unity"));
        Assert.That(subScene, Is.Not.Null);
        Assert.That(subScene.AutoLoadScene, Is.True);
        Assert.That(subScenePath, Is.EqualTo("Assets/Scenes/Sandbox/MovePushDebugPresentationSubScene.unity"));
        Assert.That(mainCatalog, Is.Null);
        Assert.That(catalogObject, Is.Not.Null);
        Assert.That(catalog.NodePresentationPrefab, Is.Not.Null);
        Assert.That(camera, Is.Not.Null);
        Assert.That(camera.orthographic, Is.True);
        Assert.That(camera.orthographicSize, Is.EqualTo(5.5f).Within(0.001f));
        Assert.That(camera.transform.position.x, Is.EqualTo(1.5f).Within(0.001f));
        Assert.That(camera.transform.position.y, Is.EqualTo(10f).Within(0.001f));
        Assert.That(camera.transform.position.z, Is.EqualTo(1.5f).Within(0.001f));
        Assert.That(camera.transform.eulerAngles.x, Is.EqualTo(90f).Within(0.001f));
        Assert.That(camera.transform.eulerAngles.y, Is.EqualTo(0f).Within(0.001f));
        Assert.That(camera.transform.eulerAngles.z, Is.EqualTo(0f).Within(0.001f));
        Assert.That(runtimeWorldEditor, Is.Not.Null);
        Assert.That(runtimeWorldEditor.DebugEnabled, Is.True);
        Assert.That(runtimeWorldEditor.GridPlane, Is.EqualTo(RuntimeWorldEditorGridPlane.XZ));
        Assert.That(runtimeWorldEditor.CellSize, Is.EqualTo(1f).Within(0.001f));
        Assert.That(playerControl, Is.Not.Null);
        Assert.That(playerControl.DebugEnabled, Is.True);
        Assert.That(playerControl.AutoFullTickAfterMove, Is.True);
        Assert.That(playerControl.AutoRunPendingMovePushFullTicks, Is.True);
        Assert.That(playerControl.PendingMovePushFullTickIntervalSeconds, Is.EqualTo(0.5f).Within(0.001f));
        Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(debugObject), Is.EqualTo(0));

        EditorSceneManager.CloseScene(catalogScene, true);
    }
#endif

    [Test]
    public void RuntimeWorldEditorActor_CreatesPlayerControllerBodySourceForKeyboardControl()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);

        var control = GetSingletonEntity<PlayerControllerBodySource>();
        var source = entityManager.GetComponentData<PlayerControllerBodySource>(control);

        Assert.That(source.SourceEntity, Is.EqualTo(actor));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(control), Is.False);
        Assert.That(entityManager.HasBuffer<BodyMember>(control), Is.False);
    }

    [Test]
    public void DebugPlayerControl_RuntimeWorldEditorPushBoxRunsThroughRealTickPipeline()
    {
        var pipeline = new MovePushPipeline(world);
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Right);

        pipeline.RunQueuedTick();

        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(actor), Is.True);
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(box), Is.True);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(actor), Is.True);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(box), Is.True);

        var result = MovePushDebugPlayerControlUtility.TryMove(entityManager, 0UL, RuntimeWorldEditorDirection.Right, true);

        Assert.That(result.BehaviorStartRequestCount, Is.EqualTo(1));
        Assert.That(result.CreatedTickRequest, Is.True);

        pipeline.RunQueuedTick();
        var move = FindMoveRequestByActor(actor);

        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(move).ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));

        var state = new MovePushDebugPlayerControlChainTickState
        {
            IsActive = true,
            NextFullTickTime = 1f
        };
        var created = MovePushDebugPlayerControlUtility.TryCreatePendingMovePushFullTickRequest(
            entityManager,
            ref state,
            1f,
            0.5f,
            out var followUpTick,
            out var reason);

        Assert.That(created, Is.True);
        Assert.That(followUpTick, Is.Not.EqualTo(Entity.Null));
        Assert.That(reason, Is.EqualTo(MovePushDebugPlayerControlUtility.ChainTickReasonPendingMovePushWork));

        pipeline.RunQueuedTick();

        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(2, 0)));
        var push = FindPushRequestByTarget(box);
        Assert.That(push, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(push).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));

        created = MovePushDebugPlayerControlUtility.TryCreatePendingMovePushFullTickRequest(
            entityManager,
            ref state,
            1.5f,
            0.5f,
            out _,
            out reason);

        Assert.That(created, Is.False);
        Assert.That(reason, Is.EqualTo(MovePushDebugPlayerControlUtility.ChainTickReasonNoPendingMovePushWork));
        Assert.That(state.IsActive, Is.False);
    }

    [Test]
    public void ConfiguredMoveWithoutRuntimeDirectionUsesExistingMissingInputLifecycle()
    {
        var pipeline = new MovePushPipeline(world);
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var startRequest = entityManager.CreateEntity();
        entityManager.AddComponentData(startRequest, new BehaviorStartRequest
        {
            Owner = actor,
            Anchor = actor,
            RuntimeId = new BehaviorRuntimeId { Value = 9301 },
            DefinitionId = BehaviorGeneratedDefinitionCatalog.GetDefinition(0).DefinitionId
        });
        entityManager.AddComponentData(startRequest, new BehaviorRuntimeRequestInputTarget
        {
            RequestTypeId = BehaviorMovePushRequestTypes.MoveRequest,
            Target = actor
        });
        RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);

        pipeline.RunQueuedTick();
        var move = FindMoveRequestByActor(actor);

        Assert.That(move, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.HasComponent<MoveDirection>(move), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(move), Is.True);
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(move);
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceFailed));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("MissingInput:GridDisplacement"));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        var body = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(actor).Body;
        Assert.That(entityManager.HasBuffer<BehaviorMovementContribution>(body), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(move), Is.False);
        Assert.That(Count<BehaviorCommitApplied>(), Is.EqualTo(0));
    }

    [Test]
    public void GameplayRigidBodyRelationAdapterCompositeMovesTogetherThroughStandardMovePushPipeline()
    {
        var pipeline = new MovePushPipeline(world);
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Left);
        entityManager.RemoveComponent<PushableTag>(box);
        RuntimeWorldEditorUtility.ApplyPortGameplayEffect(entityManager, actor, RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.ApplyPortGameplayEffect(entityManager, box, RuntimeWorldEditorDirection.Left);

        pipeline.RunQueuedTick();

        Assert.That(new GameplayTagViewQuery(entityManager).HasTag(actor, GameplayPortTagIds.Right), Is.True);
        Assert.That(new GameplayTagViewQuery(entityManager).HasTag(box, GameplayPortTagIds.Left), Is.True);
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        var edge = GetSingleEntity<GraphEdge>();
        Assert.That(entityManager.HasComponent<HardEdgeTag>(edge), Is.True);
        Assert.That(Count<BodyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        var body = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(actor).Body;
        Assert.That(entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(box).Body, Is.EqualTo(body));
        Assert.That(entityManager.GetBuffer<BodyMember>(body).Length, Is.EqualTo(2));

        RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest(entityManager, actor, RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);
        pipeline.RunQueuedTick();
        var move = FindMoveRequestByActor(actor);

        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(2, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(move).ResultClassId, Is.EqualTo(BehaviorResultClasses.Succeeded));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(move).ReasonId, Is.Not.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(Count<BehaviorPushRequestInput>(), Is.EqualTo(0));
    }

    [Test]
    public void GameplayRigidBodyRelationAdapterCompositeMoveBlockedByWall()
    {
        var pipeline = new MovePushPipeline(world);
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Left);
        RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Wall, new int2(2, 0), RuntimeWorldEditorDirection.Right);
        entityManager.RemoveComponent<PushableTag>(box);
        RuntimeWorldEditorUtility.ApplyPortGameplayEffect(entityManager, actor, RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.ApplyPortGameplayEffect(entityManager, box, RuntimeWorldEditorDirection.Left);
        pipeline.RunQueuedTick();
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(1));

        RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest(entityManager, actor, RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);
        pipeline.RunQueuedTick();
        var move = FindMoveRequestByActor(actor);

        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(move).ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(move).ReasonId, Is.EqualTo(BehaviorResultReasons.ConsequenceBlocked));
        Assert.That(Count<BehaviorPushRequestInput>(), Is.EqualTo(0));
    }

    [Test]
    public void GameplayRigidBodyRelationAdapterPortedPushableCompositeCanBePushedByExternalActor()
    {
        var pipeline = new MovePushPipeline(world);
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Right);
        var linked = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Wall, new int2(2, 0), RuntimeWorldEditorDirection.Left);
        RuntimeWorldEditorUtility.ApplyPortGameplayEffect(entityManager, box, RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.ApplyPortGameplayEffect(entityManager, linked, RuntimeWorldEditorDirection.Left);
        pipeline.RunQueuedTick();
        var body = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(box).Body;
        Assert.That(entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(linked).Body, Is.EqualTo(body));

        RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest(entityManager, actor, RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);
        pipeline.RunQueuedTick();
        var move = FindMoveRequestByActor(actor);

        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(move).ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        var push = FindPushRequestByTarget(box);
        Assert.That(push, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(linked).Value, Is.EqualTo(new int2(2, 0)));

        RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);
        pipeline.RunQueuedTick();

        Assert.That(entityManager.GetComponentData<BehaviorCommitApplied>(push).Tick, Is.GreaterThan(0));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(2, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(linked).Value, Is.EqualTo(new int2(3, 0)));
    }

    [Test]
    public void GameplayRigidBodyRelationAdapterCompositeSplitsAfterPortRemoveAndMovesSeparately()
    {
        var pipeline = new MovePushPipeline(world);
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Left);
        RuntimeWorldEditorUtility.ApplyPortGameplayEffect(entityManager, actor, RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.ApplyPortGameplayEffect(entityManager, box, RuntimeWorldEditorDirection.Left);
        pipeline.RunQueuedTick();
        var edge = GetSingleEntity<GraphEdge>();
        var initialBody = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(actor).Body;
        Assert.That(entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(box).Body, Is.EqualTo(initialBody));

        var rightPortEffect = FindActiveGameplayEffect(actor, GameplayPortEffectSpecIds.Right);
        Assert.That(rightPortEffect, Is.Not.EqualTo(Entity.Null));
        CreateGameplayEffectRemoveRequest(rightPortEffect);
        RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);
        pipeline.RunQueuedTick();
        Assert.That(new GameplayTagViewQuery(entityManager).HasTag(actor, GameplayPortTagIds.Right), Is.False);

        new RelationCrud(entityManager).DestroyEdge(edge);
        RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);
        pipeline.RunQueuedTick();
        RuntimeWorldEditorUtility.CreateCleanupRequest(entityManager);
        pipeline.RunQueuedTick();
        RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);
        pipeline.RunQueuedTick();

        Assert.That(entityManager.Exists(edge), Is.True);
        Assert.That(entityManager.HasComponent<PendingDestroy>(edge), Is.True);
        Assert.That(entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(actor).Body, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(box).Body, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(actor).Body, Is.Not.EqualTo(entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(box).Body));

        RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest(entityManager, actor, RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);
        pipeline.RunQueuedTick();
        var move = FindMoveRequestByActor(actor);

        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(box).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(move).ReasonId, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(FindPushRequestByTarget(box), Is.Not.EqualTo(Entity.Null));
    }

    [Test]
    public void SavedIpushLayoutPlacesPortedPushBoxesButNoMoveActor()
    {
        var pipeline = new MovePushPipeline(world);
        Assert.That(RuntimeWorldEditorUtility.TryLoadLayout("Assets/DebugLayouts/ipush.dgentitylayout.json", out var document, out var reason), Is.True, reason);

        var placed = RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, int2.zero);
        pipeline.RunQueuedTick();

        Assert.That(placed, Is.EqualTo(document.Entries.Count));
        Assert.That(Count<ActiveGameplayEffect>(), Is.GreaterThan(0));
        Assert.That(Count<GraphEdge>(), Is.GreaterThan(0));
        var leftMost = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(0, 0));
        Assert.That(leftMost, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.HasComponent<PushableTag>(leftMost), Is.True);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(leftMost), Is.True);
        Assert.That(RuntimeWorldEditorUtility.CanCreateMoveBehaviorStartRequest(entityManager, leftMost), Is.False);
    }

    private void AssertGridEntity(Entity entity, int2 cell)
    {
        Assert.That(entityManager.HasComponent<GridPosition>(entity), Is.True);
        Assert.That(entityManager.HasComponent<GridPresenceTag>(entity), Is.True);
        Assert.That(entityManager.HasComponent<GridBlockerTag>(entity), Is.True);
        Assert.That(entityManager.HasComponent<StableEntityId>(entity), Is.True);
        Assert.That(entityManager.GetComponentData<GridPosition>(entity).Value, Is.EqualTo(cell));
    }

    private int Count<T>()
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.CalculateEntityCount();
    }

    private T GetSingle<T>()
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return entityManager.GetComponentData<T>(query.GetSingletonEntity());
    }

    private Entity GetSingleEntity<T>()
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.GetSingletonEntity();
    }

    private Entity GetSingletonEntity<T>()
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.GetSingletonEntity();
    }

    private Entity FindPushRequestByTarget(Entity target)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorPushRequestInput));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            if (entityManager.GetComponentData<BehaviorRequest>(entities[i]).Target == target)
            {
                return entities[i];
            }
        }

        return Entity.Null;
    }

    private Entity FindMoveRequestByActor(Entity actor)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            var request = entityManager.GetComponentData<BehaviorRequest>(entities[i]);

            if (request.Actor == actor
                && request.Target == actor
                && request.RequestTypeId.Value == BehaviorMovePushRequestTypes.Move)
            {
                return entities[i];
            }
        }

        return Entity.Null;
    }

    private Entity FindActiveGameplayEffect(Entity target, GameplayEffectSpecId specId)
    {
        using var query = entityManager.CreateEntityQuery(typeof(ActiveGameplayEffect));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            var active = entityManager.GetComponentData<ActiveGameplayEffect>(entities[i]);

            if (active.Target == target
                && active.State == ActiveGameplayEffectState.Active
                && active.SpecId.Value == specId.Value)
            {
                return entities[i];
            }
        }

        return Entity.Null;
    }

    private Entity CreateGameplayEffectRemoveRequest(Entity activeEffect)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GameplayEffectRemoveRequest
        {
            ActiveEffect = activeEffect
        });
        return request;
    }

    private Entity CreateMoveRequest(Entity actor, RuntimeWorldEditorDirection direction)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = new BehaviorRequestId
            {
                RuntimeId = new BehaviorRuntimeId { Value = RuntimeWorldEditorUtility.BehaviorRuntimeId },
                LocalSequence = 1
            },
            Actor = actor,
            Target = actor,
            RequestTypeId = BehaviorMovePushRequestTypes.MoveRequest,
            CreatedTick = 1,
            Priority = 1
        });
        entityManager.AddComponentData(request, new MoveDirection
        {
            Value = direction == RuntimeWorldEditorDirection.Left ? GridDirection.Left : GridDirection.Right
        });
        return request;
    }

    private void AddPushCreatedResult(Entity move, Entity box)
    {
        entityManager.AddComponentData(move, new BehaviorRequestTerminal
        {
            ResultClassId = BehaviorResultClasses.Succeeded,
            ReasonId = BehaviorMovePushResultReasons.PushRequestCreated,
            TerminalTick = 1
        });

        var push = entityManager.CreateEntity();
        var request = entityManager.GetComponentData<BehaviorRequest>(move);
        entityManager.AddComponentData(push, new BehaviorRequest
        {
            RequestId = new BehaviorRequestId
            {
                RuntimeId = new BehaviorRuntimeId { Value = RuntimeWorldEditorUtility.BehaviorRuntimeId },
                LocalSequence = request.RequestId.LocalSequence + 1
            },
            Target = box,
            RequestTypeId = BehaviorMovePushRequestTypes.PushRequest,
            CreatedTick = 1
        });
        entityManager.AddComponentData(push, new BehaviorRequestReadyTick { ReadyTick = 2 });
        entityManager.AddComponentData(push, new BehaviorPushRequestInput
        {
            Direction = new int2(1, 0),
            SourceEntity = move,
            SourceRequestId = request.RequestId
        });
    }

    private sealed class MovePushPipeline
    {
        private readonly SimulationTickDriverSystem driverSystem;
        private readonly SimulationTickSystem tickSystem;
        private readonly TickServiceSystemGroup serviceGroup;
        private readonly TickCommitSystemGroup tickCommitGroup;
        private readonly TickEndSystemGroup endGroup;
        private readonly EventCleanupSystem eventCleanupSystem;

        public MovePushPipeline(World world)
        {
            driverSystem = world.CreateSystemManaged<SimulationTickDriverSystem>();
            tickSystem = world.CreateSystemManaged<SimulationTickSystem>();
            eventCleanupSystem = world.CreateSystemManaged<EventCleanupSystem>();

            var gameplayEffectGroup = world.CreateSystemManaged<GameplayEffectSystemGroup>();
            gameplayEffectGroup.AddSystemToUpdateList(world.CreateSystemManaged<GameplayEffectApplySystem>());
            gameplayEffectGroup.AddSystemToUpdateList(world.CreateSystemManaged<GameplayEffectLifecycleSystem>());
            gameplayEffectGroup.AddSystemToUpdateList(world.CreateSystemManaged<GameplayEffectViewRebuildSystem>());
            gameplayEffectGroup.SortSystems();

            var gameplayRelationGroup = world.CreateSystemManaged<GameplayRelationUpdateSystemGroup>();
            gameplayRelationGroup.AddSystemToUpdateList(world.CreateSystemManaged<GameplayRigidBodyRelationAdapterSystem>());
            gameplayRelationGroup.AddSystemToUpdateList(world.CreateSystemManaged<RigidBodySourceGrantRequestSystem>());
            gameplayRelationGroup.AddSystemToUpdateList(world.CreateSystemManaged<RigidBodySourceReleaseRequestSystem>());
            gameplayRelationGroup.AddSystemToUpdateList(world.CreateSystemManaged<RigidBodySourceGrantResolutionSystem>());
            gameplayRelationGroup.AddSystemToUpdateList(world.CreateSystemManaged<RigidBodySourceCommandSystem>());
            gameplayRelationGroup.AddSystemToUpdateList(world.CreateSystemManaged<RigidBodyGraphDirtySystem>());
            gameplayRelationGroup.AddSystemToUpdateList(world.CreateSystemManaged<GraphLifecycleSystem>());
            gameplayRelationGroup.AddSystemToUpdateList(world.CreateSystemManaged<GraphIncidentIndexBuildSystem>());
            gameplayRelationGroup.AddSystemToUpdateList(world.CreateSystemManaged<RigidBodySourceDirtySystem>());
            gameplayRelationGroup.AddSystemToUpdateList(world.CreateSystemManaged<RigidBodyLifecycleSystem>());
            gameplayRelationGroup.AddSystemToUpdateList(world.CreateSystemManaged<RigidBodyMemberOwnerIndexSystem>());
            gameplayRelationGroup.AddSystemToUpdateList(world.CreateSystemManaged<GridSpatialIndexBuildSystem>());
            gameplayRelationGroup.SortSystems();

            var runtimeStartInputTransferGroup = world.CreateSystemManaged<BehaviorRuntimeStartInputTransferSystemGroup>();
            runtimeStartInputTransferGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorMovePushStartInputTransferSystem>());
            runtimeStartInputTransferGroup.SortSystems();

            var runtimeRequestInputTransferGroup = world.CreateSystemManaged<BehaviorRuntimeRequestInputTransferSystemGroup>();
            runtimeRequestInputTransferGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorMovePushRequestInputTransferSystem>());
            runtimeRequestInputTransferGroup.SortSystems();

            var requestGateGroup = world.CreateSystemManaged<BehaviorRequestGateSystemGroup>();
            requestGateGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRequestReadyTickGateSystem>());
            requestGateGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRequestTagGateSystem>());
            requestGateGroup.SortSystems();

            var requestGroup = world.CreateSystemManaged<BehaviorRequestDeclarationSystemGroup>();
            requestGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorMoveRequestDeclarationSystem>());
            requestGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorPushRequestDeclarationSystem>());
            requestGroup.SortSystems();

            var resolverDeclarationGroup = world.CreateSystemManaged<BehaviorResolverDeclarationValidationSystemGroup>();
            resolverDeclarationGroup.AddSystemToUpdateList(world.CreateSystemManaged<TargetScopedBodyStrategyDeclarationSystem>());
            resolverDeclarationGroup.AddSystemToUpdateList(world.CreateSystemManaged<RigidBodyScopeDeclarationSystem>());
            resolverDeclarationGroup.SortSystems();

            var resolverStrategyGroup = world.CreateSystemManaged<BehaviorResolverStrategySystemGroup>();
            resolverStrategyGroup.AddSystemToUpdateList(world.CreateSystemManaged<RigidTargetScopedBodyResolverSystem>());
            resolverStrategyGroup.SortSystems();

            var claimGroup = world.CreateSystemManaged<BehaviorClaimCandidateBuildSystemGroup>();
            claimGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorClaimCandidateSystem>());
            claimGroup.SortSystems();

            var consequenceGroup = world.CreateSystemManaged<BehaviorConsequenceResolveSystemGroup>();
            var consequenceInputGroup = world.CreateSystemManaged<BehaviorConsequenceInputSystemGroup>();
            consequenceInputGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorConsequenceRequestReadySystem>());
            consequenceInputGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorMovePushMovementContributionSystem>());
            consequenceInputGroup.SortSystems();
            var consequenceReduceGroup = world.CreateSystemManaged<BehaviorConsequenceReduceSystemGroup>();
            consequenceReduceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorMovementContributionReducerSystem>());
            consequenceReduceGroup.SortSystems();
            var consequenceRuleGroup = world.CreateSystemManaged<BehaviorConsequenceRuleSystemGroup>();
            consequenceRuleGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorMovementSolveSystem>());
            consequenceRuleGroup.SortSystems();
            var consequencePlanBuildGroup = world.CreateSystemManaged<BehaviorConsequencePlanBuildSystemGroup>();
            consequencePlanBuildGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorMovementPlanBuildSystem>());
            consequencePlanBuildGroup.SortSystems();
            var consequenceDownstreamGroup = world.CreateSystemManaged<BehaviorConsequenceDownstreamRequestSystemGroup>();
            consequenceDownstreamGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorMovePushBlockedByPushableSystem>());
            consequenceDownstreamGroup.SortSystems();
            consequenceGroup.AddSystemToUpdateList(consequenceInputGroup);
            consequenceGroup.AddSystemToUpdateList(consequenceReduceGroup);
            consequenceGroup.AddSystemToUpdateList(consequenceRuleGroup);
            consequenceGroup.AddSystemToUpdateList(consequencePlanBuildGroup);
            consequenceGroup.AddSystemToUpdateList(consequenceDownstreamGroup);
            consequenceGroup.SortSystems();

            var planGroup = world.CreateSystemManaged<BehaviorPlanArbitrationSystemGroup>();
            planGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorPlanArbitrationSystem>());
            planGroup.SortSystems();

            var behaviorCommitGroup = world.CreateSystemManaged<BehaviorCommitSystemGroup>();
            behaviorCommitGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorGridPositionCommitSystem>());
            behaviorCommitGroup.SortSystems();

            serviceGroup = world.CreateSystemManaged<TickServiceSystemGroup>();
            serviceGroup.AddSystemToUpdateList(gameplayEffectGroup);
            serviceGroup.AddSystemToUpdateList(gameplayRelationGroup);
            serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorGeneratedDefinitionBootstrapSystem>());
            serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorStartRequestSystem>());
            serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorControlRequestSystem>());
            serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorResultResolveSystem>());
            serviceGroup.AddSystemToUpdateList(runtimeStartInputTransferGroup);
            serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorProgramRuntimeAdvanceSystem>());
            serviceGroup.AddSystemToUpdateList(runtimeRequestInputTransferGroup);
            serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRuntimeInputCarrierCleanupSystem>());
            serviceGroup.AddSystemToUpdateList(requestGateGroup);
            serviceGroup.AddSystemToUpdateList(requestGroup);
            serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorResolverDeclarationCountResetSystem>());
            serviceGroup.AddSystemToUpdateList(resolverDeclarationGroup);
            serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorPropagationResolverSystem>());
            serviceGroup.AddSystemToUpdateList(resolverStrategyGroup);
            serviceGroup.AddSystemToUpdateList(claimGroup);
            serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorClaimArbitrationSystem>());
            serviceGroup.AddSystemToUpdateList(consequenceGroup);
            serviceGroup.AddSystemToUpdateList(planGroup);
            serviceGroup.AddSystemToUpdateList(behaviorCommitGroup);
            serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>());
            serviceGroup.SortSystems();

            tickCommitGroup = world.CreateSystemManaged<TickCommitSystemGroup>();
            tickCommitGroup.AddSystemToUpdateList(world.CreateSystemManaged<DeferredDestroySystem>());
            tickCommitGroup.AddSystemToUpdateList(world.CreateSystemManaged<RigidBodyDirtyFromDestroySystem>());
            tickCommitGroup.SortSystems();

            endGroup = world.CreateSystemManaged<TickEndSystemGroup>();
            endGroup.SortSystems();
        }

        public void RunQueuedTick()
        {
            driverSystem.Update();
            tickSystem.Update();
            serviceGroup.Update();
            tickCommitGroup.Update();
            endGroup.Update();
            eventCleanupSystem.Update();
        }
    }

#if UNITY_EDITOR
    private static GameObject FindRootObject(UnityEngine.SceneManagement.Scene scene, string name)
    {
        var roots = scene.GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == name)
            {
                return roots[i];
            }
        }

        return null;
    }
#endif
}

using NUnit.Framework;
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
    public void SetupPushBox_CreatesMinimalGridBodyAndPushableFacts()
    {
        MovePushDebugScenario.SetupPushBox(entityManager);

        var actor = MovePushDebugScenario.FindActor(entityManager);
        var box = MovePushDebugScenario.FindBox(entityManager);

        Assert.That(actor, Is.Not.EqualTo(Entity.Null));
        Assert.That(box, Is.Not.EqualTo(Entity.Null));
        AssertGridEntity(actor, new int2(0, 0));
        AssertGridEntity(box, new int2(1, 0));
        Assert.That(entityManager.HasComponent<PushableTag>(box), Is.True);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(actor), Is.True);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(box), Is.True);
    }

    [Test]
    public void MoveRight_CreatesStandardMoveRequestWithoutMovingActor()
    {
        MovePushDebugScenario.SetupEmptyMove(entityManager);
        var actor = MovePushDebugScenario.FindActor(entityManager);

        var request = MovePushDebugScenario.CreateMoveRightRequest(entityManager);

        Assert.That(request, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.HasComponent<MoveDirection>(request), Is.True);
        Assert.That(entityManager.GetComponentData<MoveDirection>(request).Value, Is.EqualTo(GridDirection.Right));
        var behaviorRequest = entityManager.GetComponentData<BehaviorRequest>(request);
        Assert.That(behaviorRequest.Target, Is.EqualTo(actor));
        Assert.That(behaviorRequest.RequestTypeId.Value, Is.EqualTo(BehaviorMovePushRequestTypes.Move));
    }

    [Test]
    public void FullTick_CreatesTickDriverRequestOnly()
    {
        MovePushDebugScenario.SetupPushBox(entityManager);

        MovePushDebugScenario.QueueFullTick(entityManager);

        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(1));
        var request = GetSingle<TickDriverRequest>();
        Assert.That(request.Flags, Is.EqualTo(TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm | TickPipelineFlags.Commit | TickPipelineFlags.AdvanceSimulation));
        Assert.That(Count<TickPipelineEvent>(), Is.EqualTo(0));
        Assert.That(Count<SimulationTick>(), Is.EqualTo(0));
    }

    [Test]
    public void ScenarioSetup_DoesNotCreatePresentationState()
    {
        MovePushDebugScenario.SetupBlocked(entityManager);

        Assert.That(Count<BehaviorPresentationNodeView>(), Is.EqualTo(0));
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
        Assert.That(Count<PresentationSource>(), Is.EqualTo(0));
    }

    [Test]
    public void Inspection_GuidesPushBoxFlowWithoutWritingFacts()
    {
        MovePushDebugScenario.SetupPushBox(entityManager);
        var actor = MovePushDebugScenario.FindActor(entityManager);
        var box = MovePushDebugScenario.FindBox(entityManager);

        var beforeNodeViewCount = Count<BehaviorPresentationNodeView>();
        var beforeNodeStateCount = Count<PresentationNodeState>();
        var initial = MovePushDebugPlaytestInspectionUtility.Inspect(entityManager);

        Assert.That(initial.ScenarioKind, Is.EqualTo(MovePushDebugScenarioKind.PushBox));
        Assert.That(initial.NextStep, Is.EqualTo(MovePushDebugPlaytestStep.CheckVisibleNodes));
        Assert.That(Count<BehaviorPresentationNodeView>(), Is.EqualTo(beforeNodeViewCount));
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(beforeNodeStateCount));

        AddVisibleNode(actor);
        AddVisibleNode(box);
        var visible = MovePushDebugPlaytestInspectionUtility.Inspect(entityManager);

        Assert.That(visible.HasVisibleNodes, Is.True);
        Assert.That(visible.NextStep, Is.EqualTo(MovePushDebugPlaytestStep.CreateMoveRequest));

        var move = MovePushDebugScenario.CreateMoveRightRequest(entityManager);
        var withMove = MovePushDebugPlaytestInspectionUtility.Inspect(entityManager);

        Assert.That(withMove.HasMoveRequest, Is.True);
        Assert.That(withMove.NextStep, Is.EqualTo(MovePushDebugPlaytestStep.RunFirstTick));

        AddPushCreatedResult(move, box);
        var withPush = MovePushDebugPlaytestInspectionUtility.Inspect(entityManager);

        Assert.That(withPush.HasPushCreated, Is.True);
        Assert.That(withPush.ActorStayedAtOrigin, Is.True);
        Assert.That(withPush.BoxStayedAtStart, Is.True);
        Assert.That(withPush.NextStep, Is.EqualTo(MovePushDebugPlaytestStep.RunSecondTick));

        entityManager.SetComponentData(box, new GridPosition { Value = new int2(2, 0) });
        var passed = MovePushDebugPlaytestInspectionUtility.Inspect(entityManager);

        Assert.That(passed.HasBoxMoved, Is.True);
        Assert.That(passed.NextStep, Is.EqualTo(MovePushDebugPlaytestStep.Passed));
    }

    [Test]
    public void Inspection_GuidesBlockedFlow()
    {
        MovePushDebugScenario.SetupBlocked(entityManager);
        var actor = MovePushDebugScenario.FindActor(entityManager);
        var blocker = MovePushDebugScenario.FindBlocker(entityManager);
        AddVisibleNode(actor);
        AddVisibleNode(blocker);

        var move = MovePushDebugScenario.CreateMoveRightRequest(entityManager);
        var withMove = MovePushDebugPlaytestInspectionUtility.Inspect(entityManager);

        Assert.That(withMove.ScenarioKind, Is.EqualTo(MovePushDebugScenarioKind.Blocked));
        Assert.That(withMove.NextStep, Is.EqualTo(MovePushDebugPlaytestStep.RunFirstTick));

        entityManager.AddComponentData(move, new BehaviorRequestTerminal
        {
            ResultKind = BehaviorResultKind.Blocked,
            Reason = BehaviorRequestTerminalReason.ConsequenceBlocked,
            TerminalTick = 1
        });
        var passed = MovePushDebugPlaytestInspectionUtility.Inspect(entityManager);

        Assert.That(passed.HasBlockedResult, Is.True);
        Assert.That(passed.ActorStayedAtOrigin, Is.True);
        Assert.That(passed.NextStep, Is.EqualTo(MovePushDebugPlaytestStep.Passed));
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
        var runtimeWorldEditor = GameObject.Find("MovePushDebugConsole").GetComponent<RuntimeWorldEditor>();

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
        Assert.That(runtimeWorldEditor.GridPlane, Is.EqualTo(RuntimeWorldEditorGridPlane.XZ));
        Assert.That(runtimeWorldEditor.CellSize, Is.EqualTo(1f).Within(0.001f));

        EditorSceneManager.CloseScene(catalogScene, true);
    }
#endif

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

    private void AddVisibleNode(Entity source)
    {
        var gridPosition = entityManager.GetComponentData<GridPosition>(source).Value;
        var stableId = entityManager.GetComponentData<StableEntityId>(source).Value;
        entityManager.AddComponentData(source, new BehaviorPresentationNodeView
        {
            Source = source,
            GridPosition = gridPosition,
            StableId = stableId,
            Tick = 1
        });
        var presentation = entityManager.CreateEntity();
        entityManager.AddComponentData(presentation, new PresentationSource { Source = source });
        entityManager.AddComponentData(presentation, new PresentationNodeState
        {
            Source = source,
            GridPosition = gridPosition,
            StableId = stableId,
            Tick = 1
        });
    }

    private void AddPushCreatedResult(Entity move, Entity box)
    {
        entityManager.AddComponentData(move, new BehaviorRequestTerminal
        {
            ResultKind = BehaviorResultKind.Succeeded,
            Reason = BehaviorRequestTerminalReason.PushRequestCreated,
            TerminalTick = 1
        });

        var push = entityManager.CreateEntity();
        var request = entityManager.GetComponentData<BehaviorRequest>(move);
        entityManager.AddComponentData(push, new BehaviorRequest
        {
            RequestId = new BehaviorRequestId
            {
                RuntimeId = new BehaviorRuntimeId { Value = MovePushDebugScenario.RuntimeId },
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

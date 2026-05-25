#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public sealed class MovePushDebugPlaytestConsole : MonoBehaviour
{
    private Rect windowRect = new Rect(520f, 16f, 520f, 680f);
    private Vector2 requestScroll;
    private bool showEntityDetails = true;
    private bool showRequestDetails = true;

    public bool Visible = true;

    private void OnGUI()
    {
        if (!Visible)
        {
            return;
        }

        windowRect = GUILayout.Window(GetInstanceID(), windowRect, DrawWindow, "Move / Push Playtest");
    }

    private void DrawWindow(int id)
    {
        var world = World.DefaultGameObjectInjectionWorld;

        if (world == null || !world.IsCreated)
        {
            GUILayout.Label("World: none");
            GUI.DragWindow();
            return;
        }

        var entityManager = world.EntityManager;
        var inspection = MovePushDebugPlaytestInspectionUtility.Inspect(entityManager);
        DrawHeader(inspection);
        DrawSetupButtons(entityManager);
        DrawGuide(entityManager, inspection);
        DrawActions(entityManager, inspection);
        DrawResultChecklist(inspection);
        DrawEntitySummary(inspection);
        DrawRequestSummary(inspection);
        GUI.DragWindow();
    }

    private static void DrawHeader(MovePushDebugPlaytestInspection inspection)
    {
        GUILayout.Label("当前测试: " + ScenarioLabel(inspection.ScenarioKind));
        GUILayout.Label("Tick: " + inspection.Tick
            + "    Pending tick request: " + inspection.PendingTickDriverRequestCount
            + "    Presentation nodes: " + inspection.PresentationNodeStateCount);
    }

    private static void DrawSetupButtons(EntityManager entityManager)
    {
        GUILayout.Space(8f);
        GUILayout.Label("1. 选择一个测试场景");
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("空格移动"))
        {
            MovePushDebugScenario.SetupEmptyMove(entityManager);
            MovePushDebugScenario.QueuePresentationTick(entityManager);
        }

        if (GUILayout.Button("推箱子"))
        {
            MovePushDebugScenario.SetupPushBox(entityManager);
            MovePushDebugScenario.QueuePresentationTick(entityManager);
        }

        if (GUILayout.Button("被阻挡"))
        {
            MovePushDebugScenario.SetupBlocked(entityManager);
            MovePushDebugScenario.QueuePresentationTick(entityManager);
        }

        GUILayout.EndHorizontal();
    }

    private static void DrawGuide(EntityManager entityManager, MovePushDebugPlaytestInspection inspection)
    {
        GUILayout.Space(8f);
        GUILayout.Label("2. 下一步");
        GUILayout.Label(NextActionText(inspection));
        GUILayout.Label(ExpectedResultText(inspection));

        if (inspection.NextStep == MovePushDebugPlaytestStep.CheckVisibleNodes
            && GUILayout.Button("刷新可视化 tick"))
        {
            MovePushDebugScenario.QueuePresentationTick(entityManager);
        }
    }

    private static void DrawActions(EntityManager entityManager, MovePushDebugPlaytestInspection inspection)
    {
        GUILayout.Space(8f);
        GUILayout.Label("3. 执行动作");
        GUILayout.BeginHorizontal();

        GUI.enabled = inspection.ScenarioKind != MovePushDebugScenarioKind.None
            && inspection.HasVisibleNodes
            && !inspection.HasMoveRequest;

        if (GUILayout.Button("Move Right"))
        {
            MovePushDebugScenario.CreateMoveRightRequest(entityManager);
        }

        GUI.enabled = inspection.ScenarioKind != MovePushDebugScenarioKind.None
            && inspection.HasMoveRequest
            && inspection.NextStep != MovePushDebugPlaytestStep.Passed;

        if (GUILayout.Button("Full Tick"))
        {
            MovePushDebugScenario.QueueFullTick(entityManager);
        }

        GUI.enabled = true;

        if (GUILayout.Button("Cleanup Tick"))
        {
            MovePushDebugScenario.QueueCleanup(entityManager);
        }

        GUILayout.EndHorizontal();
    }

    private static void DrawResultChecklist(MovePushDebugPlaytestInspection inspection)
    {
        GUILayout.Space(8f);
        GUILayout.Label("4. 验收状态");
        DrawCheck("场景实体已创建", inspection.ScenarioKind != MovePushDebugScenarioKind.None);
        DrawCheck("可见 node 来自 Presentation", inspection.HasVisibleNodes);
        DrawCheck("Move Right 已创建标准 MoveRequest", inspection.HasMoveRequest);

        if (inspection.ScenarioKind == MovePushDebugScenarioKind.PushBox)
        {
            DrawCheck("第一帧只创建 PushRequest，actor 和 box 不直接移动", inspection.HasPushCreated && inspection.ActorStayedAtOrigin && inspection.BoxStayedAtStart);
            DrawCheck("第二帧 box 通过自己的 PushRequest 移动到 (2, 0)", inspection.HasBoxMoved);
        }
        else if (inspection.ScenarioKind == MovePushDebugScenarioKind.Blocked)
        {
            DrawCheck("请求 blocked，actor 留在 (0, 0)", inspection.HasBlockedResult && inspection.ActorStayedAtOrigin);
        }
        else if (inspection.ScenarioKind == MovePushDebugScenarioKind.EmptyMove)
        {
            DrawCheck("actor 移动到 (1, 0)", inspection.Actor.Exists
                && inspection.Actor.HasGridPosition
                && math.all(inspection.Actor.GridPosition == new int2(1, 0)));
        }
    }

    private void DrawEntitySummary(MovePushDebugPlaytestInspection inspection)
    {
        GUILayout.Space(8f);
        showEntityDetails = GUILayout.Toggle(showEntityDetails, "实体状态");

        if (!showEntityDetails)
        {
            return;
        }

        DrawEntity("Actor", inspection.Actor);
        DrawEntity("Box", inspection.Box);
        DrawEntity("Blocker", inspection.Blocker);
    }

    private void DrawRequestSummary(MovePushDebugPlaytestInspection inspection)
    {
        GUILayout.Space(8f);
        showRequestDetails = GUILayout.Toggle(showRequestDetails, "请求状态");

        if (!showRequestDetails)
        {
            return;
        }

        requestScroll = GUILayout.BeginScrollView(requestScroll, GUILayout.Height(120f));
        GUILayout.Label("Debug requests: " + inspection.RequestCount + "    Push requests: " + inspection.PushRequestCount);
        DrawRequest("Move", inspection.LatestMove);
        DrawRequest("Push", inspection.LatestPush);
        GUILayout.EndScrollView();
    }

    private static void DrawEntity(string label, MovePushDebugEntitySnapshot snapshot)
    {
        if (!snapshot.Exists)
        {
            GUILayout.Label(label + ": none");
            return;
        }

        GUILayout.Label(label
            + " " + FormatEntity(snapshot.Entity)
            + " grid=" + FormatInt2(snapshot.GridPosition)
            + " pushable=" + YesNo(snapshot.HasPushable)
            + " nodeView=" + YesNo(snapshot.HasNodeView)
            + " nodeState=" + YesNo(snapshot.HasPresentationNodeState));
    }

    private static void DrawRequest(string label, MovePushDebugRequestSnapshot snapshot)
    {
        if (!snapshot.Exists)
        {
            GUILayout.Label(label + ": none");
            return;
        }

        var line = label
            + " " + FormatEntity(snapshot.Entity)
            + " target=" + FormatEntity(snapshot.Target)
            + " dir=" + FormatInt2(snapshot.Direction);

        if (snapshot.HasReadyTick)
        {
            line += " ready=" + snapshot.ReadyTick;
        }

        if (snapshot.IsWaitingForReadyTick)
        {
            line += " waiting";
        }

        if (snapshot.HasTerminal)
        {
            line += " terminal=" + snapshot.ResultKind + "/" + snapshot.TerminalReason;
        }

        GUILayout.Label(line);
    }

    private static void DrawCheck(string label, bool passed)
    {
        GUILayout.Label((passed ? "[PASS] " : "[WAIT] ") + label);
    }

    private static string NextActionText(MovePushDebugPlaytestInspection inspection)
    {
        switch (inspection.NextStep)
        {
            case MovePushDebugPlaytestStep.SetupScenario:
                return "先点上面的一个场景，推荐先测“推箱子”。";
            case MovePushDebugPlaytestStep.CheckVisibleNodes:
                return "等待或点击“刷新可视化 tick”，直到 Actor / Box / Blocker 显示 nodeView 和 nodeState。";
            case MovePushDebugPlaytestStep.CreateMoveRequest:
                return "点 Move Right。这里只应该创建标准 MoveRequest，不应该直接移动实体。";
            case MovePushDebugPlaytestStep.RunFirstTick:
                return inspection.ScenarioKind == MovePushDebugScenarioKind.PushBox
                    ? "点 Full Tick 一次。预期只创建 PushRequest，Actor 和 Box 还不移动。"
                    : "点 Full Tick 一次，让现有 BehaviorVm / Commit 链路处理请求。";
            case MovePushDebugPlaytestStep.RunSecondTick:
                return "再点 Full Tick 一次。预期 Box 通过自己的 PushRequest 移动。";
            case MovePushDebugPlaytestStep.Passed:
                return "当前测试通过。直接点另一个场景按钮会重置测试；Cleanup Tick 只推进清理管线。";
            default:
                return "";
        }
    }

    private static string ExpectedResultText(MovePushDebugPlaytestInspection inspection)
    {
        switch (inspection.ScenarioKind)
        {
            case MovePushDebugScenarioKind.PushBox:
                return "推箱子验收: 第一次 Full Tick 产生 PushRequest；第二次 Full Tick 后 Box 到 (2, 0)，Actor 仍在 (0, 0)。";
            case MovePushDebugScenarioKind.Blocked:
                return "被阻挡验收: Full Tick 后 MoveRequest blocked，Actor 仍在 (0, 0)。";
            case MovePushDebugScenarioKind.EmptyMove:
                return "空格移动验收: Full Tick 后 Actor 到 (1, 0)。";
            default:
                return "这个面板只做手动验收，不是正式玩法 UI。";
        }
    }

    private static string ScenarioLabel(MovePushDebugScenarioKind kind)
    {
        switch (kind)
        {
            case MovePushDebugScenarioKind.EmptyMove:
                return "空格移动";
            case MovePushDebugScenarioKind.PushBox:
                return "推箱子";
            case MovePushDebugScenarioKind.Blocked:
                return "被阻挡";
            default:
                return "未选择";
        }
    }

    private static string YesNo(bool value)
    {
        return value ? "yes" : "no";
    }

    private static string FormatEntity(Entity entity)
    {
        return entity == Entity.Null ? "null" : entity.Index + ":" + entity.Version;
    }

    private static string FormatInt2(int2 value)
    {
        return "(" + value.x + ", " + value.y + ")";
    }
}
#endif

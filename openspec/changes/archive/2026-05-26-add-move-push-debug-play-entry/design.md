## Context

BootStrap 是当前工程的启动壳场景，Build Settings 只有 `BootStrap`。Move / Push 行为链路已经通过 EditMode 测试验证，但用户需要一个普通 Play 可进入的手动验证入口。

## Goals / Non-Goals

Goals:

- BootStrap 在 Play 时加载 `MovePushDebug`。
- Editor 菜单可以重复执行并修复测试场景。
- Debug 面板可创建空格移动、推箱子、阻挡三种场景，发出 MoveRequest，并推进完整 tick。
- Debug helper 不直接写移动结果，不创建第二套表现路径。

Non-Goals:

- 不做键盘输入。
- 不做正式玩家 UI。
- 不新增 EventBus、Motion 层、Commit 旁路或 Presentation proxy。
- 不为 actor / box / blocker 新增长期表现分类接口。

## Decisions

- Decision: 使用 BootStrap loader 执行 `SceneManager.LoadScene("MovePushDebug")`。
  - Reason: 符合热更壳场景启动方式，Build Settings 保持 BootStrap 为 index 0。

- Decision: Debug 场景创建测试事实，但 Move / Push 的行为结果只通过标准 BehaviorRequest + TickDriverRequest 推进。
  - Reason: 场景 setup 属于测试夹具，行为语义仍由现有 Runtime / Resolver / Claim / Plan / Commit 决定。

- Decision: Editor 菜单生成最小可渲染 node prefab，并在 `MovePushDebugPresentationSubScene` 中配置 `PresentationPrefabCatalogAuthoring`。
  - Reason: 通过现有 Baker 生成 `PresentationPrefabCatalog`，复用 `BehaviorPresentationNodeView -> PresentationMaterializationSystem`，不新增 GameObject proxy 或 debug-only 渲染路径。
- Decision: `MovePushDebugPlaytestConsole` 以验收向导呈现，而不是只暴露工程按钮和组件列表。
  - Reason: 用户进入 Play 后需要知道先点什么、点完看哪里、什么状态算通过。面板的 `MovePushDebugPlaytestInspection` 只读 ECS 状态，将 actor / box / blocker、MoveRequest、PushRequest、ready tick、terminal result 和 Presentation node 状态翻译成 PASS / WAIT，不写权威事实。

## Manual Verification

1. 运行菜单 `DG Entity/Debug/Setup Move Push Playtest`。
2. 确认 Build Settings 中 `BootStrap` 为 0，`MovePushDebug` 为 1。
3. 打开 `BootStrap` 并进入 Play，确认自动加载 `MovePushDebug`。
4. 确认 `MovePushDebug` 主场景只引用 `MovePushDebugPresentationSubScene`，catalog 位于 SubScene 并由现有 Presentation baking / materialization 使用。
5. 点击 `推箱子`，按面板的“下一步”和“验收状态”区域操作。
6. 当面板显示可见 node 来自 Presentation 后，点击 `Move Right`。
7. 点击一次 `Full Tick`，确认面板显示第一帧只创建 PushRequest，actor 和 box 不直接移动。
8. 再点击一次 `Full Tick`，确认面板显示 box 通过自己的 PushRequest 移动到 `(2, 0)`。
9. 点击 `Cleanup` 后切换到 `被阻挡`，点击 `Move Right` 和 `Full Tick`，确认面板显示 request blocked 且 actor 留在 `(0, 0)`。

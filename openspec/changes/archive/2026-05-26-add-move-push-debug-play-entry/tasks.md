## 0. 前置确认

- [x] 0.1 确认本 change 只做调试播放入口，不改变 Move / Push 业务语义。
- [x] 0.2 确认 BootStrap 是热更壳场景，普通 Play 应自动加载测试场景。
- [x] 0.3 确认不新增 EventBus、Motion 层、Commit 旁路或 Presentation proxy。

## 1. BootStrap 与 Debug Runtime

- [x] 1.1 新增 `BootstrapSceneLoader`。
- [x] 1.2 新增 `MovePushDebugScenario`。
- [x] 1.3 新增 `MovePushDebugPlaytestConsole`。
- [x] 1.4 Debug setup 创建 actor / box / blocker 最小测试事实。
- [x] 1.5 `Move Right` 只创建标准 `BehaviorRequest(Move)` 和 `MoveDirection`。
- [x] 1.6 `Full Tick` 只创建 `TickDriverRequest`。
- [x] 1.7 Debug 面板按“选择场景 -> 下一步 -> 执行动作 -> 验收状态”展示用户可理解的测试向导。
- [x] 1.8 Debug 面板的验收摘要只读 ECS 状态，不创建 Presentation entity、不写移动结果。

## 2. Editor 一键配置

- [x] 2.1 新增菜单 `DG Entity/Debug/Setup Move Push Playtest`。
- [x] 2.2 菜单创建或修复 `BootStrap`。
- [x] 2.3 菜单创建或修复 `MovePushDebug`。
- [x] 2.4 菜单创建最小 node prefab / material。
- [x] 2.5 菜单在 `MovePushDebugPresentationSubScene` 中配置 `PresentationPrefabCatalogAuthoring`，通过现有 Baker / Presentation materialization 可视化 node。
- [x] 2.6 菜单配置 Build Settings。

## 3. EditMode 测试

- [x] 3.1 新增 `MovePushDebugPlaytestTests`。
- [x] 3.2 测试 setup 写入最小 Grid / Body / pushable 数据。
- [x] 3.3 测试 Move Right 不直接移动。
- [x] 3.4 测试 Full Tick 只创建 `TickDriverRequest`。
- [x] 3.5 测试 helper 不创建 Presentation entity 或写 Presentation state。
- [x] 3.6 测试菜单把 catalog 配置到 SubScene，避免普通场景 catalog 摆设或表现旁路。
- [x] 3.7 测试 playtest inspection 能识别推箱子流程的下一步、PushRequest、box 延迟移动和只读边界。
- [x] 3.8 测试 playtest inspection 能识别 blocked 流程和 actor 不移动。

## 4. 文档

- [x] 4.1 更新 Runtime Debug Path。
- [x] 4.2 更新 Presentation Path。
- [x] 4.3 更新 Move / Push Path。
- [x] 4.4 递归检查 Path 双向依赖。

## 5. 验证

- [x] 5.1 运行 `MovePushDebugPlaytestTests`。
- [x] 5.2 运行 `BehaviorMovePushTests`。
- [x] 5.3 运行 `RuntimeDebugConsoleTests`。
- [x] 5.4 运行 `BehaviorPresentationEmissionTests`。
- [x] 5.5 运行 `BehaviorCommitTests`。
- [x] 5.6 运行全量 Unity EditMode 测试。
- [x] 5.7 运行 Path dependency checker。
- [x] 5.8 运行 `openspec validate add-move-push-debug-play-entry --strict --no-interactive`。
- [x] 5.9 运行 `openspec validate --all --strict --no-interactive`。

## 6. 手动端到端验证

- [x] 6.1 运行菜单并确认打开 BootStrap。
- [x] 6.2 Play BootStrap，确认自动进入 MovePushDebug。
- [x] 6.3 Setup Push Box 后推进 presentation tick，确认 `PresentationPrefabCatalog`、`BehaviorPresentationNodeView`、`PresentationNodeState` 均由现有 Presentation 链路出现。
- [x] 6.4 Push Box 场景点击 Move Right / Full Tick，确认下游 PushRequest 创建。
- [x] 6.5 再点击 Full Tick，确认 box 移动。
- [x] 6.6 Blocked 场景点击 Move Right / Full Tick，确认 blocked 且不移动。

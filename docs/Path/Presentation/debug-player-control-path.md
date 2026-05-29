# Debug PlayerControl 路径

## 目的

Debug PlayerControl 是 Editor / Development Build only 的最小玩家式输入桥。它让 `MovePushDebug` 里通过 Runtime World Editor 放置的 Actor 可以用方向键或 WASD 启动配置行为 `尝试移动`。输入诊断日志默认关闭，避免 PlayMode 中无 ECS world、无输入或 pending 链路检查时持续刷 Unity Console；需要排查键盘输入时才显式打开 `LogInputDiagnostics`。`MovePushDebugPlayerControl.DebugEnabled` 是本地调试开关；关闭后不读取输入、不扫描 `PlayerControllerBodySource`，也不创建 behavior start 或 Full Tick request。

它解决：

```text
方向键 / WASD 到移动方向的映射
在没有正式 tile / GE / MovementPermission 前控制一个或多个被标记的调试 Actor
创建 BehaviorStartRequest(尝试移动) + 运行时 MoveDirection
可选在创建 behavior start 后自动创建 Full Tick 的 TickDriverRequest
可选在 Move / Push 请求仍 pending 时，按配置节拍继续创建 Full Tick 的 TickDriverRequest
通过多个 PlayerControllerBodySource 标记可响应 WASD 的 Actor；ControlledStableId 仅作为可选过滤条件
```

它不解决：

```text
不实现正式 Player 系统
不实现正式 tile authoring / baker
不实现 GE
不实现 MovementPermission
不实现按住重复、动画或相机跟随
不直接写 GridPosition / SimulationTick / TickPipelineEvent
不绕过 TickPipeline / Resolver / Plan Arbitration / Commit
```

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlayerControl.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Components/DebugPlayerInputComponents.cs
Client/DG_ECS_Client/Assets/Game/Editor/MovePushDebugPlaytestSetup.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlayerControlTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Debug PlayerControl、runtime debug MonoBehaviour 和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Debug PlayerControl 位于 `Runtime/AOT/Presentation/Debug/MonoBehaviours`，`PlayerControllerBodySource` 位于 `Runtime/AOT/Presentation/Debug/Components`，共同遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：Debug PlayerControl 遵守 Runtime Debug Utility 的 tick primitive 边界，不直接写 tick facts。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Debug PlayerControl 读取 Runtime World Editor 创建 / 更新的 `PlayerControllerBodySource`，并复用 `RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest / CreateFullTickRequest`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Debug PlayerControl 只启动 `BehaviorStartRequest(尝试移动)` 并携带运行时 `MoveDirection`，Move / Push 结果仍由业务链路产生。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：`AutoFullTickAfterMove` 和 pending Move / Push 链路 Full Tick runner 只创建 `TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)`，不直接写 `SimulationTick` 或 `TickPipelineEvent`。

## 被谁依赖

- 无

## 当前流程

```text
Update
-> 若 MovePushDebugPlayerControl.DebugEnabled == false，直接返回
-> 读取方向键 / WASD 的 GetKeyDown
-> MovePushDebugPlayerControlUtility.TryResolveDirection
-> MovePushDebugPlayerControlUtility.CollectControlledActors
-> 读取所有可用 PlayerControllerBodySource.SourceEntity
-> 为每个可用 Actor 调用 RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest
-> 可选 RuntimeWorldEditorUtility.CreateFullTickRequest
-> 若 AutoRunPendingMovePushFullTicks 开启，则启动 pending Move / Push 链路 runner
-> 后续无方向输入的 Update 到达 PendingMovePushFullTickIntervalSeconds 节拍时检查 pending Move / Push request
-> pending 时再创建 Full Tick 的 TickDriverRequest，并安排下一次节拍
-> 没有未终结 Move / Push request 时停止链路 runner；不使用固定次数作为停止条件
-> 新 Full Tick 仍由 TickPipeline / Resolver / Movement / Plan / Commit 消费，PlayerControl 不直接写 GridPosition
-> 无可用 ECS world 时只更新 LastResult，不写 Console 日志
```

```text
旧 Actor fixture 修复
-> Runtime World Editor 选中 Actor 后点击 Set Player
-> 若 Actor 缺少 BodyMemberOwner<RigidBodyScopeTag>，RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource 先经 Relation Protocol 声明 RigidBody source，并补最小 debug rigid body membership
-> Debug PlayerControl 随后仍只读取 PlayerControllerBodySource.SourceEntity 列表
-> 不把 PlayerControllerBodySource 当成 BodySourceTag<RigidBodyScopeTag>
```

`PlayerControllerBodySource` 是 Presentation debug input 组件，只在 Editor / Development Build 调试入口中用于选择输入控制的 Actor。它不属于 Domain Relation，也不创建 Body source authority。

```text
受控 Actor 收集
-> 没有可用 PlayerControllerBodySource 时，不创建 behavior start
-> ControlledStableId != 0 时，只接受 SourceEntity 的 StableEntityId 匹配的 Actor
-> ControlledStableId == 0 时，所有可用 Actor source 都会响应同一次方向输入
-> 同一个 Actor 重复标记时只产生一次 behavior start
-> 一次输入可以产生多个 behavior start，但 AutoFullTickAfterMove 只创建一个 Full Tick 的 TickDriverRequest
-> PushBox / Wall 不会被当作受控 Actor
```

## 测试清单

```text
MovePushDebugPlayerControlTests
Diagnostics_AreDisabledByDefault
DebugSwitch_IsEnabledByDefault
MovePushDebugPlaytestTests.SetupMenu_ConfiguresPresentationCatalogThroughSubScene
RuntimeWorldEditorTests
BehaviorMovePushTests
```

## 手动端到端验证

```text
1. 运行 `DG Entity/Debug/Setup Move Push Playtest`。
2. Play `BootStrap` 进入 `MovePushDebug`。
3. 确认 `MovePushDebugConsole` 上有 `MovePushDebugPlayerControl`，`DebugEnabled`、`AutoFullTickAfterMove`、`AutoRunPendingMovePushFullTicks` 打开，`PendingMovePushFullTickIntervalSeconds = 0.5`。
4. 关闭 `MovePushDebugPlayerControl.DebugEnabled`，按 WASD / 方向键，确认不会创建 `BehaviorStartRequest`、`BehaviorRequest` 或 `TickDriverRequest`；重新开启后继续验证。
5. 用 Runtime World Editor 放置 `Actor(0,0)`，再放置 `Actor(0,2)`。
6. 分别选中两个 Actor 点 `Set Player`；重复点同一个 Actor 时不应新增重复 source，点第二个 Actor 时不应覆盖第一个 source。
7. 按 `D` 或右方向键，确认日志显示 `behaviorStartRequestCount=2`，两个 Actor 各自启动一个 `尝试移动` 行为；AutoFullTickAfterMove 只创建一个 Full Tick 的 TickDriverRequest。
8. 空格验证时，等 Full Tick 跑完后确认两个 Actor 都按标准 Commit 移动一格。
9. 放置 `PushBox` 在其中一个 Actor 前方，再按 `D`，确认 Full Tick 后该 Actor 的 MoveRequest terminal 为 `PushRequestCreated`，并出现 PushRequest；另一个 Actor 仍按自己的配置行为发出的 MoveRequest 走标准链路。
10. 等待约 0.5 秒，确认 pending Move / Push 链路 runner 自动创建下一次 Full Tick，PushBox 移动；Actor 按当前 v1 语义不做 PushBackfill。
11. 如果仍有未终结 Move / Push 请求，确认 runner 继续按约 0.5 秒节拍创建 Full Tick；没有 pending 请求后停止继续创建。
12. 用 `Wall` 替代 PushBox，确认对应 MoveRequest blocked。
13. 删除或失效所有 PlayerControllerBodySource 后按方向键，确认不创建 behavior start 或 Move request。
14. 全程确认没有 GE、没有正式 tile、没有绕过 TickPipeline / Plan Arbitration / Commit。
```

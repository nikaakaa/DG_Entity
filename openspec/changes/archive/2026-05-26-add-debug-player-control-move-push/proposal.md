# Change: 添加 Move / Push Debug PlayerControl

## Why
现在 Move / Push 可以通过 Runtime World Editor 的按钮验证，但用户想要一个更接近玩家操作的最小调试入口：按方向键或 WASD 就能让一个 Actor 发起 Move，并用现有 Full Tick 跑完整业务链路。

## What Changes
- 新增 Editor / Development Build only 的 `MovePushDebugPlayerControl` MonoBehaviour。
- `MovePushDebugPlayerControl` 挂在场景调试对象上后，按方向键或 WASD 会针对一个受控 Actor 创建标准 `BehaviorRequest(Move)` + `MoveDirection`。
- 控制器可配置为自动在成功提交 Move request 后创建一次 `TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)`。
- 控制器只复用 Runtime World Editor / Runtime Debug Utility 的已批准 helper，不直接写 `GridPosition`、`SimulationTick`、`TickPipelineEvent`、Presentation entity 或正式 tile 事实。
- Setup 菜单在 `MovePushDebug` 场景里确保调试对象同时带有 Runtime World Editor 和 Debug PlayerControl。

## Impact
- Affected specs:
  - `runtime-debug-console`
  - `runtime-world-editor`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlayerControl.cs`
  - `Client/DG_ECS_Client/Assets/Game/Editor/MovePushDebugPlaytestSetup.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlayerControlTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs`
  - 相关 Path 文档

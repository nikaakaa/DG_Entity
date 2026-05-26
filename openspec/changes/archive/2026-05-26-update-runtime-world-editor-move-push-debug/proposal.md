# Change: Runtime World Editor 补齐 Move/Push 最小调试能力

## Why
当前 Runtime World Editor 主要用于摆放旧 debug fixture，Move / Push 的手动验证仍依赖旧场景 UI 和专用 helper。现在需要把调试入口收敛到 Runtime World Editor，让它能直接验证标准 `BehaviorRequest(Move)`、ready tick PushRequest 和 TickPipeline 全链路，同时删除旧 UI 分叉路径。

## What Changes
- Runtime World Editor palette 收敛为 `Actor`、`PushBox`、`Wall`，旧 `Ball` 布局加载时按 `PushBox` 处理。
- `Actor`、`PushBox`、`Wall` 创建最小 Move / Push 可测事实：grid facts、stable id、debug fixture tag、runtime editor metadata、rigid body membership；`PushBox` 额外有 `PushableTag`。
- Runtime World Editor 增加选中 Actor 后的 `Move Right/Left/Up/Down`，只创建标准 `BehaviorRequest(Move)` 和 `MoveDirection`。
- Runtime World Editor 增加 `Full Tick`、`Presentation Tick`、`Cleanup Tick`，只创建 `TickDriverRequest`。
- Runtime World Editor 增加 Move / Push request 状态只读检查。
- 旧 `RuntimeDebugImGuiConsole`、`RuntimeDebugImGuiConsoleAuthoring`、`MovePushDebugPlaytestConsole` 场景 UI 路径删除，仍需复用的 tick / spawn / destroy / inspect helper 迁到纯静态 debug utility。
- `MovePushDebugScenario` 和旧 playtest inspection 的可复用逻辑迁入 Runtime World Editor utility 后删除旧 helper。
- 更新 Runtime World Editor、Move / Push、Runtime Debug Console 相关 Path 文档和依赖链。

## Impact
- Affected specs: `runtime-world-editor`, `runtime-debug-console`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeDebugImGuiConsole.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlaytestConsole.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugScenario.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlaytestInspection.cs`
  - `Client/DG_ECS_Client/Assets/Game/Editor/MovePushDebugPlaytestSetup.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*`

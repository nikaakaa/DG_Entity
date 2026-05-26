# Change: 用 PlayerControllerBodySource 驱动 Move / Push 调试输入

## Why
当前 `MovePushDebugPlayerControl` 通过 `ControlledStableId` 或第一个可移动 Actor 来决定谁响应 WASD，这仍然把“玩家控制谁”的选择写在调试控制器里。现在需要一个更贴近 Ability 语义的最小切片：由 Ability 组件里的 `PlayerControllerBodySource` 指向被控制的 tile / body / 组合体成员，调试输入只读取该 source 并创建标准 Move request。

## What Changes
- 在 `Domain/Ability/Components/AbilityComponents.cs` 中新增最小 `PlayerControllerBodySource` 数据组件，记录被玩家输入控制的 source entity。
- 更新 Debug PlayerControl：WASD / 方向键不再默认扫描第一个 Actor，而是查找可用 `PlayerControllerBodySource`，解析其 `SourceEntity` 到可创建 Move request 的 target。
- `PlayerControllerBodySource` 只表达“该能力/输入桥从哪个 body source 取控制对象”，不直接写 movement result，不写 `GridPosition`，不声明正式 Ability 生命周期。
- 保留现有 Move / Push 管线：输入桥只创建 `BehaviorRequest(Move)` + `MoveDirection`，Push 仍由 Movement Aggregator / MovePush handler 产生。
- 保持 Runtime World Editor 作为调试布局入口：创建 Actor / PushBox / Wall 时可支持给调试控制源指向某个 Actor，但不把玩家控制变成 Domain Relation Body membership 事实。

## Impact
- Affected specs:
  - `runtime-debug-console`
  - `runtime-world-editor`
  - `behavior-move-push`
  - `relation-body`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Ability/Components/AbilityComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlayerControl.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs`
  - `Client/DG_ECS_Client/Assets/Game/Editor/MovePushDebugPlaytestSetup.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlayerControlTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs`
- Affected docs:
  - `docs/Path/Presentation/debug-player-control-path.md`
  - `docs/Path/Presentation/runtime-world-editor-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`
  - `docs/Path/Domain/Relation/body-path.md`

# Change: 将当前 Move 入口迁移到行为定义启动

## Why

当前 `尝试移动` 行为已经可以从 Excel / Luban 静态配置生成 `BehaviorDefinition`，但真实调试 / 玩家 Move 入口仍直接创建 `BehaviorRequest(Move)`。这会让“配置行为路径”和“旧硬编码入口路径”并存，无法完成从硬编码 Move 到行为驱动 Move 的迁移。

迁移前还必须先补齐等价性：旧入口创建的 Move request 带有 `Target = actor`、`MoveDirection` 和 `Priority = 1`，而当前 VM 配置路径只发 request envelope，`Target = Entity.Null`，也没有方向输入。

## What Changes

- 先补齐配置行为发出的 Move request 与旧硬编码 Move request 的等价性。
- 让行为启动请求携带本次运行时移动输入，VM 在 `WaitRequest(移动请求)` 时把输入转交给生成的 Move request。
- 将 `尝试移动` 配置中 Move step 的 priority 调整为旧入口等价值。
- 将 Runtime World Editor / Debug PlayerControl 的真实 Move 入口从直接创建 `BehaviorRequest(Move)` 改为创建 `BehaviorStartRequest(尝试移动)`。
- 将 Runtime World Editor / Debug PlayerControl 的 Move 命令入口绑定改为读取 Excel / Luban 生成的 command binding catalog；入口只保留稳定 command id，不再硬连 `尝试移动` definition id 或 `移动请求` request id。
- 迁移完成后，真实调试 / 玩家 Move 入口不得保留直接创建 Move request 的并行路径。
- 保持 Move / Push declaration、resolver、Movement Reducer、Plan Arbitration、Commit、Result Lifecycle 这些聚合点不变。

## Impact

- Affected specs:
  - `behavior-program-runtime`
  - `behavior-move-push`
  - `runtime-world-editor`
- Depends on active changes:
  - `add-behavior-program-static-config-tables`
- Affected config after approval:
  - `Config/Luban/Datas/BehaviorProgramStep.xlsx`
  - `Config/Luban/Generated/Data/behavior_program_steps.json`
  - `Config/Luban/Generated/Data/behavior_command_bindings.json`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/BehaviorGeneratedDefinitionCatalog.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/BehaviorGeneratedCommandBindingCatalog.cs`
- Affected code after approval:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Control/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlayerControl.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*`
- Affected docs after approval:
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`
  - `docs/Path/Presentation/runtime-world-editor-path.md`

## Approval Notes

本 change 不新增行为管线、不新增 Move 执行管线、不把方向写入配置表。配置仍只表达“尝试移动”的控制流；actor、target、direction、tick、result 等都是运行时数据。

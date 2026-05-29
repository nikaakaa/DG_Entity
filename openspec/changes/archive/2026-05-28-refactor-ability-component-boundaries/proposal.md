# Change: Refactor Ability Component Boundaries

## Why

`Domain/Ability/Components/AbilityComponents.cs` 当前混放了移动输入、旧 push 兼容 tag、推力参数、绳子预留 tag、朝向事实和 debug 玩家控制 source。它已经不是清晰的 Ability 层，也容易让后续组合体移动、旋转、绳子链接继续从一个旧杂物箱取语义，形成隐性分裂路径。

需要把这些组件按现有 pipeline 归属整理到消费方附近：Move / Push 输入归 MovePush request，movement 旧兼容事实归 Movement semantics，debug 控制 source 归 Presentation debug input，未来 rope / facing / push 参数只做明确预留或迁移，不在旧 Ability 文件中继续扩张。

## What Changes

- 拆除 `Domain/Ability/Components/AbilityComponents.cs` 作为长期公共玩法组件容器的角色。
- 将 `GridDirection` / `MoveDirection` 收敛到 MovePush request 输入边界，仍只用于标准 `BehaviorRequest(Move)`。
- 将 legacy `PushableTag` 收敛为 Movement semantic compatibility fact，长期语义仍优先通过 `Movement.Pushable` GE tag / `MovementCapabilityQuery` 表达。
- 将 `PlayerControllerBodySource` 收敛到 debug player input 边界，明确它不是 Relation Body source、不是正式 Ability runtime。
- 将 `PushWeight` / `PushPower` / `RopeableTag` / `Facing` 从旧 Ability 公共文件中移出或删除未使用状态，并为未来 push 参数、rope relation、rotation/facing 模块保留独立 OpenSpec 入口。
- 更新 runtime folder layout、Move / Push、Runtime World Editor 的 spec 与 Path 文档，保证旧 tag 分类和新 GameplayTag catalog 不再冲突。

## Impact

- Affected specs:
  - `runtime-folder-layout`
  - `behavior-move-push`
  - `runtime-world-editor`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Ability/Components/AbilityComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/**`
  - EditMode tests under `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
  - Path docs under `docs/Path/Build`、`docs/Path/Service/Behavior`、`docs/Path/Presentation`

## Out Of Scope

- 不实现完整 GA / Ability runtime。
- 不实现组合体旋转、rope relation、rope movement constraint 或 push weight 求解。
- 不移除 `PushableTag` 的兼容读取；只把它的归属从旧 Ability 公共文件收敛到 Movement semantic boundary。
- 不改变 Move / Push 行为结果、ready-tick push 语义、Commit 权威写入或 Runtime World Editor 的调试入口语义。

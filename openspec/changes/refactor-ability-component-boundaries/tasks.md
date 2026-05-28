## 1. OpenSpec

- [x] 1.1 阅读 `openspec/project.md`、相关 specs、相关 Path 文档，确认 AbilityComponents 当前混放内容和消费方。
- [x] 1.2 创建 change `refactor-ability-component-boundaries`。
- [x] 1.3 编写 `proposal.md`，明确旧 Ability 公共文件拆箱目标和不实现完整 GA。
- [x] 1.4 编写 `design.md`，记录 MoveDirection、PushableTag、PlayerControllerBodySource、future-only fields 的归属策略。
- [x] 1.5 编写 `runtime-folder-layout`、`behavior-move-push`、`runtime-world-editor` spec deltas。
- [x] 1.6 运行 `openspec validate refactor-ability-component-boundaries --strict --no-interactive`。
- [x] 1.7 等用户批准后再进入实现。

## 2. MovePush Request 输入归属

- [x] 2.1 新增或选择 MovePush request input 组件文件，承载 `GridDirection` 与 `MoveDirection`。
- [x] 2.2 从旧 `Domain/Ability/Components/AbilityComponents.cs` 移出 `GridDirection`。
- [x] 2.3 从旧 `Domain/Ability/Components/AbilityComponents.cs` 移出 `MoveDirection`。
- [x] 2.4 更新 MovePush declaration、Runtime World Editor、Debug PlayerControl 和测试引用。
- [x] 2.5 确认 `MoveDirection` 仍只作为 `BehaviorRequest(Move)` 的 typed input，不进入 Request/Core。

## 3. Movement Semantic 兼容事实归属

- [x] 3.1 新增或选择 Movement semantics compatibility 组件文件，承载 legacy `PushableTag`。
- [x] 3.2 从旧 `Domain/Ability/Components/AbilityComponents.cs` 移出 `PushableTag`。
- [x] 3.3 确认 `MovementCapabilityQuery` 是唯一读取 `PushableTag` 的 movement 业务入口。
- [x] 3.4 确认 MovePush solve / handler 不直接散落读取 `PushableTag`。
- [x] 3.5 确认 Runtime World Editor 仍可给 PushBox 写 legacy `PushableTag`，但文档标注为迁移兼容。

## 4. Debug Player Input 归属

- [x] 4.1 新增或选择 Presentation debug input 组件文件，承载 `PlayerControllerBodySource`。
- [x] 4.2 从旧 `Domain/Ability/Components/AbilityComponents.cs` 移出 `PlayerControllerBodySource`。
- [x] 4.3 更新 Runtime World Editor、Debug PlayerControl 和测试引用。
- [x] 4.4 确认 `PlayerControllerBodySource` 仍不创建 `BodySourceTag<TScope>`、不创建 BodyMember、不写 GridPosition。

## 5. Future-only Ability 残留处理

- [x] 5.1 用 `rg` 确认 `PushWeight` / `PushPower` / `RopeableTag` / `Facing` / `FacingDirection` 是否有运行时消费者。
- [x] 5.2 若无正式消费者，删除这些旧定义或移入明确 future owner 文档范围，不保留旧 Ability 公共文件。
- [x] 5.3 若发现消费者，停止并补充对应 owner 的 OpenSpec 或向用户确认，避免未批准的分裂路径。
- [x] 5.4 确认本 change 不实现 rope relation、rotation / facing authority、push weight 求解或 GE modifier channel。

## 6. Tests

- [x] 6.1 更新 `BehaviorMovePushTests`，确认 MoveDirection 迁移后 Move / Push request 仍走标准管线。
- [x] 6.2 更新 `RuntimeWorldEditorTests`，确认 PushBox legacy pushable 与 Move selected request 行为不变。
- [x] 6.3 更新 `MovePushDebugPlaytestTests`，确认手动 debug fixture 和 request inspection 行为不变。
- [x] 6.4 更新 `MovePushDebugPlayerControlTests`，确认 PlayerControllerBodySource 迁移后键盘输入仍只创建标准 Move request。
- [x] 6.5 新增或更新边界测试，确认 `Domain/Ability` 不再作为混合 tag / input 容器。

## 7. Documentation

- [x] 7.1 更新 `docs/Path/Build/runtime-folder-layout-path.md`，记录旧 AbilityComponents 拆箱后的目录归属。
- [x] 7.2 更新 `docs/Path/Service/Behavior/move-push-business-path.md`，记录 MoveDirection 与 legacy PushableTag 的新归属。
- [x] 7.3 更新 `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`，记录 Movement semantic compatibility fact 只由 query 读取。
- [x] 7.4 更新 `docs/Path/Presentation/runtime-world-editor-path.md` 与 `debug-player-control-path.md`，记录 PlayerControllerBodySource 的 debug input 归属。
- [x] 7.5 递归检查 `docs/Path/Domain/Relation/body-path.md` 等依赖 `PlayerControllerBodySource` 的文档，保证双向依赖一致。
- [x] 7.6 运行 Path 双向依赖检查。

## 8. Validation

- [x] 8.1 运行 `openspec validate refactor-ability-component-boundaries --strict --no-interactive`。
- [x] 8.2 运行相关 EditMode 测试：`BehaviorMovePushTests`、`RuntimeWorldEditorTests`、`MovePushDebugPlaytestTests`、`MovePushDebugPlayerControlTests`、`RuntimeFolderLayout` 相关测试。
- [x] 8.3 如果 Unity 测试无法运行，记录原因和用户可执行的测试命令。
- [x] 8.4 手动验证：Runtime World Editor 放 Actor / PushBox / Wall，确认 PushBox 仍可被推动，Actor 移动仍只创建标准 Move request。
- [x] 8.5 手动验证：Debug PlayerControl 读取 PlayerControllerBodySource 后创建 Move request，不写 GridPosition，不直接创建 PushRequest。
- [x] 8.6 完成后只 stage 本 change 相关文件。
- [x] 8.7 完成后创建 git commit。

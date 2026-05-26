## 1. 前置确认
- [x] 1.1 确认本 change 只做最小 PlayerControllerBodySource 输入桥，不实现正式 Ability / GE / Attribute 系统。
- [x] 1.2 确认 `PlayerControllerBodySource` 放在 `Domain/Ability/Components/AbilityComponents.cs`。
- [x] 1.3 确认 `PlayerControllerBodySource` 不是 `BodySourceTag<RigidBodyScopeTag>`，不改变 Relation Body membership。
- [x] 1.4 确认 Debug PlayerControl 只创建标准 Move request 和可选 Full Tick request。
- [x] 1.5 确认不新增 EventBus、InputSystem package、Motion 层、Move / Push 旁路或 Commit 旁路。

## 2. 数据契约
- [x] 2.1 在 `AbilityComponents.cs` 新增 `PlayerControllerBodySource`。
- [x] 2.2 `PlayerControllerBodySource` 至少包含 `Entity SourceEntity`。
- [x] 2.3 保持 `PlayerControllerBodySource` 为普通 ECS 数据组件，不写系统逻辑。
- [x] 2.4 不新增正式 `AbilityRuntime`、`AbilityState`、cost、cooldown 或 GE 数据。

## 3. Debug PlayerControl 输入桥
- [x] 3.1 更新 `MovePushDebugPlayerControlUtility.TryFindControlledActor` 或等价 helper，使主路径读取 `PlayerControllerBodySource`。
- [x] 3.2 当 `SourceEntity` 是可创建 Move request 的 tile / member 时，使用该 entity 创建 Move request。
- [x] 3.3 当 `SourceEntity` 不可用、缺少 `GridPosition`、缺少 rigid body owner 或已 PendingDestroy 时，不创建 Move request。
- [x] 3.4 多个 `PlayerControllerBodySource` 同时存在时，使用确定性顺序选择一个 source。
- [x] 3.5 WASD / 方向键仍映射到 `MoveDirection`。
- [x] 3.6 自动 tick 仍只创建 `TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)`。
- [x] 3.7 Debug PlayerControl 不直接写 `GridPosition`。
- [x] 3.8 Debug PlayerControl 不写 `SimulationTick` 或 `TickPipelineEvent`。
- [x] 3.9 Debug PlayerControl 不创建 `PushRequest`，Push 仍由 Move / Push 管线产生。

## 4. Runtime World Editor / Setup
- [x] 4.1 为 Runtime World Editor 或 setup 菜单补最小能力控制源创建 / 指向逻辑。
- [x] 4.2 创建 Actor 调试场景时，确保存在一个 `PlayerControllerBodySource` 指向可移动 Actor。
- [x] 4.3 如果用户切换选择或重建场景，控制源应能更新到当前 Actor 或保持确定性默认 Actor。
- [x] 4.4 不让 Runtime World Editor 把 `PlayerControllerBodySource` 当成 Relation Body source。
- [x] 4.5 `Set Player` 可以修复旧 Runtime World Editor Actor fixture 缺失的最小 `BodyMemberOwner<RigidBodyScopeTag>`，但不写 `BodySourceTag<RigidBodyScopeTag>`。

## 5. EditMode 自动测试
- [x] 5.1 测试 `PlayerControllerBodySource` 可以指向 Actor 并让 PlayerControl 创建标准 Move request。
- [x] 5.2 测试没有 `PlayerControllerBodySource` 时 PlayerControl 不创建 Move request。
- [x] 5.3 测试 `PlayerControllerBodySource.SourceEntity` 指向 PushBox / Wall 等不可移动目标时不创建 Move request。
- [x] 5.4 测试 `SourceEntity` 不可用或 PendingDestroy 时不创建 Move request。
- [x] 5.5 测试多个 source 时选择结果确定。
- [x] 5.6 测试 Move request 仍包含 `BehaviorRequest(Move)` 和 `MoveDirection`。
- [x] 5.7 测试 PlayerControl 不直接改变 controlled entity 的 `GridPosition`。
- [x] 5.8 测试开启自动 tick 时只额外创建 Full Tick `TickDriverRequest`。
- [x] 5.9 测试 PlayerControl 不创建 `BehaviorRequest(Push)`。
- [x] 5.10 更新 setup / playtest 测试，确认 debug scene 有 `PlayerControllerBodySource` 控制源。
- [x] 5.11 测试已选中 Actor 但 `body=none` 时，`Set Player` 路径会修复 debug Actor 并恢复 Move request 创建条件。
- [x] 5.12 测试 PushBox / Wall 等非 Actor 不能被 `Set Player` 当成玩家控制源。

## 6. 文档
- [x] 6.1 更新 `docs/Path/Presentation/debug-player-control-path.md`，说明输入选择来自 `PlayerControllerBodySource`。
- [x] 6.2 更新 `docs/Path/Presentation/runtime-world-editor-path.md`，说明 Runtime World Editor 如何创建 / 指向调试控制源。
- [x] 6.3 更新 `docs/Path/Service/Behavior/move-push-business-path.md`，说明玩家输入只进入标准 Move request。
- [x] 6.4 更新 `docs/Path/Domain/Relation/body-path.md`，强调 `PlayerControllerBodySource` 不等于 `BodySourceTag<TScope>`。
- [x] 6.5 递归检查并更新受影响 Path 双向依赖。
- [x] 6.6 运行 Path dependency checker 并修复错误。

## 7. 验证
- [x] 7.1 运行 `MovePushDebugPlayerControlTests`。
- [x] 7.2 运行 `MovePushDebugPlaytestTests`。
- [x] 7.3 运行 `RuntimeWorldEditorTests`。
- [x] 7.4 运行 `BehaviorMovePushTests`。
- [x] 7.5 运行 `openspec validate update-debug-player-control-body-source --strict --no-interactive`。
- [x] 7.6 运行 `openspec validate --all --strict --no-interactive`。
- [x] 7.7 告知用户手动验证 `MovePushDebug` 中带 `PlayerControllerBodySource` 的 Actor 可以用 WASD 移动。
- [x] 7.8 告知用户手动验证 Actor 前方 PushBox 时仍由现有 Move / Push 管线创建 downstream PushRequest。
- [x] 7.9 告知用户手动验证删除或失效控制源后 WASD 不创建 Move request。
- [x] 7.10 告知用户手动验证旧场景里选中 `body=none` 的 Actor 后先点 `Set Player`，再确认 Move 按钮恢复可用。

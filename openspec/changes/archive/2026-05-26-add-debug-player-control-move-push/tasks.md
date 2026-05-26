## 1. OpenSpec
- [x] 1.1 创建 `add-debug-player-control-move-push` change。
- [x] 1.2 写 proposal，说明它是 Debug PlayerControl 输入桥，不是正式 tile / GE / MovementPermission。
- [x] 1.3 写 design，明确输入、受控 Actor 选择、自动 Full Tick 和边界。
- [x] 1.4 写 `runtime-debug-console` delta。
- [x] 1.5 写 `runtime-world-editor` delta。
- [x] 1.6 运行 `openspec validate add-debug-player-control-move-push --strict --no-interactive`。

## 2. EditMode Tests
- [x] 2.1 新增 `MovePushDebugPlayerControlTests`。
- [x] 2.2 测试右方向 / D 映射为 `RuntimeWorldEditorDirection.Right`。
- [x] 2.3 测试左方向 / A 映射为 `RuntimeWorldEditorDirection.Left`。
- [x] 2.4 测试上方向 / W 映射为 `RuntimeWorldEditorDirection.Up`。
- [x] 2.5 测试下方向 / S 映射为 `RuntimeWorldEditorDirection.Down`。
- [x] 2.6 测试找不到 Actor 时不创建 request。
- [x] 2.7 测试找到 Actor 后只创建标准 `BehaviorRequest(Move)` + `MoveDirection`，不直接移动 Actor。
- [x] 2.8 测试关闭自动 tick 时不创建 `TickDriverRequest`。
- [x] 2.9 测试开启自动 tick 时只额外创建 Full Tick `TickDriverRequest`。
- [x] 2.10 测试候选 PushBox / Wall 不会被当作受控 Actor。
- [x] 2.11 更新 setup 菜单测试，确认场景调试对象带有 PlayerControl。

## 3. Implementation
- [x] 3.1 新增 `MovePushDebugPlayerControl` MonoBehaviour。
- [x] 3.2 新增可测试的方向解析 helper。
- [x] 3.3 新增可测试的受控 Actor 查找 helper。
- [x] 3.4 新增可测试的 `TryMove` helper。
- [x] 3.5 `Update` 中读取方向键 / WASD。
- [x] 3.6 `Update` 中按方向创建 Move request。
- [x] 3.7 `AutoFullTickAfterMove` 开启时创建 Full Tick request。
- [x] 3.8 保证 PlayerControl 不直接写 `GridPosition`、`SimulationTick` 或 `TickPipelineEvent`。
- [x] 3.9 更新 `MovePushDebugPlaytestSetup`，确保调试对象挂 `MovePushDebugPlayerControl`。

## 4. Documentation
- [x] 4.1 更新 Runtime Debug Utility Path。
- [x] 4.2 更新 Runtime World Editor Path。
- [x] 4.3 更新 Move / Push Path 手动验证步骤。
- [x] 4.4 更新 Simulation Tick Path 的输入驱动说明。
- [x] 4.5 递归检查并更新 Path 双向依赖。
- [x] 4.6 运行 Path dependency checker。

## 5. Validation
- [x] 5.1 运行 `MovePushDebugPlayerControlTests`。
- [x] 5.2 运行 `MovePushDebugPlaytestTests`。
- [x] 5.3 运行 `RuntimeWorldEditorTests`。
- [x] 5.4 运行 `BehaviorMovePushTests`。
- [x] 5.5 运行 `openspec validate add-debug-player-control-move-push --strict --no-interactive`。
- [x] 5.6 运行 `openspec validate --all --strict --no-interactive`。
- [x] 5.7 告知用户手动端到端验证步骤。

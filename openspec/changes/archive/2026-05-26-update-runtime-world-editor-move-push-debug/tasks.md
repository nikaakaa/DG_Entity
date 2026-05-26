## 1. OpenSpec
- [x] 1.1 创建 `update-runtime-world-editor-move-push-debug` change。
- [x] 1.2 写 proposal，说明 Runtime World Editor 收敛为 Move / Push 最小调试入口。
- [x] 1.3 写 design，明确不做 GE、正式 tile、MovementPermission、PushBackfill。
- [x] 1.4 写 `runtime-world-editor` delta。
- [x] 1.5 写 `runtime-debug-console` delta。
- [x] 1.6 运行 `openspec validate update-runtime-world-editor-move-push-debug --strict --no-interactive`。

## 2. Runtime Debug Utility
- [x] 2.1 新增纯静态 debug utility，迁移 tick request helper。
- [x] 2.2 迁移 debug spawn request helper。
- [x] 2.3 迁移 debug destroy request helper。
- [x] 2.4 迁移只读 entity inspection helper。
- [x] 2.5 更新 debug utility EditMode 测试。

## 3. Runtime World Editor Palette
- [x] 3.1 将 palette UI 收敛为 `Actor`、`PushBox`、`Wall`。
- [x] 3.2 保留旧 `Ball` 布局兼容并按 `PushBox` 创建。
- [x] 3.3 创建 `Actor` 时写入 grid facts、stable id、debug fixture tag、metadata、rigid body membership。
- [x] 3.4 创建 `PushBox` 时写入 Actor 基础事实并额外写 `PushableTag`。
- [x] 3.5 创建 `Wall` 时写入 Actor 基础事实但不写 `PushableTag`。
- [x] 3.6 更新 copy / move / save / load / ghost 逻辑，使新 kind 正常工作。

## 4. Runtime World Editor Behavior Controls
- [x] 4.1 增加 `Move Right`。
- [x] 4.2 增加 `Move Left`。
- [x] 4.3 增加 `Move Up`。
- [x] 4.4 增加 `Move Down`。
- [x] 4.5 `Move selected` 只创建 `BehaviorRequest(Move)` 和 `MoveDirection`。
- [x] 4.6 增加 `Full Tick`，只创建 `TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)`。
- [x] 4.7 增加 `Presentation Tick`，只创建 `TickDriverRequest(ActiveGameplay | AdvanceSimulation)`。
- [x] 4.8 增加 `Cleanup Tick`，只创建 `TickDriverRequest(Cleanup)`。

## 5. Runtime World Editor Inspection
- [x] 5.1 显示 selected entity 的 `GridPosition`。
- [x] 5.2 显示 selected entity 的 `GridBlockerTag`。
- [x] 5.3 显示 selected entity 的 `PushableTag`。
- [x] 5.4 显示 selected entity 的 `BodyMemberOwner<RigidBodyScopeTag>`。
- [x] 5.5 显示最近 MoveRequest 的 target、direction、ready tick、waiting、terminal result / reason。
- [x] 5.6 显示最近 PushRequest 的 target、direction、ready tick、waiting、terminal result / reason。
- [x] 5.7 确认 inspection 不写业务事实。

## 6. 删除旧 UI 路径
- [x] 6.1 删除或停用 `RuntimeDebugImGuiConsoleAuthoring`。
- [x] 6.2 删除或停用 `RuntimeDebugImGuiConsole` MonoBehaviour。
- [x] 6.3 删除或停用 `MovePushDebugPlaytestConsole`。
- [x] 6.4 删除或迁移 `MovePushDebugScenario`。
- [x] 6.5 删除或迁移 `MovePushDebugPlaytestInspection`。
- [x] 6.6 更新 setup 菜单，使场景只确保 Runtime World Editor、相机、presentation catalog，并清理旧 missing scripts。

## 7. EditMode Tests
- [x] 7.1 测试 `Actor` 创建组件组合。
- [x] 7.2 测试 `PushBox` 同时有 `GridBlockerTag + PushableTag`。
- [x] 7.3 测试 `Wall` 有 blocker 且无 pushable。
- [x] 7.4 测试 `Actor / PushBox` 自动建立 rigid body membership。
- [x] 7.5 测试 `Move selected` 不直接移动实体。
- [x] 7.6 测试 `Move selected` 创建标准 `BehaviorRequest(Move)`。
- [x] 7.7 测试 `Full Tick` 只创建 `TickDriverRequest`。
- [x] 7.8 测试 Move / Push request inspection 只读。
- [x] 7.9 迁移或删除旧 console 依赖测试，保留等价 Runtime World Editor 验收。
- [x] 7.10 测试 setup 菜单不保留旧 IMGUI console / playtest console。

## 8. 文档
- [x] 8.1 更新 Runtime World Editor Path。
- [x] 8.2 更新 Move / Push Path。
- [x] 8.3 更新 Runtime Debug Console Path。
- [x] 8.4 更新 Presentation layer Path。
- [x] 8.5 递归检查 Path 上下游依赖链。
- [x] 8.6 运行 Path dependency checker。

## 9. Validation
- [x] 9.1 运行 `RuntimeWorldEditorTests`。
- [x] 9.2 运行 `BehaviorMovePushTests`。
- [x] 9.3 运行迁移后的 MovePush debug playtest tests。
- [x] 9.4 运行迁移后的 runtime debug utility tests。
- [x] 9.5 运行 `PresentationSystemTests` / `BehaviorPresentationEmissionTests`。
- [x] 9.6 运行 `openspec validate update-runtime-world-editor-move-push-debug --strict --no-interactive`。
- [x] 9.7 运行 `openspec validate --all --strict --no-interactive`。
- [x] 9.8 按 design 中 Manual Verification 步骤告知用户如何手动端到端验证。

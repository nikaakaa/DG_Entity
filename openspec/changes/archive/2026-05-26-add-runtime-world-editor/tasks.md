## 0. 前置确认

- [x] 0.1 确认 proposal 已批准。
- [x] 0.2 确认第一阶段继续使用 IMGUI。
- [x] 0.3 确认第一阶段复刻旧 DG 风格的布局编辑体验，而不是继续做 MovePush 专用面板。
- [x] 0.4 确认第一阶段不迁移旧项目 `ClientMapWorld`、`network submitter`、`RuntimeEffectStore`。
- [x] 0.5 确认正式移动、销毁、关系和表现不能新增未批准旁路。

## 1. Runtime World Editor 骨架

- [x] 1.1 新增 `RuntimeWorldEditor` MonoBehaviour。
- [x] 1.2 将工具限制在 `UNITY_EDITOR || DEVELOPMENT_BUILD`。
- [x] 1.3 新增 `RuntimeWorldEditorState`。
- [x] 1.4 新增 current slot / palette kind / tool state。
- [x] 1.5 新增 hover cell 状态。
- [x] 1.6 新增 selection set。
- [x] 1.7 新增 box selection state。
- [x] 1.8 新增 loaded layout state。
- [x] 1.9 新增 last result 状态。
- [x] 1.10 新增 IMGUI window 绘制入口。
- [x] 1.11 新增 Game View ghost overlay 绘制入口。

## 2. 旧 DG 风格 palette

- [x] 2.1 新增 `RuntimeWorldEditorSlot.Select`。
- [x] 2.2 新增 `RuntimeWorldEditorSlot.Blocker`。
- [x] 2.3 新增 `RuntimeWorldEditorSlot.Ball`。
- [x] 2.4 新增 `RuntimeWorldEditorSlot.Conveyor`。
- [x] 2.5 新增 `RuntimeWorldEditorSlot.PortConnector`。
- [x] 2.6 新增 `RuntimeWorldEditorSlot.RotatePivot`。
- [x] 2.7 新增 `RuntimeWorldEditorSlot.Drag`。
- [x] 2.8 新增 `RuntimeWorldEditorSlot.Delete`。
- [x] 2.9 新增 build direction。
- [x] 2.10 新增 rotate direction。
- [x] 2.11 新增 palette metadata `RuntimeWorldEditorEntityMetadata`。
- [x] 2.12 新增 temporary runtime effect kind。

## 3. 坐标、相机与拾取

- [x] 3.1 实现 screen position 到 grid cell 的转换。
- [x] 3.2 默认使用 XZ grid plane 对齐 `PresentationMaterializationSystem`。
- [x] 3.3 保留旧 DG 的 XY + cellSize helper 作为兼容参照。
- [x] 3.4 将 `MovePushDebug` 场景相机改成正交俯视 XZ 平面。
- [x] 3.5 将 `MovePushDebugPlaytestSetup` 的相机配置固定为正交顶视。
- [x] 3.6 将 Setup 创建的 Runtime World Editor 固定为 `GridPlane = XZ`。
- [x] 3.7 实现 UI 面板区域不参与世界拾取。
- [x] 3.8 修正 XZ 平面的中心点坐标约定，让 ghost、鼠标拾取和生成 tile 对齐。
- [x] 3.9 实现 hover cell。
- [x] 3.10 实现 hover ghost。

## 4. 选择与框选

- [x] 4.1 实现 click select entity。
- [x] 4.2 实现 Shift 追加选择。
- [x] 4.3 实现 selection set 去重。
- [x] 4.4 实现 selection clear。
- [x] 4.5 实现矩形框选开始。
- [x] 4.6 实现矩形框选拖拽反馈。
- [x] 4.7 实现矩形框选提交。
- [x] 4.8 实现 selection snapshot 显示。
- [x] 4.9 实现 right click context menu。

## 5. 布局编辑动作

- [x] 5.1 实现 palette 创建 debug fixture entity。
- [x] 5.2 Blocker 创建 `GridBlockerTag`。
- [x] 5.3 Ball 创建 `PushableTag`，不创建 blocker。
- [x] 5.4 Conveyor 写 temporary auto move metadata。
- [x] 5.5 PortConnector 写 temporary port metadata。
- [x] 5.6 RotatePivot 写 pushable debug fixture。
- [x] 5.7 palette 生成后创建同 source entity 上的 debug node view。
- [x] 5.8 实现 selection copy to hover anchor。
- [x] 5.9 实现 selection move to hover anchor。
- [x] 5.10 `Move Here` 只允许移动带 `RuntimeDebugFixtureTag` 的 debug fixture。
- [x] 5.11 实现 selection delete request。
- [x] 5.12 Delete 不直接 `DestroyEntity`。
- [x] 5.13 Delete 通过 `RuntimeDebugDestroyEntityRequest` 进入 EntityLifecycle。
- [x] 5.14 Selection 面板提供显示当前选区数量的直接删除按钮。
- [x] 5.15 删除动作只在实际提交 debug destroy request 时创建 Cleanup tick request。
- [x] 5.16 删除后的 tick request 只带 `Cleanup`，不推进 `SimulationTick`。
- [x] 5.17 清理 PendingDestroy source 对应的 stale node presentation，避免可见但不可选的残影。

## 6. Layout 保存 / 加载 / 放置

- [x] 6.1 定义 `RuntimeWorldEditorLayoutDocument`。
- [x] 6.2 定义 `RuntimeWorldEditorLayoutEntry`。
- [x] 6.3 Layout entry 保存 kind。
- [x] 6.4 Layout entry 保存相对 offset。
- [x] 6.5 Layout entry 保存 direction。
- [x] 6.6 Layout entry 保存 temporary effect kind。
- [x] 6.7 Layout entry 保存 port direction。
- [x] 6.8 实现 layout name normalize。
- [x] 6.9 实现 selection save layout。
- [x] 6.10 实现 layout file list。
- [x] 6.11 实现 layout load。
- [x] 6.12 实现 loaded layout ghost。
- [x] 6.13 实现 loaded layout place at hover cell。
- [x] 6.14 明确 layout 文件不是 world authority snapshot。

## 7. 快捷键与 UI

- [x] 7.1 `Q` 切换 Select。
- [x] 7.2 `1` 切换 Blocker。
- [x] 7.3 `2` 切换 Ball。
- [x] 7.4 `3` 切换 Conveyor。
- [x] 7.5 `4` 切换 PortConnector。
- [x] 7.6 `5` 切换 RotatePivot。
- [x] 7.7 `R` 旋转方向。
- [x] 7.8 `Esc` 取消框选 / 拖拽 / context menu。
- [x] 7.9 `F4` 切换面板可见性。
- [x] 7.10 面板显示当前 tool / palette / hover / direction / selection / last result。
- [x] 7.11 设置工具移除旧 `RuntimeDebugImGuiConsole` / `MovePushDebugPlaytestConsole` 场景面板，只保留鼠标和快捷键驱动的 RuntimeWorldEditor。

## 8. EditMode 测试

- [x] 8.1 测试 slot 与 palette mode。
- [x] 8.2 测试旧 DG XY + cellSize 坐标 helper。
- [x] 8.3 测试默认 RuntimeWorldEditor plane 匹配 XZ 表现平面。
- [x] 8.4 测试 UI 区域不拾取世界。
- [x] 8.5 测试 Blocker 创建 visible debug blocker。
- [x] 8.6 测试 palette kind 映射 metadata 和 tags。
- [x] 8.7 测试矩形框选 inclusive grid range。
- [x] 8.8 测试 selection copy to anchor。
- [x] 8.9 测试 selection move debug fixture 并更新 snapshot。
- [x] 8.10 测试 layout save / load / place。
- [x] 8.11 测试 ghost cells 支持 build slot 和 loaded layout。
- [x] 8.12 测试 delete selection 只创建 lifecycle request，不直接销毁。
- [x] 8.13 测试 Setup 菜单配置 debug scene 相机、SubScene catalog、RuntimeWorldEditor GridPlane，并清理旧 debug 面板组件。
- [x] 8.14 测试 delete selection 可为键盘 / UI 删除提交 Cleanup 请求。
- [x] 8.15 测试没有选中或 hover entity 时删除不会提交 Cleanup 请求。
- [x] 8.16 测试 delete selection 的 cleanup request 不推进 tick，只在 Cleanup 中标记 PendingDestroy。
- [x] 8.17 测试 Presentation 在 Cleanup 移除 source view 后清理 stale node presentation。

## 9. 文档

- [x] 9.1 更新 Runtime World Editor Goal。
- [x] 9.2 更新 Runtime World Editor Path。
- [x] 9.3 更新 Runtime Debug Console Path 的被依赖关系。
- [x] 9.4 更新 Presentation Path 的被依赖关系。
- [x] 9.5 运行 Path dependency checker。

## 10. 自动验证

- [x] 10.1 运行 `RuntimeWorldEditorTests`。
- [x] 10.2 运行 `MovePushDebugPlaytestTests.SetupMenu_ConfiguresPresentationCatalogThroughSubScene`。
- [x] 10.3 运行 `RuntimeDebugConsoleTests`。
- [x] 10.4 运行 `MovePushDebugPlaytestTests` 非 Explicit 测试。
- [x] 10.5 运行 `openspec validate add-runtime-world-editor --strict --no-interactive`。
- [x] 10.6 运行 `openspec validate --all --strict --no-interactive`。

## 11. 手动端到端验证

- [x] 11.1 运行 `DG Entity/Debug/Setup Move Push Playtest`，由设置工具自动写入 `MovePushDebug` 的 Main Camera、RuntimeWorldEditor、SubScene catalog 和 Build Settings。
- [x] 11.2 直接 Play `BootStrap`，确认进入 `MovePushDebug`。
- [x] 11.3 确认可见视角已经是正交顶视棋盘，不需要手动配置 Camera 或 RuntimeWorldEditor。
- [x] 11.4 打开 Runtime World Editor，确认 IMGUI 面板显示 tool、palette、hover、direction、selection、last result。
- [x] 11.5 移动鼠标，确认 hover cell 和 ghost preview 与可见棋盘对齐。
- [x] 11.6 点击 UI 面板区域，确认不会在世界里放置或选择。
- [x] 11.7 按 `1` 放置 Blocker。
- [x] 11.8 按 `2` 放置 Ball。
- [x] 11.9 按 `3` 放置 Conveyor。
- [x] 11.10 按 `4` 放置 PortConnector。
- [x] 11.11 按 `5` 放置 RotatePivot。
- [x] 11.12 按 `Q` 选择实体，Shift 追加选择。
- [x] 11.13 从空格拖拽矩形框选，确认 selection count 正确。
- [x] 11.14 使用 `Save` 保存当前 selection layout。
- [x] 11.15 点击 layout 文件加载，移动鼠标确认 loaded layout ghost。
- [x] 11.16 点击 `Place Loaded` 或直接点击世界，确认 layout 被放到 hover cell。
- [x] 11.17 使用 `Copy Here` 复制 selection。
- [x] 11.18 使用 `Move Here` 移动 RuntimeWorldEditor 创建的 debug fixture。
- [x] 11.19 使用 Delete 或右键菜单删除 selection，确认只生成 destroy request，再由 Cleanup / DeferredDestroy 处理。
- [x] 11.20 确认全流程没有新增正式移动、关系、销毁或表现旁路。

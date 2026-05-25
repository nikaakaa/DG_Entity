## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认第一版使用 Unity 内置 IMGUI / `OnGUI`，不引入第三方 IMGUI 包。
- [x] 0.3 确认第一版只做 grid node 调试实体，不做 Tree / Graph / Body / BehaviorRuntime 编辑。
- [x] 0.4 确认 tick 控制只创建 `TickDriverRequest`，不直接写 `SimulationTick` 或 `TickPipelineEvent`。
- [x] 0.5 确认销毁只通过 `EntityLifecycle.TryRequestDestroy`。
- [x] 0.6 确认普通发布包不启用 runtime debug console。

## 1. Debug 请求与状态组件

- [x] 1.1 新增 `RuntimeDebugSpawnGridEntityRequest`。
- [x] 1.2 新增 `RuntimeDebugDestroyEntityRequest`。
- [x] 1.3 新增 `RuntimeDebugStableIdCounter` 或等价 Development-only 计数状态。
- [x] 1.4 确认 debug 组件位于 `Runtime/AOT/Presentation/Debug/Components`。
- [x] 1.5 确认组件命名带 `RuntimeDebug` 前缀。

## 2. Grid entity spawn 系统

- [x] 2.1 新增 `RuntimeDebugGridEntitySpawnSystem`。
- [x] 2.2 系统只在 Editor / Development Build 编译或启用。
- [x] 2.3 系统消费 `RuntimeDebugSpawnGridEntityRequest`。
- [x] 2.4 系统创建 source entity。
- [x] 2.5 source entity 写入 `GridPosition`。
- [x] 2.6 source entity 写入 `GridPresenceTag`。
- [x] 2.7 source entity 写入 `StableEntityId`。
- [x] 2.8 系统销毁已消费的 debug spawn request。
- [x] 2.9 系统不写 Tree / Graph / Body / BehaviorRuntime / Presentation view。
- [x] 2.10 系统不创建 presentation entity。

## 3. Debug destroy 系统

- [x] 3.1 新增 `RuntimeDebugEntityDestroySystem`。
- [x] 3.2 系统只在 Editor / Development Build 编译或启用。
- [x] 3.3 系统消费 `RuntimeDebugDestroyEntityRequest`。
- [x] 3.4 系统对可用目标调用 `EntityLifecycle.TryRequestDestroy`。
- [x] 3.5 系统跳过不存在或 PendingDestroy 的目标。
- [x] 3.6 系统销毁已消费的 debug destroy request。
- [x] 3.7 系统不直接添加 `PendingDestroy`。
- [x] 3.8 系统不直接 `DestroyEntity` 目标。

## 4. IMGUI 面板

- [x] 4.1 新增 `RuntimeDebugImGuiConsole` MonoBehaviour。
- [x] 4.2 新增可挂载的 authoring / bootstrap 入口。
- [x] 4.3 面板显示当前 World 名称。
- [x] 4.4 面板显示 `SimulationTick.Value`。
- [x] 4.5 面板提供 `Cleanup` tick 请求按钮。
- [x] 4.6 面板提供 `ActiveGameplay + AdvanceSimulation` tick 请求按钮。
- [x] 4.7 面板提供 `Commit` tick 请求按钮。
- [x] 4.8 面板提供 grid spawn 表单：x、y、可选 StableId。
- [x] 4.9 面板创建 `RuntimeDebugSpawnGridEntityRequest`，不直接创建 source entity。
- [x] 4.10 面板显示 entity 列表，限制最大显示数量。
- [x] 4.11 面板支持按 `StableEntityId` 或 entity index 搜索。
- [x] 4.12 面板显示已选 entity 的 `EntityLifecycle.CanUse` 状态。
- [x] 4.13 面板显示已选 entity 的 `GridPosition` / `GridPresenceTag` / `StableEntityId` 摘要。
- [x] 4.14 面板显示已选 entity 的 `BehaviorPresentationNodeView` 摘要。
- [x] 4.15 面板显示指向已选 source 的 `PresentationSource` / `PresentationNodeState` 摘要。
- [x] 4.16 面板的 destroy 按钮创建 `RuntimeDebugDestroyEntityRequest`，不直接销毁目标。
- [x] 4.17 面板禁用或隐藏普通发布包入口。

## 5. EditMode 测试

- [x] 5.1 新增 `RuntimeDebugConsoleTests.cs`。
- [x] 5.2 测试 `RuntimeDebugSpawnGridEntity_CreatesGridPresenceEntity`。
- [x] 5.3 测试 `RuntimeDebugSpawnGridEntity_AssignsStableEntityId`。
- [x] 5.4 测试 `RuntimeDebugSpawnGridEntity_ConsumesRequest`。
- [x] 5.5 测试 `RuntimeDebugSpawnGridEntity_DoesNotWriteRelationBodyBehaviorOrPresentationFacts`。
- [x] 5.6 测试 `RuntimeDebugDestroyEntity_CreatesDestroyRequestThroughEntityLifecycle`。
- [x] 5.7 测试 `RuntimeDebugDestroyEntity_SkipsPendingDestroyTarget`。
- [x] 5.8 测试 `RuntimeDebugDestroyEntity_DoesNotDestroyTargetDirectly`。
- [x] 5.9 测试 `RuntimeDebugTickButton_CreatesTickDriverRequest` 或等价可测试 helper。
- [x] 5.10 测试 `RuntimeDebugInspector_ReadsPresentationNodeStateWithoutWritingFacts`。

## 6. 文档

- [x] 6.1 新增 `docs/Path/Presentation/runtime-debug-imgui-console-path.md`。
- [x] 6.2 更新 `docs/Path/Presentation/presentation-layer-path.md`，登记 debug console 只读 Presentation 状态且不创建 presentation entity。
- [x] 6.3 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md`，登记 debug console 只通过 `TickDriverRequest` 请求管线。
- [x] 6.4 更新 `docs/Path/Infrastructure/Destroy/deferred-destroy-path.md`，登记 debug destroy 通过 EntityLifecycle。
- [x] 6.5 更新 `docs/Path/Build/runtime-folder-layout-path.md`，登记 `Presentation/Debug` 路径。
- [x] 6.6 递归检查被修改 Path 的 `依赖了谁` / `被谁依赖` 双向链路。

## 7. 验证

- [x] 7.1 运行 Runtime Debug Console 相关 EditMode 测试。
- [x] 7.2 运行 Infrastructure Tick 相关 EditMode 测试。
- [x] 7.3 运行 EntityLifecycle / DeferredDestroy 相关 EditMode 测试。
- [x] 7.4 运行 Presentation 相关 EditMode 测试。
- [x] 7.5 运行 Path dependency checker。
- [x] 7.6 运行 `openspec validate add-runtime-debug-imgui-console --strict --no-interactive`。
- [x] 7.7 如果本地无法运行 Unity 测试，记录原因和用户手动运行步骤。

## 8. 手动端到端验证步骤记录

- [x] 8.1 记录：在测试场景挂载 `RuntimeDebugImGuiConsole`。
- [x] 8.2 记录：进入 Play Mode，确认 IMGUI 面板显示当前 World 和 `SimulationTick`。
- [x] 8.3 记录：点击 `Spawn Grid Entity`，输入 grid 坐标。
- [x] 8.4 记录：点击 `ActiveGameplay + AdvanceSimulation` 或 `Cleanup` 推进管线。
- [x] 8.5 记录：确认 entity 列表出现新 source entity。
- [x] 8.6 记录：选中新 source entity，确认面板显示 `GridPosition + GridPresenceTag + StableEntityId`。
- [x] 8.7 记录：在场景中配置 `PresentationPrefabCatalogAuthoring` 与 node prefab。
- [x] 8.8 记录：推进包含 `ActiveGameplay`、`Commit` 或 `Cleanup` 的 tick。
- [x] 8.9 记录：确认 source entity 获得 `BehaviorPresentationNodeView`。
- [x] 8.10 记录：确认 Presentation materialization 创建 node presentation entity，并在面板中显示 `PresentationSource / PresentationNodeState`。
- [x] 8.11 记录：点击 destroy，确认只创建 destroy request，目标先进入 PendingDestroy，再由 Cleanup 延迟销毁。
- [x] 8.12 记录：确认整个流程没有直接创建 Tree / Graph / Body / BehaviorRuntime / Presentation entity 的调试绕路。

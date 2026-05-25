# Runtime World Editor 路径

## 目的

Runtime World Editor 是 Editor / Development Build only 的运行时布局编辑入口。当前阶段复刻旧项目 `D:\Unity_Project_1\DG` 的棋盘式编辑体验，但接入 DG_Entity 当前 ECS 分层边界。

它解决：

```text
运行时 hover cell 和 ghost preview
旧 DG 风格 palette 放置 Blocker / Ball / Conveyor / PortConnector / RotatePivot
单选、Shift 追加选择、矩形框选和清空选择
selection copy
RuntimeWorldEditor debug fixture move
layout save / load / place
delete request 走 EntityLifecycle
正交顶视相机对齐当前 XZ 表现平面
```

它不解决：

```text
不实现正式玩家 UI
不引入第三方 UI
不迁移旧项目 ClientMapWorld / network submitter / RuntimeEffectStore
不实现正式 gameplay move request 工具
不实现 Tree / Graph / Relation Protocol 编辑
不实现 Body fixture 编辑
不实现撤销、权限、资源消耗或网络同步
不把 layout 文件当成当前 world 权威事实
不直接 DestroyEntity 或直接写 PendingDestroy
不创建 GameObject proxy 或第二套表现路径
```

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeDebugImGuiConsole.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Systems/RuntimeDebugEntityDestroySystem.cs
Client/DG_ECS_Client/Assets/Game/Editor/MovePushDebugPlaytestSetup.cs
Client/DG_ECS_Client/Assets/Scenes/Sandbox/MovePushDebug.unity
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RuntimeWorldEditorTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：复用 `RuntimeDebugImGuiConsole.CreateDestroyEntityRequest` 和 `RuntimeDebugEntityDestroySystem` 的 destroy 边界，不创建第二套销毁调试入口。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Runtime World Editor 读取和写入 Development-only debug fixture 的 `GridPosition + GridPresenceTag`，GridSpatialIndex 仍是派生快照，不作为编辑器权威缓存。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Delete 只创建 runtime debug destroy request，后续通过 `EntityLifecycle.TryRequestDestroy` 和 Deferred Destroy 落地。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：palette fixture 可写同 source entity 上的 debug node view 以便现有表现链路读取；Runtime World Editor 不创建 presentation entity 或 GameObject proxy。

## 被谁依赖

- 无

## 当前组件与类型

```text
RuntimeWorldEditor
RuntimeWorldEditorState
RuntimeWorldEditorUtility
RuntimeWorldEditorSlot
RuntimeWorldEditorPaletteKind
RuntimeWorldEditorToolState
RuntimeWorldEditorGridPlane
RuntimeWorldEditorEntityKind
RuntimeWorldEditorDirection
RuntimeWorldEditorRuntimeEffectKind
RuntimeWorldEditorEntityMetadata
RuntimeWorldEditorSelectionSet
RuntimeWorldEditorEntitySnapshot
RuntimeWorldEditorLayoutDocument
RuntimeWorldEditorLayoutEntry
RuntimeWorldEditorGhostCell
```

这些类型都位于 `UNITY_EDITOR || DEVELOPMENT_BUILD` 编译边界内。

## 当前流程

```text
Setup Move Push Playtest
-> MovePushDebugPlaytestSetup.EnsureCamera
-> Main Camera 正交顶视 XZ 平面
-> MovePushDebugPlaytestSetup.EnsureDebugConsole
-> RuntimeWorldEditor.GridPlane = XZ
```

```text
鼠标移动
-> RuntimeWorldEditorUtility.TryScreenToGridCell
-> 默认 XZ plane，对齐 PresentationMaterializationSystem 的 LocalTransform(x, 0, y)
-> RuntimeWorldEditorState.SetHoverCell
-> OnGUI 绘制 ghost overlay
-> 不写 ECS 事实
```

```text
UI 拾取保护
-> IsPointerOverDebugUi
-> 鼠标在 RuntimeWorldEditor window 或 context menu 上时清空 hover
-> 不执行世界选择、放置或删除
```

```text
Select / Box Select
-> FindGridEntityAt 或 SelectRectangle
-> RuntimeWorldEditorSelectionSet 保存 snapshot
-> 面板显示 selection
-> 不写 Domain / Service / Presentation 权威事实
```

```text
Palette Place
-> RuntimeWorldEditorUtility.CreateEntity
-> 创建 GridPosition + GridPresenceTag + StableEntityId
-> 写 RuntimeDebugFixtureTag + RuntimeWorldEditorEntityMetadata
-> Blocker / Conveyor / PortConnector / RotatePivot 写 GridBlockerTag
-> Ball / RotatePivot 写 PushableTag
-> Conveyor / PortConnector 写 temporary effect metadata
-> AddOrUpdateNodeView 写同 source entity 上的 debug node view
```

```text
Copy Here
-> selection snapshot anchor
-> RuntimeWorldEditorUtility.CopySelectionTo
-> 按 offset 重新创建 Development-only debug fixture
```

```text
Move Here
-> selection snapshot anchor
-> RuntimeWorldEditorUtility.MoveSelectionTo
-> 只允许带 RuntimeDebugFixtureTag 的 entity 改 GridPosition
-> AddOrUpdateNodeView 更新同 source entity 上的 debug node view
```

`Move Here` 是布局编辑器对 debug fixture 的重排，不是正式行为移动。正式玩法移动仍必须另走 Behavior Request / Resolver / Plan / Commit。

```text
Save Layout
-> RuntimeWorldEditorSelectionSet.ToLayoutDocument
-> 保存 kind / offset / direction / effect kind / port direction
-> 写入 Assets/DebugLayouts/*.dgentitylayout.json
```

```text
Load / Place Layout
-> RuntimeWorldEditorUtility.TryLoadLayout
-> RuntimeWorldEditorState.LoadLayout
-> BuildGhostCells 显示 loaded layout ghost
-> PlaceLayout 在 hover anchor 重新创建 Development-only debug fixture
```

```text
Delete
-> RuntimeWorldEditorUtility.DeleteSelectionOrEntity
-> RuntimeDebugImGuiConsole.CreateDestroyEntityRequest
-> RuntimeDebugEntityDestroySystem
-> EntityLifecycle.TryRequestDestroy
-> DestroyRequest
-> DeferredDestroySystem
```

## 设计边界

```text
RuntimeWorldEditor 位于 Presentation / Debug
UI state 只属于 RuntimeWorldEditorState
selection set、hover cell、box selection、loaded layout、last result 不进入 ECS 权威事实
默认坐标平面是 XZ，旧 DG 的 XY + cellSize helper 只用于兼容测试和迁移参照
debug 场景相机用正交顶视复刻旧 DG 棋盘观感，而不是把当前 Presentation 改成 XY
palette 直接创建的实体必须带 RuntimeDebugFixtureTag
Move Here 只能移动 RuntimeDebugFixtureTag entity
Move Here 不代表正式 gameplay move
Delete 不直接写 PendingDestroy 或 DestroyEntity
layout 文件只描述 fixture 输入，不描述当前 world authority snapshot
RuntimeWorldEditor 不创建 presentation entity 或 GameObject proxy
```

## 当前未实现

```text
正式 BehaviorRequest(Move) 工具
Tree / Graph / Relation Protocol 编辑
Body / Relation 可视化编辑
UGUI / UI Toolkit 面板
撤销 / 重做
玩家权限、资源消耗和网络同步
layout 删除 / 重命名 / 覆盖确认 UI
```

## 下一步

```text
1. 如需正式移动工具，单独设计 BehaviorRequest palette 和 inspection，不复用 debug fixture Move Here。
2. 如需 relation 编辑，按 Relation Protocol 单独 OpenSpec。
3. 如需把 palette 创建改成 request 化，单独设计 RuntimeWorldEditor debug layout command。
4. 如需玩家化，先定义权限、保存格式、撤销边界和网络同步。
```

## 测试清单

```text
State_SelectSlotMatchesLegacyPaletteModes
Coordinates_DefaultToLegacyXyPlaneWithCellSize
Coordinates_DefaultEditorPlaneMatchesPresentationXzPlane
PointerOverDebugUi_IsExcludedFromWorldPicking
CreateEntity_BlockerCreatesVisibleDebugBlocker
CreateEntity_PaletteKindsMapToMetadataAndTags
SelectRectangle_SelectsInclusiveGridRange
CopySelectionTo_RecreatesKindsAtTargetAnchor
MoveSelectionTo_MovesDebugFixturesAndUpdatesSelectionSnapshots
LayoutDocument_SavesLoadsAndPlacesStructure
BuildGhostCells_ShowsBuildSelectionAndLoadedLayout
DeleteSelection_CreatesLifecycleRequestsWithoutDestroyingDirectly
MovePushDebugPlaytest_SetupMenu_ConfiguresPresentationCatalogThroughSubScene
```

## 手动端到端验证

```text
1. 运行 `DG Entity/Debug/Setup Move Push Playtest`。
2. 打开 `Assets/Scenes/Sandbox/MovePushDebug.unity`，确认 Main Camera 是正交顶视，位置约为 `(1.5, 10, 1.5)`，RuntimeWorldEditor 的 GridPlane 为 XZ。
3. Play `BootStrap`，确认进入 `MovePushDebug`。
4. 打开 Runtime World Editor，确认 IMGUI 面板显示 tool、palette、hover、direction、selection、last result。
5. 移动鼠标，确认 hover cell 和 ghost preview 与可见棋盘对齐。
6. 点击 UI 面板区域，确认不会在世界里放置或选择。
7. 按 `1` 放置 Blocker。
8. 按 `2` 放置 Ball。
9. 按 `3` 放置 Conveyor。
10. 按 `4` 放置 PortConnector。
11. 按 `5` 放置 RotatePivot。
12. 按 `Q` 选择实体，Shift 追加选择。
13. 从空格拖拽矩形框选，确认 selection count 正确。
14. 使用 `Save` 保存当前 selection layout。
15. 点击 layout 文件加载，移动鼠标确认 loaded layout ghost。
16. 点击 `Place Loaded` 或直接点击世界，确认 layout 被放到 hover cell。
17. 使用 `Copy Here` 复制 selection。
18. 使用 `Move Here` 移动 RuntimeWorldEditor 创建的 debug fixture。
19. 使用 Delete 或右键菜单删除 selection，确认只生成 destroy request，再由 Cleanup / DeferredDestroy 处理。
20. 确认全流程没有新增正式移动、关系、销毁或表现旁路。
```

## Context

旧项目 `D:\Unity_Project_1\DG` 的运行时编辑器提供了一套明确的布局编辑体验：

```text
鼠标 hover cell
左键选择实体
Shift / 框选追加选择
快捷键切换 palette
ghost preview
复制 / 移动 / 删除选区
保存 / 加载结构布局
面板显示当前工具、坐标、选择数量和最近操作结果
```

DG_Entity 已经有 `RuntimeDebugImGuiConsole` 和 `MovePushDebugPlaytestConsole`，但它们是调试按钮和 playtest 向导，不是通用布局编辑器。

当前项目的关键约束仍是：

```text
所有正式事实写入必须有统一链路
debug 只能是特殊标记、来源或 fixture 身份
Runtime Editor 不拥有第二套正式移动、销毁、关系或表现路径
Commit 或具体规则系统才写权威玩法事实
Presentation 只读事实和事件 cue
```

## Goals

- 提供 Editor / Development Build only 的通用 Runtime World Editor。
- 第一阶段使用 IMGUI 复刻旧 DG 的布局编辑体验。
- 支持 palette 放置、选择、框选、批量复制、debug fixture 移动、删除请求、layout 保存 / 加载 / 放置。
- 使用 XZ grid plane 对齐当前 Presentation materialization，同时提供旧 DG XY + cellSize 坐标 helper 作为兼容参照。
- debug 场景相机使用正交俯视，呈现旧 DG 的棋盘观感。
- 保持删除走 EntityLifecycle，表现走现有 Presentation。

## Non-Goals

- 不实现最终玩家 UI。
- 不引入 Dear ImGui、ImGui.NET 或第三方 UI 包。
- 不迁移旧项目 `ClientMapWorld`、`network submitter` 或 `RuntimeEffectStore`。
- 不实现正式玩法移动系统。
- 不实现 Tree / Graph / Relation Protocol 编辑。
- 不实现撤销、权限、资源消耗或网络同步。
- 不把 layout 文件当成 world authority snapshot。

## Decisions

### Decision: 第一阶段使用 IMGUI

第一阶段重点是复刻布局编辑语义和验证边界，不先做 UI 框架迁移。后续迁移到 UGUI / UI Toolkit 时，应保留同一套 tool state、selection helper、layout document 和 ECS request / lifecycle 边界。

### Decision: Runtime World Editor 是独立 capability

`runtime-debug-console` 继续负责 tick、debug spawn、debug destroy 和基础 inspection primitive。Runtime World Editor 在其上提供更完整的布局编辑体验，因此作为独立 capability。

### Decision: 默认使用 XZ grid plane

当前 `PresentationMaterializationSystem` 将 `GridPosition(x, y)` 映射为 `LocalTransform(x, 0, y)`。Runtime World Editor 默认使用 XZ 平面，这样点击、ghost、保存布局和可见节点一致。

旧 DG 的编辑器是 XY 正交棋盘体验。本变更通过相机顶视 XZ 平面复刻这种视觉，而不是把当前项目改回 XY 表现坐标。

### Decision: UI 状态不进入 ECS 权威事实

编辑器可以维护：

```text
hover cell
selected entity
selection set
box selection drag state
current palette slot
loaded layout document
latest operation result
```

这些状态只属于 UI，不写入 Domain / Service / Presentation 权威事实，也不作为行为 resolver 输入。

### Decision: 通用布局 entity 是 Development-only debug fixture

palette 创建的 Blocker、Ball、Conveyor、PortConnector、RotatePivot 都带 `RuntimeDebugFixtureTag` 和 `RuntimeWorldEditorEntityMetadata`。它们用于调试布局和复刻旧编辑器体验，不是正式实体创建协议。

第一阶段可以为这些 debug fixture 直接写最小 Grid / Pushable / presentation view 事实，以便立即可见和可编辑。该能力必须限制在 `UNITY_EDITOR || DEVELOPMENT_BUILD`。

### Decision: `Move Here` 只移动 Runtime World Editor debug fixture

通用布局编辑里的 `Move Here` 是旧式编辑器重排 debug fixture 的操作。它只允许写入带 `RuntimeDebugFixtureTag` 的实体 `GridPosition`，并刷新同一 source entity 上的 debug node view。

这不是正式行为移动，不可用于普通 gameplay entity。正式玩法移动仍必须通过 `BehaviorRequest(Move)`、Resolver、Plan、Commit。

### Decision: 删除走 EntityLifecycle

Delete 工具和上下文菜单不直接 `DestroyEntity`，只创建 `RuntimeDebugDestroyEntityRequest`，由 `RuntimeDebugEntityDestroySystem` 调用 `EntityLifecycle.TryRequestDestroy`，再由 DeferredDestroy 落地。

### Decision: Layout 文件描述编辑输入，不是权威 snapshot

Layout document 保存：

```text
kind
offset
direction
temporary effect kind
port direction
```

加载 layout 只会在 hover cell 重新创建 Development-only debug fixture；不会恢复当前世界 authority snapshot，也不会写 relation、lifecycle 或正式 behavior 结果。

## Risks

- Debug fixture move 被误当作正式移动路径。
  - Mitigation: 代码限制 `RuntimeDebugFixtureTag`，Path 和 spec 明确边界，测试覆盖普通删除仍走 EntityLifecycle。
- XZ 表现平面和旧 DG XY 编辑体验混淆。
  - Mitigation: RuntimeWorldEditor 默认 XZ，测试覆盖 XZ 默认和 XY helper，debug 场景相机使用顶视来复刻棋盘观感。
- Layout 保存被误用成权威 world snapshot。
  - Mitigation: 文件只存 fixture 输入字段，Path 明确“不描述当前权威事实”。
- IMGUI 面板遮挡点击导致误拾取世界。
  - Mitigation: `IsPointerOverDebugUi` 排除 UI 区域，EditMode 测试覆盖。

## Open Questions

- 后续是否需要把 palette 创建改成统一 debug spawn request，而不是直接创建 Development-only fixture？
- 后续是否需要专门的 debug layout move request，用于替代当前受限 `RuntimeDebugFixtureTag` 直写移动？
- 后续玩家化时，哪些 palette 类型会成为正式 gameplay buildable entity？

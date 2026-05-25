# Runtime World Editor 目标

## 目的

Runtime World Editor 是运行时世界编辑器，而不是只服务某个 Move / Push 切片的临时按钮面板。

它的长期目标是在 Play Mode 中提供一套可操作、可观察、可保存、可迁移到玩家侧的世界编辑体验：

```text
鼠标点选实体
框选和批量选择
拖拽 / 放置 / 复制结构
快捷键驱动常用操作
ghost preview 和选区反馈
查看实体、Body、Graph、Tree、Behavior、Plan、Commit 状态
把编辑动作提交到统一 ECS 链路
```

第一阶段允许使用 IMGUI 快速验证交互和链路。后续当语义稳定后，可以迁移到 UGUI / UI Toolkit，并作为玩家可用编辑器的原型基础。

## 核心原则

```text
所有东西走统一链路
debug 只是特殊标记、特殊来源或特殊 fixture 身份
Runtime Editor 不拥有第二套事实系统
Runtime Editor 不拥有第二套移动、销毁、关系、表现或行为提交路径
```

调试实体、调试选择、调试批量操作可以带：

```text
DebugSourceId
DebugFixtureTag
DebugToolSessionId
DebugSelectionState
```

但这些标记只能用于筛选、显示、清理、追踪来源和限制权限，不能替代正式的 Domain / Service / Presentation 链路。

## 长期体验目标

编辑器应该像旧项目 `D:\Unity_Project_1\DG` 的运行时工具一样，有完整的运行时编辑体验：

```text
左键选择
Shift / 框选追加选择
拖拽框选矩形区域
右键打开上下文操作
快捷键切换工具
hover cell 显示 ghost
放置前显示结构预览
选中结构可复制、移动、删除
布局可保存、加载、重命名、覆盖、删除
面板持续显示当前工具、坐标、选择数量、最近操作结果
```

但旧项目的底层接入不能直接迁移。当前项目必须把旧工具的交互经验重新接到 ECS 统一链路上。

## 分层边界

Runtime World Editor 位于 Presentation / Debug。

它可以：

```text
读取 ECS 当前状态
显示当前世界、tick、entity、component、buffer、request 和 result
维护纯 UI 层选择集和 hover 状态
创建已批准的 debug request
创建带 debug 标记的 fixture 请求
通过统一 TickPipeline 推进世界
通过统一 EntityLifecycle 请求销毁
通过统一 BehaviorRequest 发起行为
通过统一 Relation Protocol 修改关系
通过统一 Commit 或具体规则系统写权威事实
```

它不能：

```text
直接写 GridPosition 作为移动结果
直接写 TreeChild / GraphEdge / BodyMember 作为正式编辑结果
直接 DestroyEntity 或直接写 PendingDestroy
直接创建 Presentation entity 或 GameObject proxy 作为第二表现链路
绕过 TickPipeline 消费行为请求
绕过 Resolver / Claim / Plan / Commit 产生行为结果
维护长期权威 snapshot cache
把文件布局当作当前世界事实
```

如果某个编辑动作需要写权威事实，而当前没有统一协议或统一系统承接，就先停下来设计对应能力，不能在 Runtime Editor 里开旁路。

## Debug 标记语义

Debug 标记的目标是说明来源和生命周期，不改变事实归属。

```text
DebugSourceId 表示由哪个调试工具或会话发起
DebugFixtureTag 表示这是调试 fixture 产生的实体或请求
DebugToolSessionId 表示同一次编辑会话
DebugSelectionState 只属于 UI 层，不是 Domain 事实
```

Debug 标记可以用于：

```text
批量清理本次工具创建的 fixture
在 UI 中高亮调试实体
过滤 latest debug request
把操作 trace 归因到调试会话
限制 Development-only 能力
```

Debug 标记不能用于：

```text
跳过 Resolver
跳过 Claim Arbitration
跳过 Plan Arbitration
跳过 Commit
跳过 EntityLifecycle
绕过正式关系协议
创建 debug-only 渲染世界
```

## 第一阶段目标

第一阶段先用 IMGUI 建立可用的运行时编辑器骨架。

第一阶段必须具备：

```text
鼠标 hover cell
鼠标选择 entity
矩形框选
选择集显示
快捷键切换 Select / palette / Drag / Delete
ghost preview
旧 DG 风格 palette
selection copy
RuntimeWorldEditor debug fixture move
layout 保存 / 加载 / 放置
delete request 走 EntityLifecycle
显示 selected entity 当前布局事实
```

第一阶段优先验证一个最小布局编辑切片：

```text
复刻旧 DG 的正交棋盘观感
默认坐标对齐当前 XZ Presentation 平面
创建 Blocker / Ball / Conveyor / PortConnector / RotatePivot debug fixture
框选后复制 selection
框选后移动 RuntimeWorldEditor 创建的 debug fixture
保存 selection layout
加载 layout 后用 ghost preview 放置
删除 selection 时只提交 EntityLifecycle destroy request
```

这个切片不是工具的最终范围，只是证明编辑器能复刻旧布局体验，并且不会把调试 fixture 重排误扩展成正式玩法移动系统。

## 后续能力方向

后续能力按统一链路逐步增加：

```text
通用 entity palette
结构复制 / 粘贴 / 移动
布局保存 / 加载
Tree 编辑
Graph edge 编辑
Body / Relation 可视化
BehaviorRequest palette
Trace / tick diff / replay
玩家可用 UGUI 面板
权限控制和可发布配置
```

每个会写权威事实的新编辑能力，都要先有对应 Domain / Service 统一入口。

例如：

```text
Tree 编辑必须走 Tree request / system
Graph 编辑必须走 Relation Protocol
Body 变化必须来自 Body source / Graph / lifecycle
移动必须走 BehaviorRequest / Plan / Commit
销毁必须走 EntityLifecycle
表现必须走 Presentation materialization
```

## UI 技术路线

第一阶段：

```text
IMGUI
快速迭代
聚焦交互语义和 ECS 链路验证
```

第二阶段：

```text
UGUI 或 UI Toolkit
拆出工具状态模型
把 IMGUI 绘制替换为可交互面板
保留同一套 ECS request / inspection service
```

玩家化阶段：

```text
移除 Development-only 操作
保留被玩法批准的编辑动作
加入权限、资源消耗、撤销边界、保存格式和网络同步
```

## 验收方向

Runtime World Editor 的验收不只是“按钮能点”，而是：

```text
用户能在 Play Mode 中选择、框选和批量操作实体
用户能保存、加载和放置调试布局
删除动作能追溯到统一 EntityLifecycle 链路
debug 标记只影响筛选、显示、清理和来源追踪
工具不会产生第二套权威事实
工具不会产生第二套表现路径
第一阶段能手动验证旧 DG 风格 palette / selection / copy / move / layout 流程
第一阶段有 EditMode 测试覆盖工具 helper 和链路边界
```

## 明确不做

```text
不把 IMGUI 临时 UI 当作最终玩家界面
不直接搬旧项目 ClientMapWorld / networkSubmitter / RuntimeEffectStore
不在工具里实现独立运动求解
不在工具里实现独立关系维护
不为了调试方便直接写权威结果
不把保存布局作为当前世界状态缓存
```

## 第一阶段落地状态

当前第一阶段已经落地 IMGUI Runtime World Editor 骨架：

```text
RuntimeWorldEditorState 维护工具、hover、selection set、box selection 和 last result
RuntimeWorldEditorUtility 提供屏幕到 grid cell、坐标平面策略、单选、框选、palette 创建、copy、debug fixture move、layout save/load/place 和 DeleteRequest
RuntimeWorldEditor MonoBehaviour 绘制 IMGUI 面板和 Game View ghost overlay，并在 Development-only 边界内处理快捷键、鼠标选择、context menu、ghost preview 和操作提交
MovePushDebugPlaytestSetup 会在调试场景中挂载 RuntimeWorldEditor，并把相机固定为正交顶视 XZ 平面
```

第一阶段仍坚持统一链路：

```text
Delete Request 复用 RuntimeDebugDestroyEntityRequest，再进入 EntityLifecycle / DeferredDestroy
Palette entity 必须带 RuntimeDebugFixtureTag 和 RuntimeWorldEditorEntityMetadata
Move Here 只移动 RuntimeWorldEditor debug fixture，不代表正式 gameplay move
hover、selection、box selection、loaded layout 和 last result 不写 ECS 权威事实
layout 文件只描述 fixture 输入，不描述当前 world authority snapshot
坐标默认匹配 DG_Entity 的 XZ Presentation 平面；旧 DG 的 XY + cellSize 拾取只作为兼容策略显式存在
```

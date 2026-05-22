## Context

当前 Relation 域已经实现：

```text
RelationEdge + relation tags
RelationIncidentEdge index
RelationGroup / RigidRelationGroupTag / RelationGroupMember cache
RigidRelationGroupDirtyTag
```

Goal / Path 文档已经确定长期语义：

```text
Tree = Boundary
Graph = Propagation
Body = Action Unit
Group = 旧缓存形态
```

用户确认 Body 模块应在 Relation 文件夹中实现。因此本 change 不新增 `Component/Domain/Body` 或 `System/Domain/Body` 代码路径，Body 作为 Relation 域下的子模块落在：

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/Body
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Body
```

当前还有一个现实差异：Path 文档描述了 `SubjectDisplacementSystem`，但当前代码库只保留 `SubjectDisplacementRequest/Result` 组件以及 Presentation 对 result cue 的读取，没有对应 system 文件。本 change 不依赖该旧 system 存在。

## Goals / Non-Goals

Goals:

- 用 Relation 域下的 Body 子模块表达单体和 HardRelation 连通组合体的统一作用单位。
- 提供最小 Body 组件、BodyMember buffer、单体 Body 和 HardBody tag。
- 让 `HardRelationTag` 从 rigid `RelationGroup` cache 输入升级为 Body lifecycle 输入。
- 通过 EntityLifecycle 跳过 missing / PendingDestroy 的 edge、endpoint、body source 和 body。
- 通过 TransientEventWriter 产生 Body lifecycle events。
- 用 Unity TestFramework EditMode 测试覆盖创建、合并、拆分、PendingDestroy、Tree parent 不变和事件输出。

Non-Goals:

- 不删除 `RelationGroup` 或现有 rigid group cache。
- 不迁移 Presentation 到 Body cue；该工作由 `add-presentation-layer` 或后续 change 处理。
- 不实现完整 Body identity 迁移策略；第一版只保证可观察 lifecycle 事件和当前成员事实正确。
- 不实现 Motion Resolve、push chain、Body displacement request、Behavior VM resolver 或网络回滚。
- 不新增 EventBus、独立缓存管线、独立销毁路径或绕过 TickPipeline 的更新入口。

## Decisions

### Decision: Body 属于 Relation 域子模块

Body 的第一版输入来自 `BodySourceTag` 和 `RelationEdge + HardRelationTag`，其成员集合由 Relation Graph 当前可用事实维护。因此实现路径放在 Relation 文件夹中，文档中的 Body Path 保留为语义文档，但代码路径改指向 Relation 子模块。

Alternatives considered:

- 独立 `Domain/Body` 文件夹：语义清楚，但会让 Body lifecycle 看起来像和 Relation Graph 并行的权威路径，不符合当前用户要求。
- 复用 `RelationGroup`：实现最少，但会继续把旧 cache 当执行集合，无法表达单体 Body 和 lifecycle events。

### Decision: 第一版使用显式 marker 和 tag component

第一版新增 `BodySourceTag` 表示实体需要被 Body lifecycle 纳入单体 Body 输入。Body 类型用 `SingleEntityBodyTag` 和 `HardBodyTag` 区分，不用共享 enum 或 bitmask。

理由：

- 符合现有 relation tag 组件风格。
- 保持 ECS unmanaged component 简单。
- 后续 Pushable、Contact、Rope、Circuit 可以用独立 marker 或 data component 扩展，不污染同一个字段。

### Decision: lifecycle 只在授权 tick 阶段且 dirty 存在时 reconcile

Body lifecycle system 运行在 Relation 域的 tick 末端或明确的 Relation Body 子阶段，只在 `TickPipelineEvent.Flags` 包含 `ActiveGameplay` 或 `Cleanup` 且存在 `BodyDirtyTag` 时更新。

理由：

- `RelationLifecycleSystem` 在 ActiveGameplay 创建 / retag / destroy relation request。
- `DeferredDestroySystem` 在 Cleanup 标记 PendingDestroy 并发送 destroy events。
- `RelationBodySourceDirtySystem` 在 TickEnd 检测 BodySource 覆盖不一致，负责把新增 BodySource 或旧 BodyMember 失效转成 `BodyDirtyTag`。
- Body 不能在普通 Unity frame 中偷偷改变成员事实。

### Decision: 第一版允许 dirty 驱动的 coarse reconcile，但必须保持当前事实正确

实现可以先采用 coarse rebuild / reconcile 策略，但 reconcile 必须由 `BodyDirtyTag` 驱动，从当前可用 `BodySourceTag` 和 `HardRelationTag` 连通分量推导目标 Body 集合。验收重点是当前 Body / BodyMember 事实正确、事件可观察、边界不被绕过。

必须保证：

```text
可用 BodySource 单体有 Body
HardRelationTag 连通分量形成 HardBody
HardRelationTag 移除或 PendingDestroy 后 Body 拆分
PendingDestroy source / endpoint / edge 不进入普通 Body
Tree parent 不改变
RelationEdge 不被 Body lifecycle 写入
GridPosition 不被 Body lifecycle 写入
```

## Risks / Trade-offs

- 风险：Body 和旧 `RelationGroup` 同时存在，短期会有两套派生视图。
  - 缓解：proposal 明确 `RelationGroup` 是旧缓存，Body 是后续作用单位；本 change 不让新系统继续消费 `RelationGroup`。
- 风险：完整 Body identity 迁移策略过早复杂化。
  - 缓解：第一版只做最小 lifecycle 和事件，不承诺跨 merge / split 的复杂状态继承。
- 风险：Presentation change 已经引用 Body 目标语义，但当前活跃任务尚未完成。
  - 缓解：本 change 只提供 domain Body lifecycle；Presentation 只作为相关依赖，不在本 change 中改表现系统。

## Migration Plan

1. 先在 Relation 文件夹下新增 Body 组件和 lifecycle 系统。
2. 保留现有 RelationGroup cache 和 Subject 组件，避免破坏当前 presentation cue。
3. 用 EditMode 测试锁定 Body lifecycle 行为。
4. 更新 Path 文档，把 Body 实现路径迁移到 Relation 子模块并维护双向依赖。
5. 后续独立 change 再迁移 BodyMember displacement、Presentation cue 和 Behavior resolver。

## Open Questions

- `BodySourceTag` 是否后续会被更具体的 `PushableTag` 替代？第一版按通用 BodySource 处理。
- Body merged / split event 是否需要携带完整 old/new body 列表？第一版先定义最小字段，后续 Behavior Result 回链时再扩展。

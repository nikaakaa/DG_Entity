# Change: 搭建 ECS 表现层

## Why

当前玩法事实已经具备 `GridPosition`、`RelationEdge` 和统一 transient event writer，Body lifecycle 将成为后续 push / force / move 的作用单位，但还没有一条正式的 ECS 表现链路承接实体渲染、可视化测试和后续 GPU instancing。

表现层需要从 ECS 权威事实投影出可渲染实体，并消费瞬时事件生成表现 cue；不能引入 GameObject 代理，也不能让表现层反向写领域事实。

## What Changes

- 新增 `presentation-layer` 能力，定义 ECS-to-ECS 表现投影边界。
- 新增表现源、表现节点、表现关系和表现 cue 的最小组件契约。
- 新增烘焙目录 / prefab catalog 契约：Authoring prefab 在 Baker 阶段转成 ECS 表现 prefab 或 archetype，运行时只实例化 ECS 表现实体。
- 明确第一版使用 Entities Graphics 兼容的共享 Mesh / Material 形状，为 GPU instancing 留出 per-instance 数据位置。
- 新增表现投影系统：从 `GridPosition` 和 `RelationEdge` 重建当前表现状态，并跳过 `PendingDestroy` 的普通可用事实。
- 新增表现事件桥接系统：从 domain displacement result、destroy lifecycle event 等 transient event 派生表现 cue。
- 不实现 UGUI，不实现完整动画系统，不新增 EventBus，不实现运行时手写 Mesh/Material 注册。

## Impact

- Affected specs: `presentation-layer`
- Related specs: `event-infrastructure`, `relation-graph`, `entity-lifecycle`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Presentation`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Presentation`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Authoring/Presentation`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Baker/Presentation`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 新增 `docs/Path/Presentation/presentation-layer-path.md`
  - 更新相关 Path 双向依赖

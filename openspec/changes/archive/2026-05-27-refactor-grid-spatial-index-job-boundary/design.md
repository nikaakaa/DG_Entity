# Design: Grid Spatial Index Job Boundary

## Context
GridSpatialIndex 是 Domain/Grid 的派生查询视图。当前系统语义正确，但实现把 ECS 事实读取、索引构建和容器发布混在一个 `SystemBase` 方法中。后续要接 Job / Burst，必须先有稳定的数据边界。

## Goals
- 保持现有 `GridSpatialIndexBuildSystem` 外部行为、查询 API 和 tick 快照语义。
- 把构建阶段拆成 job-ready 的输入记录和纯数据 builder。
- 减少每次 rebuild 的 persistent allocator 抖动。
- 为后续 `IJobChunk` / Burst 构建提供可测试 seam。

## Non-Goals
- 不实现 dirty chunk 增量 rebuild。
- 不实现 `ReadIndex / WriteIndex / Swap` 双缓冲。
- 不新增 terrain chunk、cell entity authority 或 AOI。
- 不让 GridSpatialIndex 写 `GridPosition` 或参与 movement / commit。
- 不要求本次立刻迁移到 `ISystem` 或 Burst job。

## Decisions
- Decision: 使用 `GridSpatialIndexBuildInput` 表达从 ECS fact 收集到的构建记录。
  - 原因：输入记录只包含 `Entity`、cell、layer、stable id、blocker 标记和 chunk/local cell 等 unmanaged 数据，后续可以直接由 Job 生产或消费。
- Decision: builder 只接收输入记录和目标 Native 容器，不直接访问 `EntityManager`。
  - 原因：测试和 Burst 迁移都需要把计算逻辑从 ECS 结构性访问中拆出来。
- Decision: 本次仍保留全量 rebuild。
  - 原因：dirty chunk 会改变失效边界，需要单独 OpenSpec；第一刀只收紧数据边界。
- Decision: 容器发布阶段复用容量并 clear，而不是每次 dispose / new。
  - 原因：保持现有持久容器生命周期，同时减少 rebuild 的 allocator 抖动。

## Data Flow
```text
TickPipelineEvent(ActiveGameplay | Commit | Cleanup)
-> collect ECS Grid facts
-> GridSpatialIndexBuildInput[]
-> GridSpatialIndexBuilder.Build(inputs, containers)
-> update GridSpatialIndexState
-> existing read-only query API
```

## Risks / Trade-offs
- 风险：拆出 builder 后测试可能只覆盖 builder，不覆盖系统 collect 阶段。
  - 缓解：保留现有系统级 EditMode 测试，并新增 builder 级测试。
- 风险：容器复用如果 capacity 不足，会产生数据丢失或异常。
  - 缓解：封装 `EnsureCapacity` / `ClearContainers`，测试小容量到大容量 rebuild。
- 风险：为后续 Job 做准备时过早抽象。
  - 缓解：只提取当前实现已经需要的输入记录和 builder，不新增配置 registry 或并行调度层。

## Open Questions
- 无。本 change 范围限定为 job-ready 数据边界，不改变索引语义。

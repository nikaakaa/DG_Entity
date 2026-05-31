## Context

当前 profiler 显示 tick 高峰时：

```text
TickServiceSystemGroup ~26ms
BehaviorConsequenceResolveSystemGroup ~10ms
GameplayRelationUpdateSystemGroup ~8ms
RigidBodySourceDirtySystem ~4ms
```

上一轮派生索引 dirty gate 已减少无变化帧的 Graph / Grid rebuild，但 tick 发生时仍有基础 ECS 热路径噪音。代码中常见模式包括：

```text
OnUpdate 内 CreateEntityQuery + ToEntityArray + Dispose
helper 内重复创建 SimulationTick query
dirty marker helper 内每次创建 query
MovePush downstream 每个 blocker/source 查一次全量 PushRequest dedupe query
Relation Body dirty/lifecycle/index 多处重复创建相同泛型 query
```

这些问题不是最终算法瓶颈，但它们会让后续判断“是否需要局部 Body rebuild / request-level cache / jobify”变得不干净。

## Goals / Non-Goals

- Goals:
  - 缓存热路径系统中生命周期稳定的 `EntityQuery`。
  - 把 `SimulationTick` 读取从 helper 内 repeated query 改为系统级一次读取或缓存 query。
  - 把同一 update 内会多次使用的候选集合预收集一次，并复用。
  - 保持现有系统输出、事件、terminal、dirty marker 和权威事实不变。
  - 用 EditMode 测试证明行为不变，并用手动 profiler 验证 GC / query overhead 下降。
- Non-Goals:
  - 不做 Body 局部 rebuild。
  - 不把 Movement decider jobify。
  - 不调整系统顺序。
  - 不新增新的跨 tick 缓存或 long-lived derived authority。

## Decisions

### Decision: 先做 query hygiene，不混入算法语义

本 change 的性能收益来自减少重复查询创建、临时分配和重复枚举，不改变“哪些 entity 被处理”。如果某个系统仍因真实输入规模而重，后续再用独立 change 处理局部重建或数据结构。

### Decision: 缓存 query 但不缓存事实结果跨 tick

允许在 `OnCreate` 中缓存：

```text
TickPipelineEvent query
SimulationTick query
BodySourceTag<TScope> query
BodyTag<TScope> + BodyMember query
BodyDirtyTag<TScope> query
GraphEdge + TEdgeTag query
BehaviorMovementContribution query
BehaviorMovementSolveOutcome query
BehaviorRequest + BehaviorPushRequestDedupeKey query
```

不允许把 `ToEntityArray` 结果跨 update 保存为事实缓存。候选数组只在当前 `OnUpdate` 内使用并释放。

### Decision: MovePush downstream dedupe 先做单 update 预收集

当前 `TryFindEquivalentPushRequest` 可以在每个 source/blocker 组合里扫描所有 `BehaviorRequest + BehaviorPushRequestDedupeKey`。第一版改成 `OnUpdate` 或每个 blocked body 前收集一次候选 request，并传入 helper 做匹配。

这不改变 dedupe key，不改变 ready tick，不改变 causality sample，只减少重复全量扫描。

### Decision: Dirty marker helper 可以保留，但调用点应避免重复 query

`GraphIncidentIndexDirty.Mark/Clear` 和 `GridSpatialIndexDirty.Mark/Clear` 当前为方便性 helper。热路径系统如果已经持有 dirty query，可以用缓存 query 判断或清理；helper 可保留给测试 / 非热路径，但不应强迫每个热路径调用都新建 query。

## Risks / Trade-offs

- 风险：缓存 query 后忘记包含可选组件过滤，导致候选集合变化。
  - 缓解：每个改造系统配 EditMode 回归测试，先验证现有结果不变。
- 风险：为了减少查询创建而引入过早抽象。
  - 缓解：优先系统内私有字段，不新增跨模块 query service。
- 风险：MovePush dedupe 预收集候选后，同一 update 新创建的 PushRequest 没有被后续 source 看见。
  - 缓解：如果预收集发生在整个 update 开头，则新建 request 需要同步加入当前候选列表；或者把预收集范围放在每个 blocked body，并在新建后追加到本地候选。

## Migration Plan

1. 先改 Relation Body 的 query 缓存和 dirty marker query 复用。
2. 再改 Movement consequence 的 tick query、candidate query 和 dedupe 预收集。
3. 最后清理 Graph / Grid dirty helper 的热路径重复 query。
4. 跑相关 EditMode 测试和 profiler 手动对比。

## Open Questions

- MovePush downstream dedupe 候选预收集是按 `OnUpdate` 全局一次，还是按 blocked body 一次？建议全局一次并在新建 PushRequest 后追加到当前候选列表。
- `GraphIncidentIndexDirty` / `GridSpatialIndexDirty` helper 是否保留现状只用于非热路径？建议保留，避免测试和外部调用点被迫知道 query 细节。

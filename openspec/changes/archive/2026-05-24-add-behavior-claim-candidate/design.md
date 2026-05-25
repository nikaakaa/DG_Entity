## Context

现有行为链已经是：

```text
BehaviorProgramRuntime
-> BehaviorRequest
-> Behavior Propagation Resolver
-> BehaviorResolveResult / BehaviorResolvedBody / BehaviorResolvedMember / BehaviorResolvedEdge
-> BehaviorRequestResultLifecycle
```

resolver 的输出仍是“解析视图”，不是“资源锁视图”。claim candidate 的职责是把解析视图转换为可仲裁的资源占用意图。

## Goals / Non-Goals

Goals:

- 定义 claim candidate 数据边界。
- 复用原 `BehaviorRequest` entity 承载候选，不新增分裂输出路径。
- 把 resolver 的 body / member / edge 候选映射到具体资源锁候选。
- 保持 candidate 可排序、可追踪、可测试。
- 失败统一交给 request-result lifecycle。

Non-Goals:

- 不做最终 arbitration winner。
- 不做 motion resolve。
- 不做 commit。
- 不做 tag gate / interrupt。
- 不新增独立 EventBus 或独立结果恢复路径。

## Decisions

### Decision: Claim candidate 只生成资源占用意图

claim candidate 只说明“这个 request 想占用什么资源”，不说明“它赢了”。第一版资源类型收敛为：

```text
ActionSlot
MotionSlot
GridCell
RotationSlot
TagWrite
```

### Decision: Resolver 和 Claim 分层

resolver 输出的是 Relation / Body 解析视图；claim candidate 输出的是仲裁资源视图。新增资源类型时优先扩展 claim candidate 映射，不回头污染 resolver strategy。

### Decision: Candidate 必须可稳定排序

candidate 至少携带：

```text
RequestId
Priority
CreatedTick
ResourceKind
ResourceEntity 或 ResourceCell
StableEntityId / fallback sequence
```

排序只能依赖显式字段，不能依赖 ECS query 顺序。

## Risks / Trade-offs

- Trade-off: 多一层数据转换。收益是 resolver、arbitration、motion resolve 的语义不互相污染。
- Risk: candidate 粒度过粗会让后续 arbitration 失真。缓解：第一版只映射明确资源，复杂共享/合并规则留给后续 OpenSpec。

## Migration Plan

1. 定义 claim candidate 组件 / buffer 和资源种类。
2. 从现有 resolver 输出生成 candidate。
3. 对无法映射的已成功 resolve request 标记 `ClaimFailed` terminal。
4. 增加稳定排序字段和测试。
5. 更新 Goal / Path 文档。

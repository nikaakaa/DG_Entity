## Context

Relation Graph 的权威事实是 `RelationEdge + RelationKind + RelationFlags`。图遍历如果每次扫描全世界 edge，会让后续行为传播、外部关系清理和缓存重建都依赖低效查询。

当前目标是先建立图的邻接结构，不实现任何行为语义。

## Goals / Non-Goals

- Goals:
  - 为每个 endpoint 派生它连接的 relation edge 列表。
  - 让索引可丢弃、可重建，不成为权威事实。
  - 让 PendingDestroy 状态下的 edge / endpoint 从可用图中消失。
  - 保持 relation edge 默认无向，端点顺序只作为元数据。
- Non-Goals:
  - 不实现 graph traversal helper。
  - 不实现 behavior intent / resolver。
  - 不生成 group entity。
  - 不把 Composite tree 迁移成 RelationEdge。

## Decisions

- Decision: `RelationIncidentEdge` 是 endpoint entity 上的 dynamic buffer。
  - Reason: 从任意实体出发查相邻边是图遍历的基本操作，buffer 比扫描全世界 edge 更适合后续 resolver。
- Decision: 第一版索引使用重建式系统。
  - Reason: 增量维护需要处理 edge 创建、删除、PendingDestroy、endpoint 销毁等多种分支；重建式更小、更容易测试。
- Decision: 索引系统运行在 `TickEndSystemGroup`。
  - Reason: Relation lifecycle 在 Domain 阶段创建/请求删除 edge，DeferredDestroy 在 Commit 阶段标记 PendingDestroy。TickEnd 能看到本次管线后的最终可用关系。
- Decision: `Directed` 改名为 `OrderedEndpoints`。
  - Reason: A/B 的顺序不等于所有 resolver 都只能 A -> B 传播。方向解释属于行为意图和 resolver。
- Decision: 默认拒绝自环 edge。
  - Reason: 自环多数是错误，容易让遍历和缓存产生无意义输入；需要自作用效果时应由业务状态表达。

## Risks / Trade-offs

- 重建式索引在 edge 数量很大时会有成本；后续有性能数据后再改增量维护。
- `OrderedEndpoints` 改名会影响当前 `RelationFlagBits.Directed` 测试和文档；这是语义澄清，不改变现有 edge 的默认无向性质。

## Open Questions

- 后续 graph traversal 是否需要多个 traversal mode，本变更不决策。
- Structure edge 是否迁移出 Composite tree，本变更不决策。

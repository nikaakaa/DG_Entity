## Context

当前 Body 热路径已经经历三轮收窄：

```text
query hygiene
-> dirty source gate
-> affected set local reconcile
```

但 profiler 里 tick 高峰仍可能来自三块剩余成本：

```text
RigidBodySourceDirtySystem
RigidBodyLifecycleSystem 的 edge scan
RigidBodyMemberOwnerIndexSystem 的 full rebuild
```

如果继续只修其中一个，下一次 profiler 很可能只是把峰值挪到另一个 Body 派生环节。因此本 change 把 Body 派生 hot path 作为一个完整切片处理。

## Goals / Non-Goals

- Goals:
  - 取消普通 ActiveGameplay tick 中的自动 source/body coverage 全量审计。
  - 让 debug / 测试兼容修复改走正式 Relation Protocol、显式 affected set helper，或直接构造 dirty-only fallback，不新增 runtime repair 入口。
  - 让 Body lifecycle 使用 `GraphIncidentEdge` 做邻接遍历，避免每次 local reconcile 扫全部 scope edge。
  - 让 owner index 有 affected set 时只 patch affected member / body。
  - 保留 dirty-only fallback，避免漏标或旧调试路径导致 silent stale。
  - 用 EditMode 测试锁定 source command、graph create / retag / destroy、cleanup destroy、split / merge、resolver 读取结果。
- Non-Goals:
  - 不新增长期 Graph adjacency cache 或 Body connectivity cache。
  - 不新增分帧调度器。
  - 不改变 Graph authority、Relation Protocol 写入口或 Body scope 语义。
  - 不优化 Behavior consequence 组。

## Hypotheses

1. 如果 `RigidBodySourceDirtySystem` 是剩余高峰主要来源，那么移除普通 tick 的 source/body coverage 全量扫描后，稳定 ActiveGameplay tick 中该系统耗时会接近空查询成本。
2. 如果 owner index full rebuild 是剩余高峰主要来源，那么 local reconcile 后只 patch affected owner index 会让单连接增删成本不再随全场 Body 数量线性增长。
3. 如果 Body lifecycle edge scan 是剩余高峰主要来源，那么改用 endpoint incident adjacency 后，单个 affected body 的 reconcile 成本会随 affected neighborhood 的边数增长，而不是随全场 edge 总数增长。
4. 如果峰值仍主要在 `BehaviorConsequenceResolveSystemGroup`，那说明 Body 派生层已经收口，下一轮应该转向 movement / downstream request，而不是继续抠 Body。

## Decisions

### Decision: SourceDirty 不再承担 runtime repair

正式路径里，source membership 的变化已经由 Relation Protocol source command 写入：

```text
BodySourceDeclareRequest<TScope>
BodySourceRevokeRequest<TScope>
BodySourceGrant<TScope> resolution
```

这些入口会同时写 `BodyDirtyTag<TScope>` 和 affected set。继续每个 ActiveGameplay tick 扫所有 source / body coverage，是为了兼容直接写 `BodySourceTag<TScope>` 的旧测试和 debug 修复；它不应该留在正式 hot path。

本 change 不新增 `BodyCoverageRepairRequest<TScope>` 或其它 runtime repair request。旧测试、debug fixture 或诊断代码如果需要构造不完整 Body 状态，只能使用下面三种方式之一：

```text
Relation Protocol / source command 正式入口
测试 helper 显式构造 Body affected set
测试或内部诊断直接构造 BodyDirtyTag<TScope> 触发既有 full fallback
```

因此 `ScopedBodySourceDirtySystem<TScope>` 的长期角色应收敛为无自动审计的兼容壳，或在确认没有正式引用后删除 concrete source dirty systems。它不能成为新的 runtime repair 路径。


### Decision: Body lifecycle 读取 GraphIncidentEdge，不新建 Body 邻接 cache

`GraphIncidentEdge` 已经是 Graph 模块维护的 endpoint incident 派生索引。Body lifecycle 可以把它当作只读邻接入口：

```text
candidate source
-> GraphIncidentEdge buffer
-> GraphEdge entity
-> verify GraphEdge + TEdgeTag + availability + source qualification
-> enqueue opposite endpoint
```

这不是新的 authority cache。Graph authority 仍是 `GraphEdge + edge semantic tag`，Body 每次读取 incident edge 后都必须重新验证当前 edge fact、edge tag 和 EntityLifecycle。

### Decision: Body lifecycle 排在 GraphIncidentIndexBuildSystem 后

为了让同 tick 新建 edge 能被 Body merge 看到，顺序应变成：

```text
Body graph dirty bridge
-> GraphLifecycleSystem
-> GraphIncidentIndexBuildSystem
-> Body lifecycle
-> Body owner index patch
```

Retag 不需要重建 incident index，因为 endpoints 不变；Body 读取 incident edge 后会验证当前 edge tag。Destroy request 在 ActiveGameplay 只创建 `DestroyRequest`，真正 PendingDestroy 在 Cleanup；Body split 仍由 cleanup destroy dirty 和下一次授权 lifecycle 消费。

### Decision: Owner index 用 affected set patch，dirty-only fallback 保留

Body lifecycle 在 reconcile 时知道旧成员和新成员，因此它是记录 owner index delta 的最佳位置。但 `BodyMemberOwner<TScope>` 的写入仍交给 owner index system，避免 lifecycle 与 index system 同时成为 owner index writer。

新增 owner index affected set 的语义：

```text
BodyOwnerIndexAffectedBody<TScope>
BodyOwnerIndexAffectedMember<TScope>
```

实现名称可按现有组件命名调整，但语义必须是：

```text
affected member：需要移除旧 owner 或重新设置 owner 的成员
affected body：当前可用 members 需要写 owner 的 body
```

Owner index system 规则：

```text
有 owner affected set -> 只 patch affected members / bodies
只有 BodyMemberOwnerIndexDirtyTag<TScope> 没有 affected set -> full rebuild fallback
patch 后清理 dirty tag 和 owner affected set
```

### Decision: Full fallback 留着，但不作为普通热路径

两个 fallback 仍保留：

```text
BodyDirtyTag<TScope> without Body affected set -> full Body reconcile
BodyMemberOwnerIndexDirtyTag<TScope> without owner affected set -> full owner index rebuild
```

这些 fallback 保护测试 helper、内部诊断和未来漏接入口。正式 Relation Protocol / graph request / destroy event 路径必须提供 affected set。

## Proposed Flow

正常 source declare：

```text
BodySourceDeclareRequest<TScope>
-> source command writes BodySourceTag<TScope>
-> writes BodyDirtyTag<TScope>
-> writes BodyAffectedSource<TScope>
-> lifecycle local reconcile
-> lifecycle records owner index affected body/member
-> owner index patches only affected members
```

正常 graph create：

```text
GraphCreateRequest + TEdgeTag
-> Body graph dirty bridge records affected endpoints / old bodies
-> GraphLifecycleSystem creates GraphEdge + TEdgeTag and marks GraphIncidentIndexDirtyTag
-> GraphIncidentIndexBuildSystem rebuilds incident buffers
-> Body lifecycle reads GraphIncidentEdge from affected endpoints
-> affected connected component merges
-> owner index patch updates changed members
```

Retag removing scope edge:

```text
GraphRetagRequest removes TEdgeTag
-> Body graph dirty bridge records affected edge / endpoints / old body
-> GraphLifecycleSystem updates edge tags
-> incident buffer remains valid because endpoints did not change
-> Body lifecycle reads incident buffer but rejects edge without TEdgeTag
-> old body splits if needed
-> owner index patch updates changed members
```

## Risks / Trade-offs

- 风险：直接写 `BodySourceTag<TScope>` 的旧测试不再被自动 coverage scan 修复。
  - 缓解：更新测试 helper 走 Relation Protocol、显式 affected set helper，或 dirty-only fallback；不新增 runtime repair path。
- 风险：`GraphIncidentEdge` 顺序不对会导致同 tick create edge 后 Body 看不到新邻接。
  - 缓解：明确系统顺序并增加 group-level MovePush / graph create 同 tick merge 测试。
- 风险：owner index patch 漏记录 removed member 会留下 stale owner。
  - 缓解：Body lifecycle 在 patch 前记录旧成员、patch 后记录新成员；split / retire / revoke / destroy 都加 EditMode 测试。
- 风险：full fallback 仍可能被测试或内部诊断触发并产生高峰。
  - 缓解：fallback 不在普通 tick 自动触发；手动 profiler 单独区分 fallback 与正式 gameplay 输入。

## Migration Plan

1. 增加 owner-index affected set 组件。
2. 移除或停用 source dirty 的自动 source/body coverage 扫描，不新增 repair request。
3. 调整 concrete Body lifecycle 系统顺序，确保 lifecycle 晚于 `GraphIncidentIndexBuildSystem`。
4. 把 local / full reconcile 的 edge 读取改为从 `GraphIncidentEdge` 出发，并验证当前 edge facts。
5. 在 lifecycle patch / create / retire Body 时记录 owner index affected body/member。
6. 修改 owner index system，优先 patch affected set，缺少 affected set 时 fallback full rebuild。
7. 更新测试 helper、Path 文档和 profiler 手动验证步骤。

## Open Questions

- Owner index affected set 的组件名采用 `BodyOwnerIndexAffected*` 还是 `BodyMemberOwnerAffected*`？建议实现阶段按现有 `BodyMemberOwnerIndexDirtyTag<TScope>` 命名靠拢。

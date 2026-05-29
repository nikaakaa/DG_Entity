## Context

当前 `GraphIncidentIndexBuildSystem` 和 `GridSpatialIndexBuildSystem` 都是派生索引 rebuild 系统。它们不持有权威事实，但会在授权 tick 中清空并重建读视图。

Relation Body dirty 优化后，稳定帧不再因为空 Cleanup 或无变化 ActiveGameplay 全量审计 Body / Graph；但是派生索引层仍存在同类热路径：

```text
GraphIncidentIndexBuildSystem:
ActiveGameplay | Cleanup -> full rebuild

GridSpatialIndexBuildSystem:
ActiveGameplay | Commit | Cleanup -> full rebuild
```

Profiler 截图中的高峰落在主线程 `SimulationSystemGroup` 内，Render Thread 主要等待主线程提交命令，因此下一步应继续减少逻辑 tick 中不必要的全量派生索引工作。

## Goals / Non-Goals

- Goals:
  - 稳定 ActiveGameplay 中没有 graph edge 输入变化时，不重建 `GraphIncidentEdge`。
  - 空 Cleanup 中没有 graph edge / endpoint 可用性变化时，不重建 `GraphIncidentEdge`。
  - 稳定 ActiveGameplay / Commit 中没有 grid query 输入变化时，不重建 GridSpatialIndex。
  - 空 Cleanup 中没有 grid query entity 可用性变化时，不重建 GridSpatialIndex。
  - 保留两个索引 dirty 后的全量 rebuild 语义，先消除无变化重建成本。
  - 用 EditMode 测试锁定 dirty gate、rebuild 后清 dirty、稳定帧不重建、销毁事件仍触发重建。
- Non-Goals:
  - 不做局部 Graph incident endpoint patch。
  - 不做局部 Grid cell / chunk patch。
  - 不做 Body 局部 connected component rebuild。
  - 不改变 GraphLifecycleSystem 的权威写入职责。
  - 不改变 Commit / Movement / Resolver / Presentation 的 authority 边界。
  - 不新增事件分发路径或分帧调度器。

## Decisions

### Decision: 第一版使用 coarse dirty gate

本 change 只把 rebuild 从“授权阶段必跑”改为“授权阶段且 dirty 才跑”：

```text
dirty 不存在 -> 保留上一份索引快照
dirty 存在 -> 按当前规则全量 rebuild -> 清除 dirty
```

这样能先砍掉无变化帧成本，同时不引入局部增量的一致性风险。

### Decision: Graph incident dirty 来源属于 Graph 模块

`GraphIncidentEdge` 是 Graph 模块的派生读索引，因此 dirty gate 也放在 Graph 模块内。Graph lifecycle 在真实 create / destroy request 影响 Graph availability 时标记 incident index dirty。

```text
GraphCreateRequest 有效并创建 GraphEdge -> GraphIncidentIndexDirtyTag
GraphDestroyRequest 有效并为 edge 创建 DestroyRequest -> GraphIncidentIndexDirtyTag
EntityDestroyingEvent 指向 GraphEdge 或 graph endpoint -> GraphIncidentIndexDirtyTag
```

`GraphRetagRequest` 只改变 edge semantic tag，不改变 endpoint incident 关系；incident buffer 只存 edge entity 引用，resolver 读取 edge 时会再检查 edge tag。因此 retag 默认不标 incident dirty，除非后续引入按 tag 分桶的 incident index。

### Decision: Grid dirty 来源覆盖空间查询输入

GridSpatialIndex 输入来自：

```text
GridPosition
GridPresenceTag
GridBlockerTag
GridLayer
StableEntityId
EntityLifecycle availability
```

第一版允许用 coarse scan 检测这些输入相对上一版快照是否变化，然后只在变化时 rebuild。实现可以维护一个轻量的 `GridSpatialIndexInputFingerprint` 或等价版本记录；该记录是索引失效判断用的派生状态，不是权威位置来源。

长期更好的方案是让所有权威写入点显式标 dirty，例如 `BehaviorGridPositionCommitSystem` 在成功写 `GridPosition` 后标 dirty，debug spawn / editor / destroy 也标 dirty。但当前写入口分布较多，第一版可先用可测试的 coarse fingerprint，确保不引入未批准的并行写路径。

### Decision: Cleanup dirty 由真实可用性变化触发

默认 Cleanup 管线可以每 Unity update 出现，但空 Cleanup 不应触发派生索引全量重建。Cleanup 下合法的 dirty 来源是实体可用性变化：

```text
DestroyRequest
-> DeferredDestroySystem(Cleanup)
-> EntityDestroyingEvent / PendingDestroy
-> 影响 GraphEdge / endpoint 或 Grid query entity 时标记对应 index dirty
```

销毁事件本身仍由 `EntityLifecycle` / `DeferredDestroySystem` 产生，本 change 不改变销毁语义。

### Decision: 先不把 Body 增量 rebuild 混进本 change

Body 是 connected component materialization，不只是派生索引。edge 删除可能导致 split，source 删除可能导致多个 body 退役 / 创建，涉及 Body identity、Body event、resolver、movement subject body 和 presentation cue。

本 change 只处理 `GraphIncidentEdge` 和 GridSpatialIndex 这类派生读视图。Body affected component 局部 rebuild 需要独立 OpenSpec。

## Proposed Flow

Graph ActiveGameplay:

```text
GraphLifecycleSystem
-> 处理有效 GraphCreateRequest / GraphDestroyRequest
-> 写 GraphEdge 或 DestroyRequest
-> 写 GraphIncidentIndexDirtyTag
-> GraphIncidentIndexBuildSystem
-> dirty 存在时 full rebuild incident buffers
-> 清除 GraphIncidentIndexDirtyTag
```

Graph Cleanup:

```text
DeferredDestroySystem
-> EntityDestroyingEvent
-> Graph incident dirty source 检测到 GraphEdge 或 endpoint 可用性变化
-> GraphIncidentIndexDirtyTag
-> 下一次授权的 GraphIncidentIndexBuildSystem
-> full rebuild
-> 清除 dirty
```

当前 `GraphIncidentIndexBuildSystem` 位于 `TickServiceSystemGroup / GameplayRelationUpdateSystemGroup`，早于 `TickCommitSystemGroup` 中的 `DeferredDestroySystem` 和 `GraphIncidentIndexDirtyFromDestroySystem`。因此 Cleanup 中由 destroy event 产生的 dirty 不在同一条 Cleanup 管线内追加一次 post-destroy rebuild，而是保留给下一次授权 relation rebuild；如果后续需要同 Cleanup 后置刷新，需要独立 OpenSpec 调整顺序。

Grid:

```text
TickPipelineEvent(ActiveGameplay / Commit / Cleanup)
-> GridSpatialIndexDirtySystem 或 build system 内部 dirty check
-> 只有输入 fingerprint 变化或 dirty tag 存在时 rebuild
-> GridSpatialIndexBuildSystem full rebuild 当前快照
-> 更新 GridSpatialIndexState.Version / OccupantCount / CellCount / fingerprint
-> 清除 GridSpatialIndexDirtyTag
```

当前 `GridSpatialIndexBuildSystem` 位于 `TickServiceSystemGroup / GameplayRelationUpdateSystemGroup`，早于 `BehaviorCommitSystemGroup`。因此本 change 不新增 post-commit rebuild 路径；Commit 成功写入 `GridPosition` 后只标记 `GridSpatialIndexDirtyTag`，由下一次授权的 GridSpatialIndexBuildSystem 更新发布新快照。需要同 tick commit 后刷新空间索引时，应单独通过 OpenSpec 调整系统顺序或新增明确的 post-commit 派生快照阶段。

稳定帧：

```text
无 graph / grid / destroy 输入变化
-> incident index 不 rebuild
-> grid spatial index 不 rebuild
-> 旧快照继续作为 tick snapshot 被 resolver / movement 读取
```

## Risks / Trade-offs

- 风险：dirty 来源漏标会让索引快照 stale。
  - 缓解：第一版对 Grid 可用 fingerprint 兜底；Graph 针对 create / destroy / availability 变化写测试。
- 风险：Grid fingerprint 本身仍要扫描部分输入。
  - 缓解：fingerprint scan 比 full rebuild 少容器清空和写入成本；后续再把写入口显式 dirty 化。
- 风险：稳定帧保留旧快照可能让测试中直接改 ECS facts 后不 rebuild。
  - 缓解：测试 helper 需要显式触发 dirty 或验证 fingerprint 能识别改动；文档说明索引是派生快照。
- 风险：Graph retag 不标 incident dirty 可能被误解。
  - 缓解：spec 和 Path 明确 incident index 不按 tag 分桶，retag 不改变 endpoint incidence。

## Migration Plan

1. 补 EditMode 测试，先锁定稳定帧不重建和 dirty 后重建。
2. 增加 Graph incident index dirty tag 与标记入口。
3. 调整 `GraphIncidentIndexBuildSystem` 要求 dirty 才 rebuild，并在 rebuild 后清 dirty。
4. 增加 GridSpatialIndex dirty / fingerprint gate。
5. 调整 GridSpatialIndex 测试 helper，直接改输入的测试显式触发 dirty 或覆盖 fingerprint 变化。
6. 更新 Path 文档和 Tick cleanup 边界描述。
7. 通过 UnityMCP 跑相关 EditMode 测试，并用 MovePushDebug profiler 对比稳定帧和 full tick 峰值。

## Open Questions

- Grid 第一版是仅用显式 `GridSpatialIndexDirtyTag`，还是同时保留 fingerprint 兜底？建议使用 fingerprint 兜底，避免遗漏 debug/editor/test 直接写入点。
- Graph incident dirty tag 命名采用 `GraphIncidentIndexDirtyTag` 还是 `GraphIndexDirtyTag`？建议前者，避免和未来 Graph traversal / adjacency cache 混淆。

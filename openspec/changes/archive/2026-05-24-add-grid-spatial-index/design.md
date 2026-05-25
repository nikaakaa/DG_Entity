# Design: Grid Spatial Index

## Context

DG_Entity 是 2D 离散格玩法。后续会有大量实体移动、组合体多格运动、push chain、空岛 / 传送带 / 陷阱等 cell 级规则，以及未来 chunk / AOI / rollback。当前只有基础 Grid components，没有按坐标快速查 entity 的派生索引。

OOP 里的常见做法是：

```text
Dictionary<Cell, List<Entity>>
```

DOTS 里推荐把动态 entity 的空间事实放在 entity 上，把按 cell 查询的索引作为可重建视图：

```text
GridPosition / GridPresenceTag / GridBlockerTag / GridLayer
-> GridSpatialIndex
-> cell / chunk -> occupants
```

## Goals

- 能通过 2D world cell 快速查到该 cell 的 queryable entities。
- 能快速判断 cell 是否存在 blocker。
- 能按 chunk 查询局部 entity，为未来 chunk / AOI / dirty rebuild 留边界。
- 支持负坐标 chunk 计算。
- 保持索引为 tick 只读快照，不成为权威事实。
- 第一版保持实现简单，允许全量 rebuild，先锁语义和测试。

## Non-Goals

- 不做 terrain chunk 实现。
- 不做 dirty chunk 增量重建。
- 不做物理双缓冲实现要求；只要求索引在 resolver / motion 使用期间语义上只读。
- 不做 movement / placement / commit。
- 不做 `GridPresenceTag` 到 `GridQueryableTag` 的 rename。

## Decisions

### Decision: GridPosition 是权威空间事实

动态 entity 自己持有 `GridPosition`，而不是让 cell entity buffer 持有 occupants 作为权威。

理由：

```text
GridPosition 是单一事实来源
Commit / rollback / replay 更简单
索引损坏或回滚后可以从 facts 重建
避免 Entity 说在 A、Cell buffer 说在 B 的双真相
```

### Decision: GridSpatialIndex 是派生索引

GridSpatialIndex 只读 `GridPosition + GridPresenceTag` 构建。它可以丢弃、重建，不作为 motion / placement 的提交来源。

第一版推荐内部用：

```text
NativeParallelMultiHashMap<CellKey, GridOccupantRecord>
NativeParallelHashMap<CellKey, GridCellSummary>
```

外部 API 保持：

```text
GetEntitiesAt(cell)
HasAnyBlocker(cell)
GetBlockersAt(cell)
GetEntitiesInChunk(chunk)
```

第一版需要提供 `GetEntitiesInChunk(chunk)`，即使内部仍然全量 rebuild。chunk query 是后续 AOI、dirty chunk rebuild 和组合体局部查询的 API 预留。

第一版必须维护 cell summary：

```text
GridCellSummary
  CellKey
  OccupantCount
  BlockerCount
```

`HasAnyBlocker(cell)` 必须只读取 `GridCellSummary.BlockerCount`，不能枚举 occupants 再判断。大量占格 / 阻挡查询的热路径是 O(1)。

后续可替换为：

```text
chunked sorted arrays + CellSummary / CellRange
```

### Decision: GridPresenceTag 暂不改名

当前代码已有 `GridPresenceTag`。本 change 只正式定义它表示“参与空间查询”，不是“占用”。更准确的 `GridQueryableTag` 改名需要单独 OpenSpec，避免本 change 同时承担命名迁移和空间索引实现。

### Decision: tick 快照优先于实时维护

索引在 resolver / motion 阶段只读。Commit 写 `GridPosition` 后，下一次 rebuild 才让索引反映新位置。

第一版默认在 `TickEndSystemGroup` 重建索引，用阶段隔离表达快照语义：

```text
Resolve / Motion 读 index
Commit 写 facts
TickEnd 或下一次授权阶段 rebuild index
```

后续如需要同 tick 新旧索引共存，可升级为：

```text
ReadIndex / WriteIndex / Swap
```

### Decision: chunk key 从第一版进入契约

即使第一版内部用 hash map，也要提供 chunk key / local cell helper：

```text
chunkCoord = floorDiv(worldCell, ChunkSize)
localCell = worldCell - chunkCoord * ChunkSize
```

必须支持负坐标。第一版默认 `ChunkSize = 32`。

### Decision: queryable entity 必须有 StableEntityId

进入 GridSpatialIndex 的 `GridPresenceTag` entity 必须同时具备 `StableEntityId`。同 cell 查询结果按：

```text
GridLayer asc
StableEntityId asc
```

缺少 `GridLayer` 时默认 layer 为 `0`。缺少 `StableEntityId` 的 queryable entity 不进入索引，避免排序依赖 ECS query 顺序。后续如果需要临时非确定性对象，必须通过单独 proposal 明确它们不参与确定性玩法查询。

### Decision: 索引状态使用 singleton / state entity

第一版用明确的 singleton 或 state entity 承载 GridSpatialIndex 版本、设置和查询入口，方便 EditMode 测试和后续系统读取。内部存储后续可以替换为 job-friendly 容器，但外部查询契约保持稳定。

### Decision: HasAnyBlocker 第一版只看实体 blocker

`HasAnyBlocker(cell)` 第一版只读取 `GridBlockerTag` 派生出的 entity blocker，不读取 terrain blocker。普通地形阻挡留给后续 `GridTerrainChunk` capability。

`HasAnyBlocker(cell)` 使用 `GridCellSummary.BlockerCount > 0`。当 Motion Resolve 需要判断“是否存在外部 blocker”时，先读 summary：如果 `BlockerCount == 0` 直接通过；只有 `BlockerCount > 0` 时才枚举该 cell 的 blockers 并过滤 movingSet 自身成员。

### Decision: terrain chunk 只作为边界，不在本 change 实现

普通密集地形后续走：

```text
GridChunk entity + GridTerrainCell buffer
```

特殊地块、空岛块、传送带、陷阱等可以是：

```text
GridPosition + GridPresenceTag + 业务组件
```

本 change 只做动态 / 特殊 entity 的空间索引，不落地 terrain chunk。

## Query Complexity Target

第一版目标：

```text
BuildGridSpatialIndex = O(n)
GetEntitiesAt(cell) = average O(1 + k)
HasAnyBlocker(cell) = O(1)
GetBlockersAt(cell) = average O(1 + kb)
```

`k` / `kb` 是结果数量，不能低于输出本身。

最终优化目标：

```text
worldCell -> chunk -> localCell -> CellSummary -> range
```

坐标定位 O(1)，枚举结果 O(k)。

## Risks / Trade-offs

- 全量 rebuild 在实体很多但查询很少时可能浪费。
  - Mitigation: 第一版先锁语义；后续通过 dirty chunk rebuild 优化。
- `NativeParallelMultiHashMap` 同 cell 内排序不如 sorted arrays 自然。
  - Mitigation: query 返回前按 `GridLayer + StableEntityId` 稳定排序，或 build 时输出 sorted record；后续切换 sorted arrays。
- `GridPresenceTag` 名称容易被误解为“占用”。
  - Mitigation: spec 和 Path 明确语义，rename 单独提案。
- 缺少 `StableEntityId` 的 queryable entity 会被排除，可能让临时对象“看起来没进索引”。
  - Mitigation: 测试锁住该行为；创建 queryable gameplay entity 时必须补 StableEntityId。

## Open Questions

- 是否需要在 `GridSpatialIndex` build 时为缺少 `StableEntityId` 的 queryable entity 产生 debug trace。本 change 先只要求排除和测试，不新增 trace 路径。

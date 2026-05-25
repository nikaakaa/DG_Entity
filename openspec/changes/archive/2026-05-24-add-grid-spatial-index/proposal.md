# Change: Add Grid Spatial Index

## Why

当前项目已经有 `GridPosition`、`GridPresenceTag`、`GridBlockerTag` 和 `GridLayer`，但还没有正式的 Grid capability，也没有能按 cell / chunk 快速查询 entity 的空间索引。后续组合体、多格移动、push chain、blocker 检查和空岛 / 传送带等 2D 空间规则都不能依赖每次按 cell 扫描全图。

## What Changes

- 新增 `grid-spatial-index` capability，正式定义 Grid facts 与派生空间索引边界。
- 保留当前代码里的 `GridPresenceTag`，在本 change 中明确其语义是“参与空间查询”，不是“占用”；是否改名为 `GridQueryableTag` 留到单独 rename change。
- 新增 Grid spatial index 的组件 / 数据结构与 build/query API，用于从 `GridPosition + GridPresenceTag` 批量构建 `cell / chunk -> entity` 查询视图。
- 新增 `GridCellSummary`，记录 cell 的 occupant / blocker 计数，使大量 `HasAnyBlocker(cell)` 查询走 O(1) 摘要路径。
- 新增 chunk key / local cell 计算工具，要求支持负坐标的 floor-div 语义。
- 新增 tick 快照边界：Motion / Resolver 只读索引，Commit 后重建索引；索引不是权威事实。
- 要求进入 GridSpatialIndex 的 queryable entity 具备 `StableEntityId`，同 cell 查询结果按 `GridLayer`、`StableEntityId` 稳定排序。
- 新增 EditMode 测试覆盖同 cell 多 entity、blocker 过滤、PendingDestroy 过滤、稳定排序、负坐标 chunk 计算、快照重建和不写 `GridPosition`。
- 更新 Grid 相关 Path 文档和上下游依赖说明。

## Non-Goals

- 不实现 Grid terrain chunk / `GridTerrainCell`。
- 不实现 Motion Resolve、push、rebound、plan arbitration 或 commit。
- 不引入 cell entity 作为 occupants 权威容器。
- 不把 GridSpatialIndex 做成权威事实或长期不可丢弃缓存。
- 不在本 change 中重命名 `GridPresenceTag`。
- 不实现 dirty chunk 增量重建；第一版允许全量重建索引。
- 不让 terrain 参与 `HasAnyBlocker(cell)`；第一版 blocker 查询只看实体 `GridBlockerTag`。

## Impact

- Affected specs: `grid-spatial-index`
- Affected docs:
  - `docs/Goal/Domain/Grid/grid-spatial-index-goal.md`
  - `docs/Path/Domain/Grid/grid-spatial-index-path.md`
  - `docs/Goal/layered-implementation-roadmap.md`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`

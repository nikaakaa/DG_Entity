## 1. Proposal / Spec

- [x] 1.1 确认 `grid-spatial-index` 是新增 capability，不修改既有 specs。
- [x] 1.2 确认本 change 不实现 terrain chunk、motion resolve、commit 或 `GridPresenceTag` rename。
- [x] 1.3 校验 `proposal.md`、`design.md`、`tasks.md` 和 spec delta。

## 2. Grid Facts

- [x] 2.1 复核现有 `GridPosition`、`GridPresenceTag`、`GridBlockerTag`、`GridLayer` 组件位置。
- [x] 2.2 如缺少 Runtime / RunTime 镜像文件，同步现有 Grid 组件文件。
- [x] 2.3 不新增 `GridQueryableTag`，只在文档和 spec 中明确 `GridPresenceTag` 的查询语义。
- [x] 2.4 确认 Grid 组件保持 unmanaged component 约束。

## 3. Chunk Key / Cell Key

- [x] 3.1 新增 cell key / chunk key 数据结构或 helper。
- [x] 3.2 实现 `ChunkSize = 32` 的默认设置入口。
- [x] 3.3 实现正坐标 world cell 到 chunk/local cell 的转换。
- [x] 3.4 实现负坐标 world cell 到 chunk/local cell 的 floor-div 转换。
- [x] 3.5 确认 local cell 落在 `[0, ChunkSize)` 范围。

## 4. Spatial Index Data Shape

- [x] 4.1 新增 `GridOccupantRecord`，记录 entity、cell、chunk、layer、stable id 和 blocker flag。
- [x] 4.2 新增 `GridCellSummary`，记录 cell 的 occupant count 和 blocker count。
- [x] 4.3 新增 GridSpatialIndex 持有者或索引状态组件。
- [x] 4.4 新增 cell -> occupant 的索引数据结构。
- [x] 4.5 新增 cell -> summary 的索引数据结构。
- [x] 4.6 新增 query API：按 cell 枚举 occupants。
- [x] 4.7 新增 query API：按 cell 判断是否有 blocker，并只读取 `GridCellSummary.BlockerCount`。
- [x] 4.8 新增 query API：按 cell 枚举 blockers。
- [x] 4.9 新增 query API：按 chunk 枚举 occupants。

## 5. Build System

- [x] 5.1 新增 `GridSpatialIndexBuildSystem`。
- [x] 5.2 Build system 只读取 `GridPosition + GridPresenceTag`。
- [x] 5.3 Build system 跳过缺少 `GridPresenceTag` 的 entity。
- [x] 5.4 Build system 通过 `EntityLifecycle.CanUse` 跳过 PendingDestroy / 不可用 entity。
- [x] 5.5 Build system 读取可选 `GridLayer`，缺失时使用默认层。
- [x] 5.6 Build system 要求 `StableEntityId`，缺失 `StableEntityId` 的 queryable entity 不进入索引。
- [x] 5.7 Build system 默认在 `TickEndSystemGroup` 且只在授权 TickPipelineEvent 阶段 rebuild。
- [x] 5.8 Build system 不写 `GridPosition`。
- [x] 5.9 Build system 不处理 move / push / commit。

## 6. Ordering / Snapshot Semantics

- [x] 6.1 同 cell 查询结果按 `GridLayer` 小值优先排序。
- [x] 6.2 同 layer 查询结果按 `StableEntityId` 小值优先排序。
- [x] 6.3 缺少 `GridLayer` 的 queryable entity 默认使用 layer 0。
- [x] 6.4 索引 rebuild 前，查询仍反映旧快照。
- [x] 6.5 Commit / 外部系统修改 `GridPosition` 后，必须 rebuild 索引才可见。

## 7. EditMode Tests

- [x] 7.1 新增 `GridSpatialIndexTests.cs`。
- [x] 7.2 测试 `GridSpatialIndex_GetEntitiesAtCellReturnsOnlyMatchingCell`。
- [x] 7.3 测试 `GridSpatialIndex_DoesNotIncludeNonPresenceEntity`。
- [x] 7.4 测试 `GridSpatialIndex_DoesNotIncludePendingDestroyEntity`。
- [x] 7.5 测试 `GridSpatialIndex_BlockerRequiresPresenceEntity`。
- [x] 7.6 测试 `GridSpatialIndex_AllowsMultipleEntitiesInSameCell`。
- [x] 7.7 测试 `GridSpatialIndex_SortsByLayerThenStableEntityId`。
- [x] 7.8 测试 `GridSpatialIndex_MissingStableEntityIdIsExcluded`。
- [x] 7.9 测试 `GridSpatialIndex_MissingGridLayerUsesZero`。
- [x] 7.10 测试 `GridSpatialIndex_NegativeCellUsesFloorDivChunk`。
- [x] 7.11 测试 `GridSpatialIndex_GetEntitiesInChunkReturnsChunkOccupants`。
- [x] 7.12 测试 `GridSpatialIndex_HasAnyBlockerUsesCellSummary`。
- [x] 7.13 测试 `GridSpatialIndex_CellSummaryCountsOccupantsAndBlockers`。
- [x] 7.14 测试 `GridSpatialIndex_RebuildProducesTickSnapshot`。
- [x] 7.15 测试 `GridSpatialIndex_DoesNotWriteGridPosition`。
- [x] 7.16 测试无授权 TickPipelineEvent 时不 rebuild 或不消费 pending rebuild。

## 8. Docs

- [x] 8.1 更新 `docs/Path/Domain/Grid/grid-spatial-index-path.md`，记录实际代码路径、组件、系统和测试。
- [x] 8.2 检查 `docs/Path/Infrastructure/Tick/simulation-tick-path.md` 是否需要补充 GridSpatialIndex build 阶段。
- [x] 8.3 检查 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 是否需要说明后续 Motion Resolve 读取 GridSpatialIndex。
- [x] 8.4 运行 Path 依赖一致性检查。

## 9. Validation

- [x] 9.1 运行 `openspec validate add-grid-spatial-index --strict --no-interactive`。
- [x] 9.2 运行相关 Unity EditMode 测试。
- [x] 9.3 如果本地无法运行 Unity 测试，记录原因和用户手动运行步骤。

## 10. Manual End-to-End Verification

- [x] 10.1 在测试 world 中创建角色、传送带和空岛块三个 entity。
- [x] 10.2 三者都添加 `GridPosition + GridPresenceTag`。
- [x] 10.3 只给角色添加 `GridBlockerTag`。
- [x] 10.4 重建 GridSpatialIndex。
- [x] 10.5 按 cell 查询，确认三者都能被返回。
- [x] 10.6 查询 blocker，确认只有角色阻挡。
- [x] 10.7 修改角色 `GridPosition` 后，在索引重建前确认旧快照不变。
- [x] 10.8 重建索引后确认新 cell 能查询到角色。


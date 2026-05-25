# Grid 空间索引目标

## 目标

Grid 模块负责 2D 离散格世界里的空间事实、地形事实边界和空间查询视图。

它要解决：

```text
entity 自己在哪个 cell
哪些 entity 会被按坐标查询到
哪些 entity 会阻挡运动
普通密集地形放在哪里
空岛块、传送带、陷阱等特殊地块如何表达
行为后果求解如何用 O(1 + k) 的方式按 cell 查局部候选
```

这里的 `k` 是目标 cell 内实际返回的 entity 数量。查询不能每次扫描全图。

## 核心结论

推荐边界：

```text
动态实体空间 = entity 上的权威事实
普通密集地形 = chunk entity + cell buffer 的权威事实
空间查找 = 从权威事实批量构建的派生索引
```

GridSpatialIndex 是当前 tick 的只读空间快照，不是权威事实。

## 权威事实

动态 entity 的空间事实：

```csharp
public struct GridPosition : IComponentData
{
    public int2 Value;
}

public struct GridQueryableTag : IComponentData
{
}

public struct GridBlockerTag : IComponentData
{
}

public struct GridLayer : IComponentData
{
    public int Value;
}
```

当前代码里已有 `GridPresenceTag`，目标语义上它应被理解为 `GridQueryableTag`：参与空间查询，而不是占用格子。后续如果需要改名，必须通过 OpenSpec 做命名迁移。

普通密集地形的空间事实：

```text
GridChunk entity
GridChunkCoord
GridTerrainCell buffer
```

`GridTerrainCell` 表达基础地形，例如普通地面、水、虚空、move cost、terrain flags 和允许进入的 actor mask。

特殊地块或有独立生命周期的空间对象仍是普通 entity：

```text
空岛块 = GridPosition + GridQueryableTag + TerrainProvider
传送带 = GridPosition + GridQueryableTag + ConveyorDirection
陷阱 = GridPosition + GridQueryableTag + CellEffect
角色 = GridPosition + GridQueryableTag + GridBlockerTag + ActorKind
```

传送带、陷阱和地面效果可以参与空间查询但不阻挡移动。

## 派生索引

GridSpatialIndex 从当前可用的 Grid facts 批量构建：

```text
GridPosition + GridQueryableTag
-> GridSpatialIndex
-> cell / chunk -> entities
```

查询目标：

```text
GetEntitiesAt(cell) = O(1 + k)
HasAnyBlocker(cell) = O(1)
GetBlockersAt(cell) = O(1 + kb)
GetEntitiesInChunk(chunk) = O(1 + kc)
```

其中 `kb` 是 blocker 数量，`kc` 是 chunk 内返回数量。

第一版可以用 `NativeParallelMultiHashMap<CellKey, GridOccupantRecord>` 实现。后续高性能形态是 chunked sorted arrays + cell summary / range：

```text
worldCell
-> chunkCoord + localCell
-> chunk record
-> localCell summary
-> occupant range / blocker range
```

## Tick 快照规则

GridSpatialIndex 是 tick 快照。

推荐流程：

```text
Tick N 开始
-> GridSpatialIndex 表示当前 GridPosition 快照
-> Resolver / 行为后果求解只读 GridSpatialIndex
-> Plan Arbitration 决定最终计划
-> Commit 统一写 GridPosition
-> TickEnd 或下一次授权管线重建 GridSpatialIndex
```

行为后果求解过程中不能实时修改 GridSpatialIndex。Commit 才能写 `GridPosition`。GridSpatialIndex 重建后才表示新位置。

实现可以先做阶段隔离；后续为了 Job 并行和读写隔离，可以升级为物理双缓冲：

```text
ReadIndex
WriteIndex
Swap
```

## 地形与阻挡

地形阻挡和实体阻挡分开：

```text
地形阻挡 = GridTerrainCell / TerrainProvider
实体阻挡 = GridBlockerTag
```

行为后果求解 / Placement 需要综合判断：

```text
1. chunk terrain 是否允许 actor kind 进入
2. cell 上是否有 TerrainProvider entity 覆盖或补充地形
3. cell 上是否有外部 GridBlockerTag entity
4. cell 上是否有 CellEffect，例如传送带、陷阱、加速带
```

“只有某类 entity 能进入普通地块”属于规则层读取 `ActorKind / MoveKind` 与 `TerrainAllowedMask` 后做判断，不写死在 Grid 索引里。

## 组合体与多格运动

第一版不需要单个 entity 持有多 cell footprint。多格组合体由多个 member entity 各自持有 `GridPosition` 表达。

行为后果求解面对组合体时：

```text
1. 展开 BodyMember 得到 movingSet
2. 计算 targetCells 并去重
3. 对每个 targetCell 查 GridSpatialIndex
4. blockerCount 为 0 时直接通过实体阻挡检查
5. blockerCount 大于 0 时只枚举该 cell 的 blockers
6. blocker 属于 movingSet 时忽略自身旧格，否则作为外部阻挡或 push candidate
```

因此组合体移动检查目标复杂度应接近：

```text
O(target cell 数量 + 命中 cell 的局部候选数量)
```

不能退化成按目标 cell 扫描全图。

## Chunk

Grid 使用世界 cell 坐标作为权威坐标。

推荐 chunk 计算：

```text
chunkCoord = floorDiv(worldCell, ChunkSize)
localCell = worldCell - chunkCoord * ChunkSize
```

必须支持负坐标，不能依赖 C# 整数除法的向零截断。

第一版推荐 `ChunkSize = 32`，后续如需调参应通过 OpenSpec 明确影响范围。

## 设计边界

```text
cell 默认不是 entity，只是 int2 坐标
chunk 可以是 entity，用于地形、AOI、dirty、snapshot 和生命周期
特殊地块可以是 entity，用于独立生命周期、行为、可破坏、可连接或可查询对象
GridSpatialIndex 不是权威来源，可以丢弃并重建
GridSpatialIndex 不负责运动合法性，只提供局部候选
Grid 系统不写 GridPosition 的运动结果
Commit 或具体规则系统才写 GridPosition / terrain 变更事实
Resolver / 行为后果求解 / Cache 不能把派生索引当成事实来源
```

## DoD

```text
可以通过 world cell 快速查询 queryable entities
同一 cell 可以有多个 queryable entity
GridBlockerTag 只在同时有 GridPosition + GridQueryableTag 时参与阻挡索引
GridLayer + StableEntityId 提供稳定排序
PendingDestroy / 不可用 entity 不进入索引
索引查询不按 cell 扫描全图
索引在行为后果求解期间只读
普通地形和动态 entity 占用事实分离
空岛块、传送带、陷阱等可作为 queryable entity 表达
chunk 计算支持负坐标
```

## 自动测试范围

```text
GridSpatialIndex_GetEntitiesAtCellReturnsOnlyMatchingCell
GridSpatialIndex_DoesNotIncludeNonQueryableEntity
GridSpatialIndex_DoesNotIncludePendingDestroyEntity
GridSpatialIndex_BlockerRequiresQueryableEntity
GridSpatialIndex_AllowsMultipleEntitiesInSameCell
GridSpatialIndex_SortsByLayerThenStableEntityId
GridSpatialIndex_NegativeCellUsesFloorDivChunk
GridSpatialIndex_RebuildProducesTickSnapshot
GridSpatialIndex_DoesNotWriteGridPosition
```

后续地形 chunk 测试：

```text
GridTerrainChunk_ReadsTerrainByWorldCell
GridTerrainChunk_SupportsNegativeChunkCoord
GridTerrainChunk_AllowedMaskControlsPlacementRule
GridTerrainProviderEntity_OverridesOrModifiesBaseTerrain
```

## 手动端到端验证

手动验证不替代自动测试。

```text
1. 在测试 world 中创建两个同 cell 的 queryable entity，一个 blocker，一个传送带 entity。
2. 重建 GridSpatialIndex。
3. 按 cell 查询，确认两个 entity 都能被返回。
4. 查询 blocker，确认只返回带 GridBlockerTag 的 entity。
5. 移除传送带的 GridBlockerTag 后确认它仍可查询但不阻挡。
6. 创建负坐标 cell 的 entity，确认 chunk/local cell 计算正确。
7. 修改 entity 的 GridPosition 后，在索引重建前确认旧快照不变；重建后确认新位置可查。
```

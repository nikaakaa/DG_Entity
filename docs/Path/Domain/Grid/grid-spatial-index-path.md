# Grid 空间索引路径

## 目的

Grid 是 Domain 层的 2D 离散空间模块。

当前已经实现基础 Grid 事实组件与 `GridSpatialIndexBuildSystem`。GridSpatialIndex 从 `GridPosition + GridPresenceTag` 收集 job-ready build input，并用 `GridSpatialIndexInputFingerprint` / `GridSpatialIndexDirtyTag` 判断快照是否失效；只有输入变化或显式 dirty 时，才由纯数据 builder 批量重建 cell / chunk 查询视图，并提供同 cell occupant、blocker、summary 和 chunk occupant 查询。

GridSpatialIndex 是可丢弃、可重建的派生快照，不是权威空间事实。权威位置仍只在 entity 的 `GridPosition` 上，Commit 或具体规则系统才允许写运动结果。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid/Components/GridComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid/Components/GridSpatialIndexComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Core/Components/CoreIdentityComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid/Systems/GridSpatialIndexBuildSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GridSpatialIndexTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Grid 组件、GridSpatialIndex 系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：GridSpatialIndexBuildSystem 挂在 GameplayRelationUpdateSystemGroup，并只在 TickPipelineEvent 授权阶段重建空间快照。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：GridSpatialIndex 构建通过 EntityLifecycle.CanUse 跳过 PendingDestroy / 不可用 entity。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior 显式 claim mapper 可读取 member 当前 GridPosition 生成 CurrentGridCell 候选；默认 claim candidate 不再从 resolver output 自动生成格子资源锁，后续行为后果求解读取 GridSpatialIndex 判断目标 cell 的 blocker、effect 和 terrain provider。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Solve 读取 GridPosition 和 GridSpatialIndex blocker 快照，判断 CanMove、BlockedByObstacle、BlockedByPushable 或 Invalid。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：RopeConstraint 只读 endpoint GridPosition 判断曼哈顿 rope distance，最终 GridPosition 写入仍由 Movement plan / Commit 完成。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-forced-adjacency-constraint-path.md：Forced Adjacency Constraint 只读 endpoint GridPosition 推导约束 movement correction，最终 GridPosition 写入仍由 Movement plan / Commit 完成。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit v0 只写权威 GridPosition，不写 GridSpatialIndex；提交成功后只标记 GridSpatialIndexDirtyTag，提交后的空间查询变化依赖下一次授权的 GridSpatialIndexBuildSystem 重建快照。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push consequence resolve 读取 GridSpatialIndex blocker 快照判断空格、不可推动 blocker 和 PushableTag blocker；downstream push 到 ready tick 时重新读取当前 GridPosition / GridSpatialIndex。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：Runtime Debug spawn 只创建最小 `GridPosition + GridPresenceTag + StableEntityId` 调试 entity，后续索引和表现仍走现有 Grid / Presentation 链路。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 读取和写入 Development-only debug fixture 的 `GridPosition + GridPresenceTag`，GridSpatialIndex 仍是派生快照，不作为编辑器权威缓存。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Gameplay RigidBody relation adapter 读取 `GridPosition + GridPresenceTag` 判断相邻互补 port。

## 当前组件和数据结构

```text
GridPosition
GridPresenceTag
GridBlockerTag
GridLayer
GridCellKey
GridChunkKey
GridChunkAddress
GridOccupantRecord
GridCellSummary
GridSpatialIndexBuildInput
GridSpatialIndexBuildResult
GridSpatialIndexState
GridSpatialIndexDirtyTag
GridSpatialIndexInputFingerprint
GridSpatialIndexKeys
```

`GridPresenceTag` 当前语义是“参与空间查询”，不是“占用”。本 change 不新增 `GridQueryableTag`，也不做 rename；后续如需改名必须单独走 OpenSpec。

`GridCellKey` / `GridChunkKey` 只是索引 key，不是 ECS 权威事实组件。`GridSpatialIndexState` 作为 state entity，记录 `ChunkSize`、`Version`、`OccupantCount` 和 `CellCount`。`GridSpatialIndexInputFingerprint` 记录上一版已发布快照的输入指纹，`GridSpatialIndexDirtyTag` 是派生索引失效标记；它们都不是位置权威来源。

## 当前系统

```text
GridSpatialIndexBuildSystem
-> TickServiceSystemGroup / GameplayRelationUpdateSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> TickPipelineEvent.Flags 包含 ActiveGameplay / Commit / Cleanup 时检查输入 fingerprint / dirty tag
-> 只有输入变化或 dirty tag 存在时才全量 rebuild
```

当前保留全量 rebuild，但已经拆出 job-ready 数据边界：

```text
ECS fact collect
-> GridSpatialIndexBuildInput[]
-> GridSpatialIndexBuildJob / GridSpatialIndexBuilder.Build
-> publish GridSpatialIndexState
```

`GridSpatialIndexBuildJob` 是 `[BurstCompile] IJob` 入口，由 `GridSpatialIndexBuildSystem` 在当前 rebuild 阶段内 `Schedule().Complete()`。本阶段不是全量 `IJobChunk` / 并行调度迁移，不新增 scheduler、跨帧 JobHandle 总线或 tick stage。

索引容器仍是：

```text
NativeParallelMultiHashMap<GridCellKey, GridOccupantRecord>
NativeParallelMultiHashMap<GridChunkKey, GridOccupantRecord>
NativeParallelHashMap<GridCellKey, GridCellSummary>
```

## 当前流程

```text
TickPipelineEvent 授权
-> GridSpatialIndexBuildSystem
-> 扫描 GridPosition + GridPresenceTag entity
-> 通过 EntityLifecycle.CanUse 跳过 PendingDestroy / 不可用 entity
-> 跳过缺少 StableEntityId 的 queryable entity
-> 缺少 GridLayer 时使用 layer 0
-> 读取 GridBlockerTag 生成 blocker flag
-> 收集 GridSpatialIndexBuildInput
-> 按 entity identity / GridPosition / GridLayer / StableEntityId / GridBlockerTag / ChunkSize 计算输入 fingerprint
-> 如果 fingerprint 未变化且没有 GridSpatialIndexDirtyTag，保留旧快照并不增加 Version
-> GridSpatialIndexBuildJob 调用 GridSpatialIndexBuilder 计算 cell key / chunk key / local cell
-> builder 写入 cell occupants、chunk occupants 和 cell summary
-> 更新 GridSpatialIndexState.Version / OccupantCount / CellCount
-> 更新 GridSpatialIndexInputFingerprint 并清除 GridSpatialIndexDirtyTag
```

Build system 只负责 ECS fact collect 与 state publish。`GridSpatialIndexBuildJob` / `GridSpatialIndexBuilder` 只消费 unmanaged input 与 Native 容器，不访问 `EntityManager`，不读取或写入 `GridPosition` / `GridPresenceTag` / `GridBlockerTag` / `GridLayer` / `StableEntityId` 等 ECS 事实组件。

Build system 和 builder 都不写 `GridPosition`，不处理 move / push / rebound / plan arbitration / commit，也不创建 `BehaviorResult` 或 transient event。

## 查询 API

```text
GetEntitiesAt(cell)
GetBlockersAt(cell)
HasAnyBlocker(cell)
TryGetCellSummary(cell, out summary)
GetEntitiesInChunk(chunk)
AsReadOnly()
```

同 cell 和同 chunk 查询结果按：

```text
GridLayer asc
StableEntityId asc
Entity.Index / Entity.Version tie-break
```

`HasAnyBlocker(cell)` 只读取 `GridCellSummary.BlockerCount > 0`，不枚举 occupants 后再判断。

`GetBlockersAt(cell)` 在需要 blocker 明细时才枚举该 cell 的记录并过滤 `IsBlocker`，直接返回按同一排序规则排列的 blocker 列表；它不再先创建完整 occupant 列表再二次过滤，避免 Movement Solve 这类热路径在命中 blocker cell 时多分配一个临时列表。

## Chunk 计算

默认 chunk size：

```text
GridSpatialIndexKeys.DefaultChunkSize = 32
```

world cell 到 chunk/local cell 使用 floor-div 语义：

```text
chunkCoord = floorDiv(worldCell, ChunkSize)
localCell = worldCell - chunkCoord * ChunkSize
```

负坐标示例：

```text
world cell (-1, -33)
-> chunk (-1, -2)
-> local cell (31, 31)
```

local cell 保持在 `[0, ChunkSize)`。

## Tick 快照边界

GridSpatialIndex 是 tick 快照：

```text
已有索引
-> Resolver / 行为后果求解只读
-> Behavior Consequence Resolve 读取 blocker 快照生成非权威 GridDisplacement effect
-> Behavior Consequence Resolve 同时生成 WriteGridPosition / OccupyGridCell / MoveTarget conflict key
-> Behavior Commit v0 通过 accepted BehaviorConsequencePlan / BehaviorGridDisplacementEffect 统一写 GridPosition
-> 成功 Commit 标记 GridSpatialIndexDirtyTag
-> 下一次授权的 GridSpatialIndexBuildSystem 更新重建索引
-> 查询才反映新 GridPosition
```

当前没有物理双缓冲，也没有 post-commit 空间索引阶段。第一版通过阶段隔离、fingerprint 和 dirty gate 保持快照语义；后续如需同 tick commit 后立刻发布新空间索引，必须单独设计系统顺序或 `ReadIndex / WriteIndex / Swap`。

## 地形边界

本路径没有实现普通 terrain chunk。

当前边界仍是：

```text
GridSpatialIndex = 动态 / 特殊 entity 的派生查询视图
GridPosition = entity 的权威 cell 事实
GridBlockerTag = 实体 blocker
GridTerrainCell / GridTerrainChunk = 未实现，后续单独 capability
```

普通密集地形后续仍应走：

```text
GridChunk entity + GridTerrainCell buffer
```

特殊地块、传送带、陷阱等如果有独立生命周期，可以作为普通 entity：

```text
GridPosition + GridPresenceTag + 业务组件
```

是否阻挡由 `GridBlockerTag` 或后续 terrain / rule 判断。

## 当前边界

```text
Grid 组件是空间事实，不是运动系统
GridSpatialIndex 是派生快照，不是权威事实
GridSpatialIndex 不写 GridPosition
GridSpatialIndex 不处理 move / push / rebound / commit
GridSpatialIndex 不实现 terrain chunk
cell 默认不是 entity，只是 int2 坐标
chunk 当前只是索引 key，后续可以成为 terrain / AOI / dirty / snapshot 的 entity 边界
```

## 下一步

```text
1. 后续单独设计 Grid terrain chunk。
2. 后续扩展 push / rebound / terrain rule 时继续读取 GridSpatialIndex 查询目标 cell blocker / effect / terrain provider，但不能把 GridSpatialIndex 作为写入入口。
3. 如需 dirty chunk 增量 rebuild，单独 OpenSpec 设计状态与失效边界。
4. 如需把 GridPresenceTag 重命名为 GridQueryableTag，单独 OpenSpec 做命名迁移。
5. 如需 Commit 后同 tick 刷新空间索引，单独 OpenSpec 设计 post-commit 派生快照阶段。
```

## 测试清单

```text
GridSpatialIndex_GetEntitiesAtCellReturnsOnlyMatchingCell
GridSpatialIndex_ActiveGameplayWithoutInputChangeDoesNotIncrementVersion
GridSpatialIndex_CommitWithoutInputChangeDoesNotIncrementVersion
GridSpatialIndex_CleanupWithoutInputChangeDoesNotIncrementVersion
GridSpatialIndex_DoesNotIncludeNonPresenceEntity
GridSpatialIndex_DoesNotIncludePendingDestroyEntity
GridSpatialIndex_BlockerRequiresPresenceEntity
GridSpatialIndex_AllowsMultipleEntitiesInSameCell
GridSpatialIndex_SortsByLayerThenStableEntityId
GridSpatialIndex_MissingStableEntityIdIsExcluded
GridSpatialIndex_MissingGridLayerUsesZero
GridSpatialIndex_NegativeCellUsesFloorDivChunk
GridSpatialIndex_GetEntitiesInChunkReturnsChunkOccupants
GridSpatialIndex_HasAnyBlockerUsesCellSummary
GridSpatialIndex_PositionChangeIncrementsVersionAndMovesRecord
GridSpatialIndex_PresenceChangeIncrementsVersion
GridSpatialIndex_BlockerChangeIncrementsVersionAndUpdatesSummary
GridSpatialIndex_LayerAndStableIdChangeIncrementVersionAndUpdateOrdering
GridSpatialIndex_CleanupPendingDestroyIncrementsVersionAndExcludesEntity
GridSpatialIndex_ExplicitDirtyRebuildsAndClearsDirty
GridSpatialIndex_CellSummaryCountsOccupantsAndBlockers
GridSpatialIndex_RebuildProducesTickSnapshot
GridSpatialIndex_SmallThenLargeRebuildKeepsAllRecords
GridSpatialIndex_EmptyRebuildClearsPreviousRecords
GridSpatialIndex_DoesNotWriteGridPosition
GridSpatialIndex_WaitsWithoutAuthorizedTickPipelineEvent
GridSpatialIndexBuilder_BuildsCellChunkAndSummaryFromInputs
GridSpatialIndexBuildJob_MatchesBuilderOutput
GridSpatialIndexBuildJob_IsBurstCompileMarked
GridSpatialIndexBuilder_BlockerSummaryDoesNotRequireEnumeratingOccupants
BehaviorConsequencePlan_ExternalBlockerMarksBlockedTerminal
BehaviorConsequencePlan_OwnOldCellDoesNotBlockRigidDisplacement
```

## 手动端到端验证

```text
1. 在测试 world 中创建角色、传送带和空岛块三个 entity。
2. 三者都添加 GridPosition + GridPresenceTag + StableEntityId。
3. 只给角色添加 GridBlockerTag。
4. 打开包含 ActiveGameplay 或 Cleanup 的 TickPipelineEvent，运行 GridSpatialIndexBuildSystem。
5. 按 cell 查询，确认三者都能被返回。
6. 查询 blocker，确认只有角色阻挡。
7. 不改变任何 Grid 输入，再次运行 GridSpatialIndexBuildSystem，确认 GridSpatialIndexState.Version 不增加。
8. 修改角色 GridPosition 后，在索引重建前确认旧快照不变。
9. 再次运行 GridSpatialIndexBuildSystem 后，确认新 cell 能查询到角色。
```

# Change: Refactor Derived Index Dirty Hot Path

## Why

上一轮 Relation Body dirty 优化后，Profiler 里的高峰仍集中在 `SimulationSystemGroup -> TickServiceSystemGroup -> GameplayRelationUpdateSystemGroup`。截图显示 Render Thread 主要在 `Gfx.WaitForGfxCommandsFromMainThread` 等主线程，说明当前瓶颈仍是逻辑 tick。

当前剩余的高风险模式是派生索引在普通授权 tick 或空 Cleanup 管线里全量清空 / 重建：

```text
GraphIncidentIndexBuildSystem
-> ActiveGameplay / Cleanup
-> 清空所有 GraphIncidentEdge buffer
-> 扫描所有 GraphEdge
-> 重建 endpoint incident index

GridSpatialIndexBuildSystem
-> ActiveGameplay / Commit / Cleanup
-> 扫描所有 GridPosition + GridPresenceTag
-> 清空 cell / chunk / summary 容器
-> 重建 GridSpatialIndex 快照
```

这两个索引都是派生读视图，不是权威事实。它们不应在没有相关输入变化的稳定帧或空 Cleanup 管线里重建。

## What Changes

- 为 Relation Graph incident index 增加 dirty gate：只有 graph edge 生命周期变化或 cleanup 可用性变化影响 incident 输入时，才重建 `GraphIncidentEdge`。
- 为 GridSpatialIndex 增加 dirty gate：只有 grid query 输入变化或 cleanup 可用性变化影响空间索引输入时，才重建 GridSpatialIndex 快照。
- 保持第一版仍是 coarse dirty：dirty 后仍全量 rebuild，不做局部 edge / cell 增量更新。
- 保持 Graph / Grid 分层边界：dirty gate 只控制派生索引重建，不写 `GraphEdge`、`GridPosition`、Body、Behavior 或 Presentation 权威事实。
- 保持 TickPipeline 语义：不新增调度器、不新增 EventBus、不绕过 `EntityLifecycle` / `DeferredDestroySystem`。

## Impact

- Affected specs:
  - `relation-graph`
  - `grid-spatial-index`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Components/GraphComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Systems/GraphIncidentIndexBuildSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Systems/GraphLifecycleSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid/Components/GridSpatialIndexComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid/Systems/GridSpatialIndexBuildSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Commit/Systems/BehaviorGridPositionCommitSystem.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GraphLifecycleSystemTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GridSpatialIndexTests.cs`
  - `docs/Path/Domain/Relation/relation-graph-path.md`
  - `docs/Path/Domain/Grid/grid-spatial-index-path.md`
  - `docs/Path/Infrastructure/Tick/simulation-tick-path.md`

## Out Of Scope

- 不实现 Graph incident index 的局部 endpoint 增量更新。
- 不实现 GridSpatialIndex 的局部 cell / chunk 增量更新。
- 不实现 Body affected component 局部 rebuild。
- 不改 `GameplayRigidBodyRelationAdapterSystem` 的扫描 / 排序策略。
- 不改默认 Cleanup 管线是否每帧存在。
- 不引入跨 tick 的新权威缓存、预计算线程、分帧调度器或 parallel pipeline。

## 1. 准备与边界确认

- [x] 1.1 阅读本 change 的 `proposal.md`、`design.md` 和 `tasks.md`。
- [x] 1.2 确认用户已批准本 proposal 后再进入实现阶段。
- [x] 1.3 阅读 `GraphIncidentIndexBuildSystem.cs`，确认当前 ActiveGameplay / Cleanup 全量清空重建行为。
- [x] 1.4 阅读 `GraphLifecycleSystem.cs`，确认 create / destroy request 的有效性判断和 retag 不改变 endpoint。
- [x] 1.5 阅读 `DeferredDestroySystem.cs`，确认 cleanup 可用性变化来自 `EntityDestroyingEvent` / `PendingDestroy`。
- [x] 1.6 阅读 `GridSpatialIndexBuildSystem.cs`，确认当前 ActiveGameplay / Commit / Cleanup 全量重建行为。
- [x] 1.7 阅读 `BehaviorGridPositionCommitSystem.cs`，确认 Commit 写 `GridPosition` 是 Grid index 的主要权威输入变化来源。
- [x] 1.8 确认本 change 不实现 Graph incident 局部 patch、不实现 Grid cell 增量 patch、不实现 Body 局部 rebuild、不新增分帧调度器。

## 2. Relation Graph EditMode 测试

- [x] 2.1 新增测试：没有 `GraphIncidentIndexDirtyTag` 时，ActiveGameplay 不清空或重建既有 `GraphIncidentEdge`。
- [x] 2.2 新增测试：没有 `GraphIncidentIndexDirtyTag` 时，空 Cleanup 不清空或重建既有 `GraphIncidentEdge`。
- [x] 2.3 新增测试：有效 `GraphCreateRequest` 被 Graph lifecycle 处理后标记 `GraphIncidentIndexDirtyTag`。
- [x] 2.4 新增测试：有效 `GraphDestroyRequest` 为 edge 创建 destroy request 后标记 `GraphIncidentIndexDirtyTag`。
- [x] 2.5 新增测试：`GraphRetagRequest` 只改变 edge tag 时不标记 incident index dirty。
- [x] 2.6 新增测试：incident index dirty 存在时，`GraphIncidentIndexBuildSystem` 重建 endpoint buffers 并清除 dirty。
- [x] 2.7 新增测试：Cleanup 中 `EntityDestroyingEvent` 指向 GraphEdge 时标记 incident index dirty。
- [x] 2.8 新增测试：Cleanup 中 `EntityDestroyingEvent` 指向 GraphEdge endpoint 时标记 incident index dirty。
- [x] 2.9 更新既有 incident index 测试 helper，让需要重建的测试显式触发 dirty。

## 3. Grid Spatial Index EditMode 测试

- [x] 3.1 新增测试：没有 grid 输入变化时，ActiveGameplay 不增加 `GridSpatialIndexState.Version`。
- [x] 3.2 新增测试：没有 grid 输入变化时，Commit 不增加 `GridSpatialIndexState.Version`。
- [x] 3.3 新增测试：空 Cleanup 且没有 grid 可用性变化时，不增加 `GridSpatialIndexState.Version`。
- [x] 3.4 新增测试：`GridPosition` 变化会触发 GridSpatialIndex rebuild，并让新 cell 查询生效。
- [x] 3.5 新增测试：新增或移除 `GridPresenceTag` 会触发 GridSpatialIndex rebuild。
- [x] 3.6 新增测试：新增或移除 `GridBlockerTag` 会触发 GridSpatialIndex rebuild，并更新 `HasAnyBlocker`。
- [x] 3.7 新增测试：`GridLayer` 或 `StableEntityId` 变化会触发 GridSpatialIndex rebuild，并保持排序正确。
- [x] 3.8 新增测试：Cleanup 中 queryable grid entity 进入 `PendingDestroy` 后触发 rebuild 并从索引排除。
- [x] 3.9 更新既有 GridSpatialIndex 测试 helper，让需要立即反映输入变化的测试显式触发 dirty 或覆盖 fingerprint 变化。

## 4. Relation Graph 实现

- [x] 4.1 新增 `GraphIncidentIndexDirtyTag` 或等价 dirty marker。
- [x] 4.2 在 `GraphLifecycleSystem` 处理有效 create request 并创建 GraphEdge 后写 incident index dirty。
- [x] 4.3 在 `GraphLifecycleSystem` 处理有效 destroy request 并创建 DestroyRequest 后写 incident index dirty。
- [x] 4.4 保持 `GraphRetagRequest` 不写 incident index dirty，除非 endpoints 或 availability 发生变化。
- [x] 4.5 新增或改造 cleanup dirty source，读取 `EntityDestroyingEvent` 并在 target 是 GraphEdge 时写 incident index dirty。
- [x] 4.6 cleanup dirty source 在 target 是 GraphEdge endpoint 且存在 incident buffer 或相关 GraphEdge 时写 incident index dirty。
- [x] 4.7 修改 `GraphIncidentIndexBuildSystem`，要求 `TickPipelineEvent` 和 `GraphIncidentIndexDirtyTag` 才执行 rebuild。
- [x] 4.8 `GraphIncidentIndexBuildSystem` rebuild 完成后清除 `GraphIncidentIndexDirtyTag`。
- [x] 4.9 确认 `GraphIncidentIndexBuildSystem` 仍只写 `GraphIncidentEdge` 派生 buffer，不写 `GraphEdge`、edge semantic tag、Body、Grid 或 Behavior facts。

## 5. Grid Spatial Index 实现

- [x] 5.1 新增 `GridSpatialIndexDirtyTag`、输入 fingerprint 或等价 dirty gate 状态。
- [x] 5.2 修改 `GridSpatialIndexBuildSystem`，没有 dirty / fingerprint 变化时跳过 rebuild。
- [x] 5.3 `GridSpatialIndexBuildSystem` rebuild 完成后清除 dirty，并更新 fingerprint / `GridSpatialIndexState.Version`。
- [x] 5.4 确保 `GridPosition` 值变化会被 dirty gate 识别。
- [x] 5.5 确保 `GridPresenceTag`、`GridBlockerTag`、`GridLayer`、`StableEntityId` 结构或值变化会被 dirty gate 识别。
- [x] 5.6 确保 queryable grid entity 进入 `PendingDestroy` 或被销毁后会被 dirty gate 识别。
- [x] 5.7 确认 GridSpatialIndex 仍只发布派生查询快照，不写 `GridPosition`、Behavior result、Commit plan 或 Presentation facts。
- [x] 5.8 保持 `GridSpatialIndexBuilder` / `GridSpatialIndexBuildJob` 的 Burst-friendly 纯数据边界。

## 6. 文档更新

- [x] 6.1 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，记录 `GraphIncidentIndexDirtyTag` 和 incident index dirty gate。
- [x] 6.2 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，明确 retag 不触发 incident index rebuild 的原因。
- [x] 6.3 更新 `docs/Path/Domain/Grid/grid-spatial-index-path.md`，记录 GridSpatialIndex dirty / fingerprint gate。
- [x] 6.4 更新 `docs/Path/Domain/Grid/grid-spatial-index-path.md`，明确稳定帧和空 Cleanup 不重建空间索引。
- [x] 6.5 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md`，说明默认 Cleanup 存在但 Graph/Grid 派生索引不把空 Cleanup 当作全量 rebuild 授权。
- [x] 6.6 检查 `docs/Path/Service/Behavior/behavior-movement-reducer-path.md` 是否需要同步 GridSpatialIndex 快照读取描述。

## 7. 验证

- [x] 7.1 运行 `openspec validate refactor-derived-index-dirty-hot-path --strict --no-interactive`。
- [x] 7.2 通过 UnityMCP 运行 EditMode 测试 `GraphLifecycleSystemTests`，禁止 batchmode。
- [x] 7.3 通过 UnityMCP 运行 EditMode 测试 `GridSpatialIndexTests`，禁止 batchmode。
- [x] 7.4 通过 UnityMCP 运行涉及 GridSpatialIndex 的 MovePush 测试，至少覆盖 `BehaviorMovePushTests` 或 `MovePushDebugPlaytestTests`。
- [x] 7.5 通过 UnityMCP 运行涉及 IncidentEdgeScopedBody resolver 的测试，至少覆盖 `BehaviorPropagationResolverTests`。
- [ ] 7.6 手动端到端验证：在 `MovePushDebug` 中使用同一 layout 连续多个无 graph/grid/destroy 变化的帧，确认 `GraphIncidentIndexBuildSystem` 和 `GridSpatialIndexBuildSystem` 不再持续产生 full rebuild profiler 成本。
- [ ] 7.7 手动端到端验证：执行一次 Full Tick 的移动 / 推箱后，确认 GridSpatialIndex 在 Commit 后更新，下一次行为求解读取到新 blocker 快照。
- [ ] 7.8 手动端到端验证：新增 / 删除 port GE 或销毁连接 entity 后，GraphIncidentEdge 能在 dirty rebuild 后反映当前可用 GraphEdge。
- [ ] 7.9 所有自动测试和手动验证完成后，再将本 checklist 全部更新为 `- [x]`。

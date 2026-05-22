## 0. 前置确认

- [x] 0.1 确认 proposal 已被用户批准，批准前不写实现代码。
- [x] 0.2 确认 Body 实现路径使用 Relation 文件夹：`Component/Domain/Relation/Body` 和 `System/Domain/Relation/Body`。
- [x] 0.3 确认本 change 不删除 `RelationGroup`、不迁移 Presentation、不中断现有 Subject result 组件。
- [x] 0.4 确认第一版 Body lifecycle 不实现 Motion Resolve、push chain、Behavior VM resolver。

## 1. 组件与事件

- [x] 1.1 新增 `BodyTag`。
- [x] 1.2 新增 `BodyMember : IBufferElementData`，字段为 member entity。
- [x] 1.3 新增 `BodySourceTag`，表示实体应进入 Body lifecycle。
- [x] 1.4 新增 `SingleEntityBodyTag`，标识单体 Body。
- [x] 1.5 新增 `HardBodyTag`，标识 `HardRelationTag` 连通形成的 Body。
- [x] 1.6 新增 `BodyDirtyTag` 或等价 dirty trigger，用于 relation/body 输入变化后的 reconcile。
- [x] 1.7 新增 `BodyCreatedEvent`。
- [x] 1.8 新增 `BodyChangedEvent`。
- [x] 1.9 新增 `BodyMergedEvent`。
- [x] 1.10 新增 `BodySplitEvent`。
- [x] 1.11 新增 `BodyDestroyedEvent`。
- [x] 1.12 所有事件通过 `TransientEventWriter` 创建，并带 `TransientEventTag`。

## 2. Dirty 输入

- [x] 2.1 `RelationCreateRequest` 创建带 `HardRelationTag` 的 edge 后标记 Body dirty。
- [x] 2.2 `RelationRetagRequest` 增加或移除 `HardRelationTag` 后标记 Body dirty。
- [x] 2.3 `EntityDestroyingEvent` 命中 hard relation edge 时标记 Body dirty。
- [x] 2.4 `EntityDestroyingEvent` 命中 hard relation endpoint / BodySource 时标记 Body dirty。
- [x] 2.5 非 Hard relation tag 变化不标记 Body dirty。
- [x] 2.6 没有授权 tick flag 时 dirty 保留，不重建 Body。
- [x] 2.7 新增 BodySource 覆盖检测：可用 `BodySourceTag` 没有 BodyMember 覆盖，或旧 BodyMember 指向 missing / PendingDestroy / 非 BodySource 时标记 Body dirty。

## 3. Body lifecycle 系统

- [x] 3.1 新增 `RelationBodyLifecycleSystem`。
- [x] 3.2 系统只在 `TickPipelineEvent.Flags` 包含 `ActiveGameplay` 或 `Cleanup` 且存在 `BodyDirtyTag` 时 reconcile。
- [x] 3.3 系统从可用 `BodySourceTag` 实体建立单体候选。
- [x] 3.4 系统读取当前可用 `RelationEdge + HardRelationTag`。
- [x] 3.5 系统跳过 PendingDestroy edge。
- [x] 3.6 系统跳过 missing / PendingDestroy endpoint。
- [x] 3.7 系统按 Hard relation 连通分量合并候选 Body。
- [x] 3.8 单成员候选生成 `SingleEntityBodyTag` Body。
- [x] 3.9 多成员 hard 连通分量生成 `HardBodyTag` Body。
- [x] 3.10 系统写入 `BodyMember` buffer。
- [x] 3.11 系统在 HardRelationTag 移除后拆分 Body。
- [x] 3.12 系统在 edge 或 endpoint PendingDestroy 后拆分或移除 Body 成员。
- [x] 3.13 系统不修改 `TreeChild`、`TreeFirstChild`、`RelationEdge`、`GridPosition`。
- [x] 3.14 系统处理完成后清理 `BodyDirtyTag`。
- [x] 3.15 没有 `BodyDirtyTag` 时系统不主动全量 reconcile。

## 4. Body lifecycle 事件

- [x] 4.1 单体 Body 首次创建时发送 `BodyCreatedEvent`。
- [x] 4.2 HardBody 首次创建时发送 `BodyCreatedEvent`。
- [x] 4.3 Body 成员集合变化时发送 `BodyChangedEvent`。
- [x] 4.4 多个 Body 因 `HardRelationTag` 连通变成一个 HardBody 时发送 `BodyMergedEvent`。
- [x] 4.5 一个 HardBody 因 hard relation 不可用拆成多个 Body 时发送 `BodySplitEvent`。
- [x] 4.6 Body 没有任何可用成员时发送 `BodyDestroyedEvent`，并通过 EntityLifecycle / DeferredDestroy 约定处理 Body entity。

## 5. EditMode 自动测试

- [x] 5.1 新增 `BodyLifecycleSystemTests.cs`。
- [x] 5.2 测试 `BodyLifecycle_CreatesSingleEntityBodyForBodySource`。
- [x] 5.3 测试 `BodyLifecycle_HardRelationMergesBodies`。
- [x] 5.4 测试 `BodyLifecycle_RemovingHardRelationSplitsBodies`。
- [x] 5.5 测试 `BodyLifecycle_PendingDestroyEdgeIsExcluded`。
- [x] 5.6 测试 `BodyLifecycle_PendingDestroyEndpointIsExcluded`。
- [x] 5.7 测试 `BodyLifecycle_DoesNotChangeTreeParent`。
- [x] 5.8 测试 `BodyLifecycle_DoesNotWriteGridPosition`。
- [x] 5.9 测试 `BodyLifecycle_WaitsWithoutActiveGameplayOrCleanupFlag`。
- [x] 5.10 测试 `BodyLifecycle_EmitsCreatedAndChangedEvents`。
- [x] 5.11 测试 `BodyLifecycle_EmitsMergedAndSplitEvents`。
- [x] 5.12 测试 `BodyLifecycle_UsesTransientEventWriterEvents`。
- [x] 5.13 测试 `BodyLifecycle_DoesNotCreateBodyFromTreeMembershipAlone`。
- [x] 5.14 测试 `BodyLifecycle_DoesNotConsumeRelationGroupAsAuthority`。
- [x] 5.15 测试 `BodyLifecycle_WaitsWithoutDirty`。
- [x] 5.16 测试 `BodySourceDirty_MarksDirtyForNewBodySource`。
- [x] 5.17 测试 `BodySourceDirty_MarksDirtyWhenBodyMemberLosesBodySource`。
- [x] 5.18 测试 `BodySourceDirty_MarksDirtyWhenBodyMemberPendingDestroy`。

## 6. 文档更新

- [x] 6.1 更新 `docs/Path/Domain/Body/body-path.md`，把目标代码路径改为 Relation 下 Body 子模块。
- [x] 6.2 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，说明 Body lifecycle 读取 RelationEdge / HardRelationTag。
- [x] 6.3 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md`，登记 Body lifecycle 的 tick 阶段。
- [x] 6.4 更新 `docs/Path/Infrastructure/Destroy/deferred-destroy-path.md`，登记 Body lifecycle 通过 EntityLifecycle 处理不可用实体。
- [x] 6.5 更新 `docs/Path/Infrastructure/Event/transient-event-path.md`，登记 Body lifecycle events 复用 TransientEventWriter。
- [x] 6.6 更新 `docs/Path/Domain/Subject/subject-displacement-path.md`，说明 Subject 旧切片不再是 Body 实现依赖。
- [x] 6.7 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，说明后续 behavior resolver 读取 Relation Body。
- [x] 6.8 递归检查并维护所有相关 Path 的 `依赖了谁` / `被谁依赖` 双向链表。

## 7. 验证

- [x] 7.1 运行 Unity EditMode 测试中新增的 `BodyLifecycleSystemTests`。
- [x] 7.2 运行 relation 相关 EditMode 测试，确认 RelationGroup 旧缓存未被破坏。
- [x] 7.3 运行 presentation 相关 EditMode 测试，确认现有 Subject result cue 未被破坏。
- [x] 7.4 运行 Path dependency checker 或等价文档一致性检查。
- [x] 7.5 运行 `openspec validate add-relation-body-lifecycle --strict --no-interactive`。
- [ ] 7.6 手动端到端验证：创建 A/B/C 三个 BodySource，创建 A-B、B-C 的 HardRelationTag edge，推进 ActiveGameplay，确认一个 HardBody 包含 A/B/C。
- [ ] 7.7 手动端到端验证：移除 B-C hard relation 或让该 edge 进入 PendingDestroy，推进 Cleanup，确认 Body 拆分且 Tree parent 没变。
- [ ] 7.8 手动端到端验证：让其中一个 endpoint PendingDestroy，推进 Cleanup，确认该成员不再进入普通 Body。

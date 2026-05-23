## 0. 前置确认

- [x] 0.1 确认 `add-relation-body-lifecycle` 已归档，或用户明确允许把它作为当前 baseline。
- [x] 0.2 确认 `refactor-relation-graph-boundary` 已归档，或用户明确允许把它作为当前 baseline。
- [x] 0.3 确认本 change 是 breaking refactor，不保留旧非泛型 Body lifecycle 兼容路径。
- [x] 0.4 确认第一版 concrete scopes 为 `RigidBodyScopeTag` 和 `HealthBodyScopeTag`。
- [x] 0.5 确认本 change 不实现 Behavior VM resolver、BodyMember 位移求解、Presentation cue 迁移。
- [x] 0.6 确认 `HealthBodyScopeTag` 第一版只验证泛型并行 Body 视图和 `HealthEdgeTag` 传播，不实现 Health commit。
- [x] 0.7 确认 `SingleEntityBodyTag` 完全删除，不保留为调试标签。

## 1. 组件与事件契约

- [x] 1.1 在 Relation Body 组件路径中新增 Domain 公共 scope 类型 `RigidBodyScopeTag`。
- [x] 1.2 在 Relation Body 组件路径中新增 Domain 公共 scope 类型 `HealthBodyScopeTag`。
- [x] 1.3 新增 `BodyTag<TScope>` 泛型 tag，并保留非泛型 `BodyTag` 作为所有 Body entity 的统一查询标记。
- [x] 1.4 新增 `BodySourceTag<TScope>` 泛型 source tag。
- [x] 1.5 新增 `BodyDirtyTag<TScope>` 泛型 dirty tag。
- [x] 1.6 保留 `BodyMember` 为非泛型 buffer，字段仍为 member entity。
- [x] 1.7 删除或废弃旧非泛型 `BodySourceTag`。
- [x] 1.8 删除或废弃旧非泛型 `BodyDirtyTag`。
- [x] 1.9 完全删除旧 `SingleEntityBodyTag`，不保留为调试或非核心标签。
- [x] 1.10 删除或废弃旧 `HardBodyTag` 作为核心语义。
- [x] 1.11 新增 `BodyCreatedEvent<TScope>`。
- [x] 1.12 新增 `BodyChangedEvent<TScope>`。
- [x] 1.13 新增 `BodyMergedEvent<TScope>`。
- [x] 1.14 新增 `BodySplitEvent<TScope>`。
- [x] 1.15 新增 `BodyDestroyedEvent<TScope>`。
- [x] 1.16 确认所有 Body lifecycle event 仍通过 `TransientEventWriter` 创建。

## 2. 泛型核心算法

- [x] 2.1 抽出泛型 source 覆盖检测逻辑，按 `BodySourceTag<TScope>` 查询 source。
- [x] 2.2 抽出泛型 graph 连通性检测逻辑，按 concrete scope 的 edge tag policy 读取 `GraphEdge`。
- [x] 2.3 抽出泛型 destroy dirty 逻辑，按 `BodySourceTag<TScope>` 与 edge tag policy 判断受影响 scope。
- [x] 2.4 抽出泛型 lifecycle reconcile 逻辑，只读取当前 scope 的 source、dirty、body 和 edge 输入。
- [x] 2.5 泛型 lifecycle 创建 body entity 时同时写 `BodyTag` 和 `BodyTag<TScope>`。
- [x] 2.6 泛型 lifecycle 写入非泛型 `BodyMember` buffer。
- [x] 2.7 泛型 lifecycle 在 edge 连接到缺少 `BodySourceTag<TScope>` 的 endpoint 时截断传播。
- [x] 2.8 泛型 lifecycle 跳过 missing / PendingDestroy source、edge、endpoint 和 body。
- [x] 2.9 泛型 lifecycle 不写 `GridPosition`、`TreeChild` 或 `GraphEdge`。
- [x] 2.10 泛型 lifecycle 废弃旧 Body entity 时继续通过 EntityLifecycle / DeferredDestroy 路径处理。
- [x] 2.11 泛型 lifecycle 不依赖 Service / Behavior 程序集。
- [x] 2.12 泛型核心不引入 runtime scope registry、反射注册或新缓存管线。

## 3. Concrete Scope 系统

- [x] 3.1 新增 `RigidBodySourceDirtySystem`，写 `BodyDirtyTag<RigidBodyScopeTag>`。
- [x] 3.2 新增 `RigidBodyGraphDirtySystem`，读取 `GraphEdge + HardEdgeTag`。
- [x] 3.3 新增 `RigidBodyDirtyFromDestroySystem`，响应 rigid scope 相关 destroy event。
- [x] 3.4 新增 `RigidBodyLifecycleSystem`，materialize `Body<RigidBodyScopeTag>`。
- [x] 3.5 新增 `HealthBodySourceDirtySystem`，写 `BodyDirtyTag<HealthBodyScopeTag>`。
- [x] 3.6 新增 `HealthBodyGraphDirtySystem`，读取 `GraphEdge + HealthEdgeTag`。
- [x] 3.7 新增 `HealthBodyDirtyFromDestroySystem`，响应 health scope 相关 destroy event。
- [x] 3.8 新增 `HealthBodyLifecycleSystem`，materialize `Body<HealthBodyScopeTag>`。
- [x] 3.9 确认 Rigid scope dirty 不触发 Health scope reconcile。
- [x] 3.10 确认 Health scope dirty 不触发 Rigid scope reconcile。
- [x] 3.11 确认 concrete systems 仍受 TickPipelineEvent ActiveGameplay / Cleanup 授权约束。

## 4. 旧路径删除

- [x] 4.1 删除旧 `RelationBodySourceDirtySystem` 或改名替换为 scoped concrete systems。
- [x] 4.2 删除旧 `RelationBodyGraphDirtySystem` 或改名替换为 scoped concrete systems。
- [x] 4.3 删除旧 `RelationBodyDirtyFromDestroySystem` 或改名替换为 scoped concrete systems。
- [x] 4.4 删除旧 `RelationBodyLifecycleSystem` 或改名替换为 scoped concrete systems。
- [x] 4.5 更新旧 Body lifecycle 测试引用，不再查询旧非泛型 `BodySourceTag` / `BodyDirtyTag`。
- [x] 4.6 确认项目中没有长期代码继续依赖 `HardBodyTag` 表达 Body scope。

## 5. EditMode 测试

- [x] 5.1 测试 `GenericBodyScope_CreatesRigidSingleBodyForRigidSource`。
- [x] 5.2 测试 `GenericBodyScope_CreatesHealthSingleBodyForHealthSource`。
- [x] 5.3 测试 `GenericBodyScope_AllowsSameEntityInRigidAndHealthBodies`。
- [x] 5.4 测试 `GenericBodyScope_PreventsDuplicateMembershipWithinRigidScope`。
- [x] 5.5 测试 `GenericBodyScope_PreventsDuplicateMembershipWithinHealthScope`。
- [x] 5.6 测试 `RigidBodyScope_HardEdgeMergesRigidSources`。
- [x] 5.7 测试 `HealthBodyScope_HealthEdgeMergesHealthSources`。
- [x] 5.8 测试 `RigidBodyScope_HealthEdgeDoesNotMergeRigidSources`。
- [x] 5.9 测试 `HealthBodyScope_HardEdgeDoesNotMergeHealthSources`。
- [x] 5.10 测试 `GenericBodyScope_EdgeWithoutScopeSourceEndpointIsCut`。
- [x] 5.11 测试 `GenericBodyScope_TreeMembershipDoesNotMergeScopeBodies`。
- [x] 5.12 测试 `GenericBodyScope_PendingDestroySourceIsExcluded`。
- [x] 5.13 测试 `GenericBodyScope_PendingDestroyEdgeIsExcluded`。
- [x] 5.14 测试 `GenericBodyScope_PendingDestroyEndpointIsExcluded`。
- [x] 5.15 测试 `RigidBodyScope_DirtyOnlyRebuildsRigidScope`。
- [x] 5.16 测试 `HealthBodyScope_DirtyOnlyRebuildsHealthScope`。
- [x] 5.17 测试 `GenericBodyScope_WaitsWithoutAuthorizedTick`。
- [x] 5.18 测试 `GenericBodyScope_WaitsWithoutScopedDirty`。
- [x] 5.19 测试 `GenericBodyScope_EventsUseTransientEventWriter`。
- [x] 5.20 测试 `GenericBodyScope_EventsIdentifyScope`。
- [x] 5.21 测试 `GenericBodyScope_DoesNotWriteGridPositionTreeChildOrGraphEdge`。
- [x] 5.22 测试 `GenericBodyScope_ObsoleteBodyUsesDeferredDestroy`。

## 6. 文档更新

- [x] 6.1 更新 `docs/Goal/Domain/Relation/body-goal.md`，确认泛型 scope 目标与实现一致。
- [x] 6.2 更新 `docs/Path/Domain/Relation/body-path.md`，记录 scoped 组件、系统、流程和测试清单。
- [x] 6.3 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，记录 Graph edge tag 与 Body scope 的分责。
- [x] 6.4 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md`，登记 Rigid / Health concrete systems 的 tick 授权。
- [x] 6.5 更新 `docs/Path/Infrastructure/Destroy/deferred-destroy-path.md`，登记 scoped Body destroy dirty 与 obsolete body 销毁。
- [x] 6.6 更新 `docs/Path/Infrastructure/Event/transient-event-path.md`，登记 scoped Body lifecycle events。
- [x] 6.7 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，记录未来 `ResolveBody<TScope>` 消费方式。
- [x] 6.8 删除过时的 `docs/Path/Domain/Subject/subject-displacement-path.md` 当前 Path 入口，避免 Subject 继续作为可依赖领域层。
- [x] 6.9 运行 Path 双向依赖检查并修复错误。

## 7. 自动验证

- [x] 7.1 运行 `openspec validate refactor-relation-body-generic-scopes --strict --no-interactive`。
- [x] 7.2 运行 Body 相关 EditMode 测试。
- [x] 7.3 运行 Graph 相关 EditMode 测试，确认 Graph 不承担 scoped Body dirty。
- [x] 7.4 运行 Event / Destroy / Tick 相关 EditMode 测试，确认基础设施契约未破坏。
- [x] 7.5 当前环境已能运行 Unity EditMode 测试，无需记录无法运行原因。

## 8. 手动端到端验证

- [x] 8.1 在测试场景或调试 world 中创建 A / B / C 三个可用 entity。
- [x] 8.2 给 A / B 添加 `BodySourceTag<RigidBodyScopeTag>`。
- [x] 8.3 给 A / C 添加 `BodySourceTag<HealthBodyScopeTag>`。
- [x] 8.4 创建 `GraphEdge(A, B) + HardEdgeTag`。
- [x] 8.5 创建 `GraphEdge(A, C) + HealthEdgeTag`。
- [x] 8.6 推进 ActiveGameplay，确认生成一个包含 A/B 的 `Body<RigidBodyScopeTag>`。
- [x] 8.7 确认生成一个包含 A/C 的 `Body<HealthBodyScopeTag>`。
- [x] 8.8 确认 A 同时出现在两个不同 scope 的 BodyMember 中。
- [x] 8.9 移除或 pending destroy `HardEdgeTag` 对应 edge，推进 Cleanup / ActiveGameplay。
- [x] 8.10 确认 rigid body 拆分或更新，但 health body 不被重建或销毁。
- [x] 8.11 移除或 pending destroy `HealthEdgeTag` 对应 edge，推进 Cleanup / ActiveGameplay。
- [x] 8.12 确认 health body 拆分或更新，但 rigid body 不被重建或销毁。


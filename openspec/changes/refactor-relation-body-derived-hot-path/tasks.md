## 1. 准备与边界确认

- [x] 1.1 阅读本 change 的 `proposal.md`、`design.md`、`tasks.md` 和 spec delta。
- [x] 1.2 确认用户批准 proposal 后再进入实现阶段。
- [x] 1.3 阅读 `refactor-relation-body-local-reconcile`，确认 affected set 和 local reconcile 已作为前置能力。
- [x] 1.4 阅读 `refactor-derived-index-dirty-hot-path`，确认 `GraphIncidentIndexBuildSystem` dirty gate 和当前顺序。
- [x] 1.5 阅读 `ScopedBodySourceDirtySystem.cs`，记录当前 source/body coverage 全量扫描入口。
- [x] 1.6 阅读 `ScopedBodyLifecycleSystem.cs`，记录当前 full / local reconcile 的 edgeQuery 扫描入口。
- [x] 1.7 阅读 `ScopedBodyMemberOwnerIndexSystem.cs`，记录当前 clear + rebuild owner index 流程。
- [x] 1.8 确认本 change 不新增长期 Graph adjacency cache、不新增分帧调度器、不改 BehaviorConsequenceResolve。

## 2. Source dirty removal 测试

- [x] 2.1 新增测试：没有 source command、没有 graph request、没有 destroy event 时，uncovered `BodySourceTag<RigidBodyScopeTag>` 不会让 `RigidBodySourceDirtySystem` 做全量 coverage 扫描并写 dirty。
- [x] 2.2 新增测试：普通 ActiveGameplay tick 中，`RigidBodySourceDirtySystem` 不扫描所有 `BodySourceTag<RigidBodyScopeTag>`。
- [x] 2.3 新增测试：普通 ActiveGameplay tick 中，`RigidBodySourceDirtySystem` 不扫描所有 `BodyMember`。
- [x] 2.4 新增测试：source declare 仍通过 `RigidBodySourceCommandSystem` 写 dirty 和 affected source。
- [x] 2.5 新增测试：source revoke 仍通过 `RigidBodySourceCommandSystem` 写 dirty、affected source 和 affected old body。
- [x] 2.6 新增测试：直接构造 dirty-only fallback 的测试仍能触发 full Body reconcile。
- [x] 2.7 更新旧测试 helper：直接写 `BodySourceTag<TScope>` 的测试改为走 Relation Protocol、显式 affected set helper，或 dirty-only fallback。

## 3. Source dirty removal 实现

- [x] 3.1 移除 `ScopedBodySourceDirtySystem<TScope>` 中普通 ActiveGameplay 的 `sourceQuery.ToEntityArray` 全量扫描。
- [x] 3.2 移除 `ScopedBodySourceDirtySystem<TScope>` 中普通 ActiveGameplay 的 `bodyQuery.ToEntityArray` 全量扫描。
- [x] 3.3 如果 concrete source dirty systems 没有剩余职责，删除或停用 `RigidBodySourceDirtySystem` / `HealthBodySourceDirtySystem`。
- [x] 3.4 如果保留兼容壳，确保它不写 `BodyDirtyTag<TScope>`。
- [x] 3.5 如果保留兼容壳，确保它不读取全量 `BodySourceTag<TScope>` 或 `BodyMember`。
- [x] 3.6 更新 `RigidBodyScopeSystems.cs` / `HealthBodyScopeSystems.cs` 中 lifecycle 顺序，不再依赖 SourceDirty 作为前置系统。
- [x] 3.7 确认 source command、graph dirty bridge、destroy dirty 仍是正式 runtime dirty 来源。
- [x] 3.8 确认测试或内部诊断需要 full fallback 时直接构造 `BodyDirtyTag<TScope>`，不新增 runtime repair request。
- [x] 3.9 确认没有新增 `BodyCoverageRepairRequest`、repair system、repair helper runtime API。
- [x] 3.10 确认 source dirty removal 不写 `BodyMember`、`BodyMemberOwner<TScope>`、`GraphEdge`、`GridPosition` 或 Behavior facts。

## 4. Incident adjacency reconcile 测试

- [x] 4.1 新增测试：Graph create request + scope edge tag 在同一个 Full Tick 后，通过 rebuilt `GraphIncidentEdge` 让 Body merge 成功。
- [x] 4.2 新增测试：Graph retag 移除 scope edge tag 后，incident buffer 不重建也能让 Body lifecycle 读取当前 edge tag 并 split。
- [x] 4.3 新增测试：PendingDestroy edge 从 incident index 排除后，下一次授权 Body lifecycle split。
- [x] 4.4 新增测试：candidate source 的 incident buffer 包含无关 edge tag 时，Body lifecycle 验证 tag 后忽略该 edge。
- [x] 4.5 新增测试：candidate source 的 incident buffer 包含 missing / unavailable edge 时，Body lifecycle 忽略该 edge。
- [x] 4.6 新增测试：大量无关 edge 存在时，单个 affected body local reconcile 不改变无关 body identity。
- [x] 4.7 新增测试：full fallback reconcile 也能通过 incident adjacency 得到与原 edge scan 相同的 connected components。
- [x] 4.8 新增测试：GameplayRigidBodyRelationAdapter 的 port create 链路仍能同 tick 形成 rigid body。

## 5. Incident adjacency reconcile 实现

- [x] 5.1 调整 `RigidBodyLifecycleSystem` 顺序到 `GraphIncidentIndexBuildSystem` 之后。
- [x] 5.2 调整 `HealthBodyLifecycleSystem` 顺序到 `GraphIncidentIndexBuildSystem` 之后。
- [x] 5.3 保持 `RigidBodyGraphDirtySystem` / `HealthBodyGraphDirtySystem` 仍在 `GraphLifecycleSystem` 之前读取 graph request。
- [x] 5.4 在 `ScopedBodyLifecycleSystem<TScope, TEdgeTag>` 中新增从 `GraphIncidentEdge` 读取邻接的 helper。
- [x] 5.5 邻接 helper 必须验证 edge entity 存在且可用。
- [x] 5.6 邻接 helper 必须验证 edge 带 `GraphEdge`。
- [x] 5.7 邻接 helper 必须验证 edge 带 `TEdgeTag`。
- [x] 5.8 邻接 helper 必须验证两个 endpoint 可用。
- [x] 5.9 邻接 helper 必须验证 opposite endpoint 仍有 `BodySourceTag<TScope>`。
- [x] 5.10 将 local candidate expansion 从扫描 `edgeQuery` 改为 incident adjacency 遍历。
- [x] 5.11 将 local connected components 从扫描 `edgeQuery` 改为 incident adjacency union。
- [x] 5.12 将 full fallback connected components 从扫描 `edgeQuery` 改为 incident adjacency union。
- [x] 5.13 删除或停用 Body lifecycle 中为连通性扫描全部 scope edge 的 hot path helper。
- [x] 5.14 确认没有新增长期邻接缓存或跨 tick NativeContainer。

## 6. Owner index affected set 测试

- [x] 6.1 新增测试：source declare 创建新 body 后，owner index patch 只给新 source 写 `BodyMemberOwner<TScope>`。
- [x] 6.2 新增测试：source revoke 后，owner index patch 移除 revoked member 的 owner。
- [x] 6.3 新增测试：edge create merge 后，owner index patch 把两个 component 的 members 指向复用后的 body。
- [x] 6.4 新增测试：edge retag / destroy split 后，owner index patch 把 split members 指向各自新 body。
- [x] 6.5 新增测试：body retire 后，owner index patch 移除 retired old members 的 owner。
- [x] 6.6 新增测试：有 owner affected set 时，不触发全 scope owner index clear + rebuild。
- [x] 6.7 新增测试：只有 `BodyMemberOwnerIndexDirtyTag<TScope>`、没有 owner affected set 时，保留 full owner index rebuild fallback。
- [x] 6.8 新增测试：owner index patch 不写 `BodyMember`、`BodyDirtyTag<TScope>`、`GraphEdge`、`GridPosition` 或 Behavior facts。
- [x] 6.9 新增 resolver 回归测试：owner index patch 后 TargetScopedBody 仍读到正确 body。
- [x] 6.10 新增 resolver 回归测试：owner index patch 后 IncidentEdgeScopedBody 不返回已 split 的旧 body。

## 7. Owner index affected set 实现

- [x] 7.1 新增 owner index affected body buffer 或等价组件。
- [x] 7.2 新增 owner index affected member buffer 或等价组件。
- [x] 7.3 注册 Rigid / Health 两组 closed generic owner index affected components。
- [x] 7.4 Body lifecycle 在 create body 时记录新 body 和新 members。
- [x] 7.5 Body lifecycle 在 patch body 前记录旧 members。
- [x] 7.6 Body lifecycle 在 patch body 后记录新 members。
- [x] 7.7 Body lifecycle 在 retire body 前记录 old body 和 old members。
- [x] 7.8 Body lifecycle 在 split / merge 时记录所有 affected old/new body。
- [x] 7.9 `ScopedBodyMemberOwnerIndexSystem<TScope>` 有 owner affected set 时先移除 affected members 的旧 owner。
- [x] 7.10 `ScopedBodyMemberOwnerIndexSystem<TScope>` 再从 affected bodies 的当前 `BodyMember` 写入新的 owner。
- [x] 7.11 owner index patch 跳过 unavailable body 和 unavailable member。
- [x] 7.12 owner index patch 处理同一 member 被多个 affected body 写入时的 ambiguous 标记。
- [x] 7.13 owner index patch 完成后清理 owner affected set。
- [x] 7.14 owner index dirty 存在但没有 owner affected set 时，保留现有 full rebuild fallback。
- [x] 7.15 full rebuild fallback 完成后也清理 dirty tag。

## 8. 回归集成测试

- [x] 8.1 更新 `BodyLifecycleSystemTests` 中直接写内部 Body facts 的 helper。
- [x] 8.2 更新 `GameplayBodyRelationAdapterTests`，确保 Health / Rigid adapter 仍通过 grant / source command 落地 source。
- [x] 8.3 更新 `GameplayRigidBodyRelationAdapterTests`，确保 port edge create 后 body merge 仍成立。
- [x] 8.4 更新 `MovePushDebugPlaytestTests`，确保 Actor + Box 连接、断开、移动仍走标准 Relation Protocol / Graph request / Body patch。
- [x] 8.5 更新 `BehaviorPropagationResolverTests`，确保 resolver 不依赖 owner index full rebuild。
- [x] 8.6 更新 `EcsHotPathQueryHygieneTests`，禁止 Body lifecycle helper 重新引入 create query 或长期临时缓存。
- [x] 8.7 增加性能保护型测试：大量无关 source / body / edge 存在时，单点 affected reconcile 保持无关 Body identity。

## 9. 文档更新

- [x] 9.1 更新 `docs/Path/Domain/Relation/body-path.md`，记录 source coverage 自动审计移除，正式 dirty 来源收口到 source command / graph request / destroy dirty。
- [x] 9.2 更新 `docs/Path/Domain/Relation/body-path.md`，记录 Body lifecycle 通过 `GraphIncidentEdge` 做邻接遍历。
- [x] 9.3 更新 `docs/Path/Domain/Relation/body-path.md`，记录 owner index affected patch 和 full rebuild fallback。
- [x] 9.4 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，说明 Body 可以只读 `GraphIncidentEdge`，但必须验证当前 Graph facts。
- [x] 9.5 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md`，同步 Relation Body / Graph incident index / owner index 的新顺序。
- [x] 9.6 检查 `docs/Path/Service/Gameplay/Relation/rigid-body-relation-adapter-path.md` 是否需要同步同 tick port edge merge 顺序。
- [x] 9.7 运行 Path 链接检查并修正本 change 引入的依赖问题。

## 10. 验证

- [x] 10.1 运行 `openspec validate refactor-relation-body-derived-hot-path --strict --no-interactive`。
- [x] 10.2 通过 UnityMCP 运行 EditMode 测试 `BodyLifecycleSystemTests`，禁止 batchmode。
- [x] 10.3 通过 UnityMCP 运行 EditMode 测试 `GraphLifecycleSystemTests`，禁止 batchmode。
- [x] 10.4 通过 UnityMCP 运行 EditMode 测试 `BehaviorPropagationResolverTests`，禁止 batchmode。
- [x] 10.5 通过 UnityMCP 运行 EditMode 测试 `GameplayBodyRelationAdapterTests`，禁止 batchmode。
- [x] 10.6 通过 UnityMCP 运行 EditMode 测试 `GameplayRigidBodyRelationAdapterTests`，禁止 batchmode。
- [x] 10.7 通过 UnityMCP 运行 EditMode 测试 `MovePushDebugPlaytestTests`，禁止 batchmode。
- [x] 10.8 通过 UnityMCP 运行 EditMode 测试 `EcsHotPathQueryHygieneTests`，禁止 batchmode。
- [ ] 10.9 手动端到端验证：在 `MovePushDebug` 中放置约 80 个 rigid source / port tile，Full Tick 后记录 `RigidBodySourceDirtySystem`、`RigidBodyLifecycleSystem`、`RigidBodyMemberOwnerIndexSystem`、`GameplayRelationUpdateSystemGroup` 耗时。
- [ ] 10.10 手动端到端验证：只新增一个连接，确认 Body lifecycle / owner index 成本不随全场 edge / body 数量线性增长。
- [ ] 10.11 手动端到端验证：只移除一个连接并推进 Cleanup + 下一次 Full Tick，确认 split 后 resolver / MovePush 读取新 membership。
- [ ] 10.12 手动端到端验证：没有 source command、graph request、destroy event 的稳定 ActiveGameplay tick 中，`RigidBodySourceDirtySystem` 不再出现 coverage 扫描峰值。
- [ ] 10.13 所有自动测试和手动验证完成后，再将本 checklist 全部更新为 `- [x]`。

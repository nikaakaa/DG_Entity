## 1. 准备与边界确认

- [x] 1.1 阅读本 change 的 `proposal.md`、`design.md`、`tasks.md` 和 spec delta。
- [x] 1.2 确认用户批准 proposal 后再进入实现阶段。
- [x] 1.3 阅读 `refactor-relation-body-dirty-hot-path`，确认本 change 依赖 graph/source/destroy dirty gate，不重复实现稳定帧 dirty 发现。
- [x] 1.4 阅读 `ScopedBodyLifecycleSystem.cs`，记录当前全 scope source / edge / body reconcile 流程。
- [x] 1.5 阅读 `ScopedBodySourceDirtySystem.cs`，确认 source coverage 补偿当前仍可能产生 coarse dirty。
- [x] 1.6 阅读 `ScopedBodyGraphDirtySystem.cs`，确认 graph request dirty bridge 能提供 affected endpoints / old body。
- [x] 1.7 阅读 `ScopedBodyDirtyFromDestroySystem.cs`，确认 destroy dirty 能提供 source / edge / endpoint / old body。
- [x] 1.8 阅读 `ScopedBodyMemberOwnerIndexSystem.cs`，确认 owner index 仍由 lifecycle 后的 dirty gate 重建。
- [x] 1.9 确认本 change 不新增长期 Graph adjacency cache、不新增分帧调度器、不改 BehaviorConsequenceResolve。

## 2. Affected set 组件与测试

- [x] 2.1 设计 scoped affected set 的最小组件形状，优先使用 singleton dynamic buffer 或等价小型结构。
- [x] 2.2 新增 `BodyAffectedSource<TScope>` 或等价 affected source 记录。
- [x] 2.3 新增 `BodyAffectedEndpoint<TScope>` 或等价 affected endpoint 记录。
- [x] 2.4 新增 `BodyAffectedEdge<TScope>` 或等价 affected edge 记录。
- [x] 2.5 新增 `BodyAffectedBody<TScope>` 或等价 affected old body 记录。
- [x] 2.6 注册 Rigid / Health 两组 closed generic affected components。
- [x] 2.7 新增测试：source declare 记录 affected source。
- [x] 2.8 新增测试：source revoke 记录 affected source 和 old body。
- [x] 2.9 新增测试：graph create 记录两个 endpoint 和相关 old body。
- [x] 2.10 新增测试：graph destroy 记录 edge endpoints 和 old body。
- [x] 2.11 新增测试：graph retag 移除 scope edge tag 时记录 old body。
- [x] 2.12 新增测试：cleanup destroy source / endpoint / edge 时记录 affected set。
- [x] 2.13 新增测试：不同 scope 的 affected set 不互相污染。
- [x] 2.14 新增测试：affected set 可以在 lifecycle 消费后清理。

## 3. Dirty 来源接入 affected set

- [x] 3.1 在 source command 或 source dirty 入口成功添加 `BodySourceTag<TScope>` 时记录 affected source。
- [x] 3.2 在 source command 或 source dirty 入口移除 `BodySourceTag<TScope>` 时记录 affected source。
- [x] 3.3 source 变更时通过 `BodyMemberOwner<TScope>` 记录 source 所在 old body。
- [x] 3.4 graph create dirty 时记录 request A/B endpoint。
- [x] 3.5 graph create dirty 时通过 `BodyMemberOwner<TScope>` 记录 A/B 所在 old body。
- [x] 3.6 graph destroy dirty 时读取目标 `GraphEdge`，记录 edge、A/B endpoint 和 A/B 所在 old body。
- [x] 3.7 graph retag dirty 时在旧 tag / 新 tag 变化的 scope 记录 edge、endpoint 和 old body。
- [x] 3.8 cleanup source destroy 时记录 target source 和 old body。
- [x] 3.9 cleanup edge destroy 时记录 edge、endpoint 和 old body。
- [x] 3.10 cleanup endpoint destroy 时记录 endpoint 和 endpoint 所在 old body。
- [x] 3.11 cleanup body destroy 时记录 affected old body。
- [x] 3.12 所有 affected 写入保持 Body 模块职责，不让 Graph lifecycle 写 Body affected set。

## 4. Lifecycle 局部 reconcile 测试

- [x] 4.1 新增测试：affected source declare 创建单成员 body，且无关 body 保持同一 entity / member buffer。
- [x] 4.2 新增测试：affected source revoke 从旧 body 移除成员，旧 body 仍有成员时 patch 原 body。
- [x] 4.3 新增测试：affected source revoke 后旧 body 无成员时 retire old body，并走 DeferredDestroy。
- [x] 4.4 新增测试：edge create 合并两个 affected old bodies，并复用稳定 body identity。
- [x] 4.5 新增测试：edge create 只影响 affected bodies，不重建无关 body。
- [x] 4.6 新增测试：edge destroy 在 affected old body 内 split 成多个 bodies。
- [x] 4.7 新增测试：edge retag 移除 hard tag 后 rigid body split。
- [x] 4.8 新增测试：endpoint destroy 后 unavailable endpoint 被排除，剩余 source 保持有效 body。
- [x] 4.9 新增测试：affected set 缺失但 `BodyDirtyTag<TScope>` 存在时 fallback 全量 reconcile。
- [x] 4.10 新增测试：局部 reconcile 后写 `BodyMemberOwnerIndexDirtyTag<TScope>`。
- [x] 4.11 新增测试：局部 reconcile 消费并清理 `BodyDirtyTag<TScope>` 与 affected set。
- [x] 4.12 新增测试：局部 reconcile 不写 Graph / Grid / Behavior / Presentation facts。

## 5. Lifecycle 局部 reconcile 实现

- [x] 5.1 在 lifecycle 入口判断是否存在 affected set。
- [x] 5.2 没有 affected set 时保留当前全量 fallback reconcile。
- [x] 5.3 有 affected set 时收集 affected old bodies。
- [x] 5.4 从 affected old bodies 收集当前仍存在的旧 members。
- [x] 5.5 将 affected sources / endpoints 中仍有 `BodySourceTag<TScope>` 且可用的 entity 加入 candidate set。
- [x] 5.6 构建 candidate source index，不包含缺失 source 资格或不可用 entity。
- [x] 5.7 扫描当前可用 `GraphEdge + TEdgeTag`，只保留两端都在 candidate set 的 edge。
- [x] 5.8 在 candidate set 内计算 connected components。
- [x] 5.9 为每个 component 选择可复用 old body identity。
- [x] 5.10 对可复用 body patch `BodyMember` buffer。
- [x] 5.11 为 split / new component 创建新 Body entity。
- [x] 5.12 对无剩余 component 的 old body 移除 Body 组件并通过 EntityLifecycle 请求销毁。
- [x] 5.13 按现有事件语义发出 BodyCreated / BodyChanged / BodyMerged / BodySplit / BodyDestroyed。
- [x] 5.14 reconcile 完成后写 owner index dirty。
- [x] 5.15 reconcile 完成后清理 scoped affected set 和 dirty tag。
- [x] 5.16 保持临时 lookup 生命周期只限本次 update。
- [x] 5.17 将 Rigid / Health destroy dirty concrete systems 放到 `TickCommitSystemGroup`，晚于 `DeferredDestroySystem` 消费 `EntityDestroyingEvent` 并让下一次授权的 Body lifecycle 消费 affected set。

## 6. 回归集成测试

- [x] 6.1 更新既有 Body lifecycle 测试 helper，直接写内部 Body facts 时显式创建 affected set 或使用 full fallback。
- [x] 6.2 跑并修复 `BodyLifecycleSystemTests` 中受局部 reconcile 影响的断言。
- [x] 6.3 补 `BehaviorPropagationResolverTests`：局部 reconcile + owner index rebuild 后 TargetScopedBody 仍解析正确。
- [x] 6.4 补 `BehaviorPropagationResolverTests`：局部 split 后 IncidentEdgeScopedBody 不返回已断开的 body。
- [x] 6.5 补 `MovePushDebugPlaytestTests`：新增 / 删除 rigid port 后组合体仍按标准链路移动。
- [x] 6.6 补性能保护型测试：大量无关 body 存在时，局部 reconcile 不改变无关 body identity。

## 7. 文档更新

- [x] 7.1 更新 `docs/Path/Domain/Relation/body-path.md`，记录 affected set 与 local reconcile 流程。
- [x] 7.2 更新 `docs/Path/Domain/Relation/body-path.md`，说明 fallback 全量 reconcile 的保留条件。
- [x] 7.3 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md`，说明 Body 真 dirty 后优先局部 reconcile。
- [x] 7.4 检查 `docs/Path/Service/Behavior/behavior-movement-reducer-path.md` 是否需要补充 Body identity 稳定性说明。
- [x] 7.5 检查 `docs/Path/Service/Gameplay/Relation/rigid-body-relation-adapter-path.md` 是否需要同步“adapter 不写 affected set，只走 Relation Protocol / Graph request”。
- [x] 7.6 运行 Path 链接检查并修正本 change 引入的依赖问题。

## 8. 验证

- [x] 8.1 运行 `openspec validate refactor-relation-body-local-reconcile --strict --no-interactive`。
- [x] 8.2 通过 UnityMCP 运行 EditMode 测试 `BodyLifecycleSystemTests`，禁止 batchmode。
- [x] 8.3 通过 UnityMCP 运行 EditMode 测试 `BehaviorPropagationResolverTests`，禁止 batchmode。
- [x] 8.4 通过 UnityMCP 运行 EditMode 测试 `MovePushDebugPlaytestTests` 或覆盖 rigid body 组合体的 MovePush 测试，禁止 batchmode。
- [x] 8.5 通过 UnityMCP 运行 EditMode 测试 `GameplayBodyRelationAdapterTests`，禁止 batchmode。
- [ ] 8.6 手动端到端验证：在 `MovePushDebug` 中放置约 80 个 rigid source / port tile，Full Tick 后记录 `RigidBodySourceDirtySystem`、`RigidBodyLifecycleSystem`、`GameplayRelationUpdateSystemGroup` 耗时。
- [ ] 8.7 手动端到端验证：只新增一个连接或移除一个连接，确认 profiler 中 Body lifecycle 不再按全 scope 成本增长。
- [ ] 8.8 手动端到端验证：删除连接导致 split 后，移动 / 推箱 resolver 读取到新的 Body membership。
- [ ] 8.9 所有自动测试和手动验证完成后，再将本 checklist 全部更新为 `- [x]`。

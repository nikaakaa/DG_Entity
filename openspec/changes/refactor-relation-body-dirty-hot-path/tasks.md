## 1. 准备与边界确认

- [ ] 1.1 阅读本 change 的 `proposal.md`、`design.md` 和 `tasks.md`。
- [ ] 1.2 确认用户已批准本 proposal 后再进入实现阶段。
- [ ] 1.3 阅读 `SimulationTickSystem.cs`，确认默认空管线使用 `TickPipelineFlags.Cleanup`。
- [ ] 1.4 阅读 `ScopedBodyGraphDirtySystem.cs`，记录当前全量扫描入口和复杂度来源。
- [ ] 1.5 阅读 `ScopedBodySourceDirtySystem.cs`，确认 source coverage 补偿当前也响应 Cleanup。
- [ ] 1.6 阅读 `ScopedBodyDirtyFromDestroySystem.cs`，确认 cleanup destroy dirty 依赖 `EntityDestroyingEvent`。
- [ ] 1.7 阅读 `ScopedBodyMemberOwnerIndexSystem.cs`，确认 owner index 当前每 tick 清空重建。
- [ ] 1.8 阅读 `GraphLifecycleSystem.cs`，确认 Graph 模块仍不写 `BodyDirtyTag<TScope>`。
- [ ] 1.9 确认本 change 不实现局部 Body rebuild、不新增持久 graph/body cache、不改 GE adapter 语义、不改 TickPipeline 默认 Cleanup 策略。

## 2. EditMode 回归测试

- [ ] 2.1 新增测试：`GraphCreateRequest + HardEdgeTag` 会在 Graph lifecycle 前标记 `BodyDirtyTag<RigidBodyScopeTag>`。
- [ ] 2.2 新增测试：`GraphCreateRequest + HealthEdgeTag` 只标记 `BodyDirtyTag<HealthBodyScopeTag>`。
- [ ] 2.3 新增测试：无 scope edge tag 的 `GraphCreateRequest` 不标记 rigid / health dirty。
- [ ] 2.4 新增测试：`GraphRetagRequest` 给 edge 新增 `HardEdgeTag` 时标记 rigid dirty。
- [ ] 2.5 新增测试：`GraphRetagRequest` 从 edge 移除 `HardEdgeTag` 时标记 rigid dirty。
- [ ] 2.6 新增测试：`GraphRetagRequest` 保持 `HardEdgeTag` 不变时不额外标记 rigid dirty。
- [ ] 2.7 新增测试：`GraphDestroyRequest` 目标 edge 带 `HardEdgeTag` 时标记 rigid dirty。
- [ ] 2.8 新增测试：`GraphDestroyRequest` 目标 edge 不带 scope edge tag 时不标记 rigid / health dirty。
- [ ] 2.9 新增测试：missing / pending graph request target 不破坏系统，允许 conservative dirty 但不能写 Graph / Body 权威事实。
- [ ] 2.10 新增测试：空 Cleanup 管线中没有 `EntityDestroyingEvent` 时，graph dirty bridge 不写 `BodyDirtyTag<TScope>`。
- [ ] 2.11 新增测试：稳定 ActiveGameplay 中没有 graph request / source command change / destroy event 时，graph dirty bridge 不写 `BodyDirtyTag<TScope>`。
- [ ] 2.12 新增测试：source coverage 补偿不在空 Cleanup 管线中全量标记 dirty。
- [ ] 2.13 新增测试：`EntityDestroyingEvent` 指向 hard edge 或 hard edge endpoint 时，Cleanup 仍标记 rigid dirty。
- [ ] 2.14 新增测试：Body lifecycle 没有 dirty 时，`ScopedBodyMemberOwnerIndexSystem<TScope>` 不清空或重建 `BodyMemberOwner<TScope>`。
- [ ] 2.15 新增测试：Body lifecycle reconcile 后，owner index dirty 触发 `BodyMemberOwner<TScope>` 重建并随后清除 index dirty。
- [ ] 2.16 新增测试：owner index gate 后 TargetScopedBody / IncidentEdgeScopedBody resolver 仍能读取稳定 `BodyMemberOwner<TScope>`。
- [ ] 2.17 更新既有 Body lifecycle / Gameplay body adapter 测试 helper，让直接构造内部 Body facts 的测试显式触发 owner index dirty。

## 3. Body graph dirty 实现

- [ ] 3.1 在 Body 组件中新增或等价定义 `BodyMemberOwnerIndexDirtyTag<TScope>`。
- [ ] 3.2 注册 `BodyMemberOwnerIndexDirtyTag<RigidBodyScopeTag>` closed generic component。
- [ ] 3.3 注册 `BodyMemberOwnerIndexDirtyTag<HealthBodyScopeTag>` closed generic component。
- [ ] 3.4 新增或改造 scoped graph request dirty 系统，读取 `GraphCreateRequest` 并按 request 上的 edge tag 标记对应 scope dirty。
- [ ] 3.5 在 graph request dirty 系统中读取 `GraphRetagRequest`，比较目标 edge 旧 tag 与 request 新 tag，标记受影响 scope dirty。
- [ ] 3.6 在 graph request dirty 系统中读取 `GraphDestroyRequest`，按目标 edge 当前 scope tag 标记对应 scope dirty。
- [ ] 3.7 确保 graph request dirty 系统只在 `ActiveGameplay` 授权阶段处理 graph request。
- [ ] 3.8 确保 graph request dirty 系统运行在 `GraphLifecycleSystem` 之前、Gameplay relation adapters 与 Relation Protocol request 生产之后。
- [ ] 3.9 保持 `GraphLifecycleSystem` 不写 `BodyDirtyTag<TScope>`。
- [ ] 3.10 调整 `ScopedBodyGraphDirtySystem<TScope, TEdgeTag>`，避免稳定 ActiveGameplay 和空 Cleanup 管线全量审计 Graph / Body。
- [ ] 3.11 收窄 `ScopedBodySourceDirtySystem<TScope>` 的 Cleanup 行为，避免空 Cleanup 管线全量扫描 source / body coverage。
- [ ] 3.12 保持 `ScopedBodySourceCommandSystem<TScope>` 成功增删最终 source fact 时继续写 `BodyDirtyTag<TScope>`。
- [ ] 3.13 保持 `ScopedBodyDirtyFromDestroySystem<TScope, TEdgeTag>` 在 cleanup 中通过 `EntityDestroyingEvent` 处理 source / edge / endpoint / body 销毁影响。

## 4. Owner index gate 实现

- [ ] 4.1 在 `ScopedBodyLifecycleSystem<TScope, TEdgeTag>` 真实执行 reconcile 后写 `BodyMemberOwnerIndexDirtyTag<TScope>`。
- [ ] 4.2 如果 lifecycle 因没有 `BodyDirtyTag<TScope>` 或未授权 tick 而跳过，不写 owner index dirty。
- [ ] 4.3 修改 `ScopedBodyMemberOwnerIndexSystem<TScope>`，要求 `TickPipelineEvent` 和 `BodyMemberOwnerIndexDirtyTag<TScope>` 才运行重建。
- [ ] 4.4 owner index system 重建完成后清除 `BodyMemberOwnerIndexDirtyTag<TScope>`。
- [ ] 4.5 确认 owner index system 仍只写 `BodyMemberOwner<TScope>`，不写 Body / Graph / Grid / Behavior facts。

## 5. 文档更新

- [ ] 5.1 更新 `docs/Path/Domain/Relation/body-path.md`，记录 graph request dirty bridge 和 owner index dirty gate。
- [ ] 5.2 更新 `docs/Path/Domain/Relation/body-path.md`，明确 `RigidBodyGraphDirtySystem` 不再在稳定 ActiveGameplay 或空 Cleanup 管线全量审计 Graph / Body。
- [ ] 5.3 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，保持 Graph 不写 `BodyDirtyTag<TScope>`，并说明 Body 模块可读取 Graph request 标记 scoped dirty。
- [ ] 5.4 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md`，说明默认 Cleanup 管线存在但 Relation Body 重系统不能把空 Cleanup 当作全量审计授权。
- [ ] 5.5 检查 `docs/Path/Domain/Relation/relation-protocol-path.md` 是否需要同步 Body dirty flow；如需要则更新双向依赖描述。
- [ ] 5.6 检查 `docs/Path/Service/Gameplay/Relation/rigid-body-relation-adapter-path.md` 是否需要补充 profiler 后续结论。

## 6. 验证

- [ ] 6.1 运行 `openspec validate refactor-relation-body-dirty-hot-path --strict --no-interactive`。
- [ ] 6.2 通过 UnityMCP 运行 EditMode 测试 `BodyLifecycleSystemTests`，禁止 batchmode。
- [ ] 6.3 通过 UnityMCP 运行 EditMode 测试 `GameplayBodyRelationAdapterTests`，禁止 batchmode。
- [ ] 6.4 通过 UnityMCP 运行涉及 Body resolver 的 EditMode 测试，至少覆盖 `BehaviorPropagationResolverTests`。
- [ ] 6.5 通过 UnityMCP 运行涉及 MovePush 组合体链路的 EditMode 测试，至少覆盖 `MovePushDebugPlaytestTests` 中 rigid body 组合体场景。
- [ ] 6.6 手动端到端验证：在 `MovePushDebug` 中放置约 80 个带 rigid source / port 的 tile，Full Tick 后记录 `RigidBodyGraphDirtySystem`、`RigidBodyMemberOwnerIndexSystem`、`GameplayRelationUpdateSystemGroup` profiler 耗时。
- [ ] 6.7 手动端到端验证：连续多个无 graph/source/destroy 变化的普通帧和空 Cleanup 管线中，确认 `RigidBodyGraphDirtySystem` 不再持续占用约 12ms。
- [ ] 6.8 手动端到端验证：新增 / 移除 port GE 后，组合体仍通过 Graph / Body / Movement / Commit 标准链路移动。
- [ ] 6.9 所有自动测试和手动验证完成后，再将本 checklist 全部更新为 `- [x]`。

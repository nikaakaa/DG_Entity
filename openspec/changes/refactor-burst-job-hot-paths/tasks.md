## 1. Scope And Baseline

- [x] 1.1 阅读本 change 的 `proposal.md`、`design.md` 和 spec delta，确认只实现 approved Burst/job 热区。
- [x] 1.2 确认当前 active changes 中与 Body dirty、derived index dirty、adapter hot path、presentation materialization 的重叠范围。
- [x] 1.3 记录当前代码中已经存在的 Burst/job 入口，确认 `GridSpatialIndexBuildJob` 是现有唯一主要入口。
- [x] 1.4 确认本 change 不使用 unsafe、不新增 custom scheduler、不新增 EventBus、不新增跨帧 job queue。
- [x] 1.5 确认所有测试只能通过 UnityMCP 跑 Unity EditMode，禁止 batchmode。

## 2. Shared Job Test Utilities

- [x] 2.1 增加或复用 EditMode 测试工具，用于直接调用 Burst/job wrapper 并读取 unmanaged 输出。
- [x] 2.2 增加测试断言 helper，比较 job 输出和现有 decider 输出。
- [x] 2.3 增加编译可见性检查，确保新 job 类型在 runtime asmdef 中可被测试引用。
- [x] 2.4 避免测试 helper 写入生产 authority fact，测试只构造输入和验证输出。

## 3. Movement Reduction Job

- [x] 3.1 为 `BehaviorMovementReductionDecider` 增加 `[BurstCompile]` job wrapper。
- [x] 3.2 输入只包含当前 subject 的 unmanaged contribution snapshot。
- [x] 3.3 输出包含 reduction、source records、是否生成结果。
- [x] 3.4 系统 collect 阶段继续读取 `BehaviorMovementContribution` buffer。
- [x] 3.5 系统 job 阶段 schedule + complete reduction job。
- [x] 3.6 系统 apply 阶段继续写 `BehaviorMovementReduction`、`BehaviorMovementReductionSource`、generated tag、terminal 和 trace。
- [x] 3.7 EditMode 测试同方向 contribution 合并结果。
- [x] 3.8 EditMode 测试反方向 contribution neutralized 结果。
- [x] 3.9 EditMode 测试垂直方向 unresolved 结果。
- [x] 3.10 EditMode 测试 representative request 排序稳定。
- [x] 3.11 EditMode 测试 job 输出与原 decider 输出一致。

## 4. Movement Solve Job

- [x] 4.1 为 `BehaviorMovementSolveDecider` 增加 `[BurstCompile]` job wrapper。
- [x] 4.2 输入只包含 reduction、member snapshot、blocker snapshot、movement capability flags。
- [x] 4.3 输出包含 solve outcome、terminal detail、trace target、pushable blocker records。
- [x] 4.4 系统 collect 阶段继续读取 BodyMember、GridPosition、GridSpatialIndex、movement capability。
- [x] 4.5 系统 job 阶段 schedule + complete solve job。
- [x] 4.6 系统 apply 阶段继续写 outcome、pushable blocker buffer、generated tag、terminal 和 trace。
- [x] 4.7 EditMode 测试空目标格产生 `CanMove`。
- [x] 4.8 EditMode 测试非 pushable blocker 产生 `BlockedByObstacle`。
- [x] 4.9 EditMode 测试 pushable blocker 产生 `BlockedByPushable` 且输出 blocker body。
- [x] 4.10 EditMode 测试 missing member grid position 产生 invalid detail。
- [x] 4.11 EditMode 测试 job 输出与原 decider 输出一致。

## 5. Movement Plan Draft Job

- [x] 5.1 为 `BehaviorMovementPlanDraftBuilder` 增加 `[BurstCompile]` job wrapper。
- [x] 5.2 输入只包含 outcome、member snapshot、source snapshot、request ids。
- [x] 5.3 输出包含 displacement effects、plan sources、draft status。
- [x] 5.4 系统 collect 阶段继续读取 BodyMember、GridPosition、request、reduction source。
- [x] 5.5 系统 job 阶段 schedule + complete plan draft job。
- [x] 5.6 系统 apply 阶段继续通过 `BehaviorMovementGridPlanWriter` 写 plan、effect、source 和 trace。
- [x] 5.7 EditMode 测试多 member displacement effect 输出。
- [x] 5.8 EditMode 测试 missing grid position 不写 plan 并失败 request。
- [x] 5.9 EditMode 测试 associated source 仍被写入 plan source。
- [x] 5.10 EditMode 测试 job 输出与原 builder 输出一致。

## 6. GridSpatialIndex Scheduled Job

- [x] 6.1 将 `GridSpatialIndexBuildJob` 的系统执行从 `.Run()` 改为 approved schedule + complete。
- [x] 6.2 保持 dirty / fingerprint gate 不变。
- [x] 6.3 保持 persistent container 复用和 capacity 行为不变。
- [x] 6.4 确认 job 不读取 `EntityManager`、DynamicBuffer、GameObject 或 Presentation state。
- [x] 6.5 EditMode 测试无 dirty 且 fingerprint 未变化时不 schedule rebuild。
- [x] 6.6 EditMode 测试 dirty 后 schedule rebuild 并更新 cell occupant。
- [x] 6.7 EditMode 测试 blocker summary 与现有查询语义一致。

## 7. Graph Incident Index Job

- [x] 7.1 增加 incident rebuild input record，包含 edge、endpoint A、endpoint B 和 availability flags。
- [x] 7.2 增加 `[BurstCompile]` job 输出 endpoint incident records。
- [x] 7.3 系统 collect 阶段继续读取 GraphEdge 和 EntityLifecycle availability。
- [x] 7.4 系统 apply 阶段清空旧 `GraphIncidentEdge` buffer 并发布 job 输出。
- [x] 7.5 系统 apply 阶段继续清理 `GraphIncidentIndexDirtyTag`。
- [x] 7.6 EditMode 测试有效 edge 被写入两个 endpoint incident buffer。
- [x] 7.7 EditMode 测试 pending destroy edge 或 endpoint 不写 incident。
- [x] 7.8 EditMode 测试 cleanup tick 仍会 rebuild。
- [x] 7.9 EditMode 测试无 dirty 时不 rebuild。

## 8. Target Scoped Body Resolver Job

- [x] 8.1 增加 target scoped resolver request snapshot。
- [x] 8.2 增加 scoped body owner / member snapshot 输入，不在 job 中读取 `EntityManager`。
- [x] 8.3 增加 `[BurstCompile]` job 输出 resolve status、body 和需要追加的 member records。
- [x] 8.4 系统 collect 阶段继续处理 stage filter、terminal/result 已存在的过滤。
- [x] 8.5 系统 apply 阶段继续通过 `BehaviorResolverOutput` 写 result、body、members。
- [x] 8.6 EditMode 测试 target resolves to scoped body。
- [x] 8.7 EditMode 测试 missing target 或 missing body 失败语义不变。
- [x] 8.8 EditMode 测试 ambiguous body 失败语义不变。
- [x] 8.9 EditMode 测试 job 化后不会写 authority fact。

## 9. RigidBody Relation Adapter Job

- [x] 9.1 增加 adapter candidate unmanaged snapshot，包含 entity、cell、port mask、stable ordering key。
- [x] 9.2 增加 grant / pending grant / pending release / hard edge pair snapshot。
- [x] 9.3 增加 `[BurstCompile]` job 输出 grant intent、release intent、hard edge create intent。
- [x] 9.4 系统 collect 阶段继续读取 OwnedGameplayTag、GridPosition、GridPresence、现有 grant 和 edge facts。
- [x] 9.5 系统 job 阶段 schedule + complete adapter matching job。
- [x] 9.6 系统 apply 阶段继续通过 `RelationCrud` 写 grant / release / create edge request。
- [x] 9.7 保持 port 匹配规则、pair 去重、entity 排序规则不变。
- [x] 9.8 EditMode 测试 rigid source grant intent 输出。
- [x] 9.9 EditMode 测试缺失 rigid source 输出 release intent。
- [x] 9.10 EditMode 测试相邻互补 port 输出 hard edge create intent。
- [x] 9.11 EditMode 测试已有 hard edge 不重复输出 create intent。
- [x] 9.12 EditMode 测试 pending request 不重复输出 intent。

## 10. Integration And Regression Tests

- [x] 10.1 运行 UnityMCP EditMode `BehaviorMovementReducerTests`。
- [x] 10.2 运行 UnityMCP EditMode `BehaviorMovementSolveTests`。
- [x] 10.3 运行 UnityMCP EditMode `BehaviorMovementPlanBuildTests`。
- [x] 10.4 运行 UnityMCP EditMode `BehaviorPropagationResolverTests`。
- [x] 10.5 运行 UnityMCP EditMode `GameplayRigidBodyRelationAdapterTests`。
- [x] 10.6 运行 UnityMCP EditMode `GraphLifecycleSystemTests` 或 Graph incident 相关测试。
- [x] 10.7 运行 UnityMCP EditMode `GridSpatialIndexTests`。
- [x] 10.8 运行 UnityMCP EditMode `MovePushDebugPlaytestTests`。
- [x] 10.9 运行 UnityMCP EditMode `EcsHotPathQueryHygieneTests`。
- [x] 10.10 如果测试名不存在，先用 `rg` 找到对应测试类并记录实际运行名称。
- [x] 10.11 确认 Unity console 没有本 change 引入的 compile error。

## 11. Documentation

- [x] 11.1 更新 `docs/Path/Service/Behavior/behavior-movement-path.md` 或当前对应 Movement Path，记录 reduction / solve / plan draft 的 job 边界。
- [x] 11.2 更新 `docs/Path/Service/Behavior/behavior-propagation-resolver-path.md` 或当前对应 Resolver Path，记录 target scoped resolver job 边界。
- [x] 11.3 更新 `docs/Path/Service/Gameplay/gameplay-pipeline-contract-path.md`，记录 job 不新增 pipeline stage。
- [x] 11.4 更新 `docs/Path/Service/Gameplay/rigidbody-relation-adapter-path.md` 或当前对应 Relation Adapter Path。
- [x] 11.5 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，记录 incident rebuild job 边界。
- [x] 11.6 更新 `docs/Path/Domain/Grid/grid-spatial-index-path.md`，记录 scheduled job build。
- [x] 11.7 递归检查被谁依赖 / 依赖了谁，补齐双向依赖。

## 12. Manual Profiler Validation

- [ ] 12.1 在 `MovePushDebug` 或当前用户压力场景关闭 RuntimeWorldEditor 后采样普通帧。
- [ ] 12.2 在同场景触发授权 tick 高峰，采样 tick 帧。
- [ ] 12.3 记录 `TickServiceSystemGroup`、`BehaviorConsequenceResolveSystemGroup`、`BehaviorConsequenceRuleSystemGroup`、`BehaviorConsequenceReduceSystemGroup`、`BehaviorConsequenceDownstreamRequestSystemGroup`。
- [ ] 12.4 记录 `RigidTargetScopedBodyResolverSystem`、`GameplayRigidBodyRelationAdapterSystem`、`GraphIncidentIndexBuildSystem`、`GridSpatialIndexBuildSystem`。
- [ ] 12.5 对比改造前用户提供的高峰数据：PlayerLoop 约 29.83ms、Simulation 约 27.96ms、TickService 约 22.17ms。
- [ ] 12.6 开启 RuntimeWorldEditor 再采样一次，确认调试工具成本被单独记录，不混入 job 优化结论。
- [ ] 12.7 记录是否出现 job schedule/complete 迁移后的新主线程峰值。
- [ ] 12.8 若 Movement / Resolver / Adapter 仍有明显高峰，记录下一轮需要并行化或分帧的候选点。

## 13. OpenSpec Validation

- [x] 13.1 运行 `openspec validate refactor-burst-job-hot-paths --strict --no-interactive`。
- [x] 13.2 修复所有 OpenSpec 校验问题。
- [ ] 13.3 实现完成后确认所有自动测试、文档和手动验证项真实完成，再更新 checklist。

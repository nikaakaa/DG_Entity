## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认本 change 只重构已完成 Behavior Service 模块化契约。
- [x] 0.3 确认不实现 BehaviorExecutionPolicy / Gate / Interrupt。
- [x] 0.4 确认不实现 Rule Resolve / Consequence Resolve。
- [x] 0.5 确认不实现 Commit / Trace。
- [x] 0.6 确认不新增事件总线、runtime registry、反射扫描或并行 request 入口。
- [x] 0.7 确认预定义 group / cache 仍是派生视图，不是权威事实。
- [x] 0.8 确认本 change 不重命名 `BehaviorVm` tick flag、不迁移 `BehaviorClaimResourceKind` 到 `ResourceTypeId`、不重命名 `BehaviorPropagationResolver`。
- [x] 0.9 确认本 change 只拆出明确 priority 语义，不实现完整 params 系统。

## 1. 现状盘点

- [x] 1.1 盘点 Runtime 组件和系统，只确认其输入输出契约。
- [x] 1.2 盘点 Request / Result lifecycle 组件和系统，只确认 terminal/result/cleanup 契约。
- [x] 1.3 盘点 Resolver declaration / strategy / output / lookup 当前职责。
- [x] 1.4 盘点 Claim Candidate 当前映射规则。
- [x] 1.5 盘点 Claim Arbitration 当前裁决规则。
- [x] 1.6 列出现有中心系统硬编码具体类型的位置。
- [x] 1.7 列出现有语义待校准字段和命名：`Payload`、`BehaviorVm`、`BehaviorPropagationResolver`、`BehaviorResolveScope<TScope>`、`GridCell`、`MotionSlot`、`TagPolicy`。

## 2. Behavior Service 阶段接口

- [x] 2.1 定义或整理 Behavior Service 子阶段 group：request build / declaration、resolver declaration、resolver strategy、claim mapping、claim arbitration、result lifecycle、cleanup。
- [x] 2.2 保持现有系统顺序语义不变。
- [x] 2.3 确认所有行为系统仍只在 `TickPipelineEvent` 授权阶段运行。
- [x] 2.4 在文档和测试中明确 `BehaviorVm` flag 当前授权整个 Behavior Service 阶段，本 change 不做 tick flag rename。
- [x] 2.5 新增真实系统顺序测试，证明 runtime 当前 tick 生成 request 后仍能在同 tick 被 declaration / resolver / claim / arbitration / lifecycle 正确处理。

## 3. Request Build / Declaration 契约

- [x] 3.1 新增或整理 request declaration 组件，表达 request build 已处理、声明来源和配置占位。
- [x] 3.2 明确 Runtime 只创建 `BehaviorRequest` envelope，不直接依赖 Resolver / Claim / Arbitration 具体实现。
- [x] 3.3 设计 `RequestTypeId` 到声明系统的接入点，第一版允许 test-only 声明系统模拟配置表。
- [x] 3.4 测试 Runtime 创建的 request 可由 test-only declaration system 补齐 resolver marker / scope / claim 配置。
- [x] 3.5 测试新增 test-only request type 不修改 Runtime 核心系统。
- [x] 3.6 为 `BehaviorRequest` / `BehaviorStep` 拆出明确 `Priority` 或 `RequestPriority` 字段。
- [x] 3.7 保留 `Payload` 作为 legacy / param 占位时，确保 claim mapping 不再从 `Payload` 读取 priority。
- [x] 3.8 测试 claim candidate 使用明确 priority 字段，`Payload` 变化不会改变仲裁优先级。

## 4. Resolver 模块化契约

- [x] 4.1 将中心 resolver validation 限制为读取 declaration count，不硬编码具体 scope / group / edge filter 类型。
- [x] 4.2 确认 strategy declaration system 是新增 strategy 的唯一计数入口。
- [x] 4.3 确认 scope / group / cache declaration system 是新增作用域声明的唯一计数入口。
- [x] 4.4 确认 edge filter declaration system 是新增 edge filter 的唯一计数入口。
- [x] 4.5 新增 test-only resolver strategy，不修改 Runtime / Claim / Arbitration。
- [x] 4.6 新增 test-only scope / group declaration，不修改中心 validation。
- [x] 4.7 测试 missing / ambiguous strategy 仍确定性失败。
- [x] 4.8 测试 missing / ambiguous scope 或 group 仍确定性失败。
- [x] 4.9 测试 resolver 成功只写 `BehaviorResolveResult` / `BehaviorResolved*`，不创建成功 `BehaviorResult`。
- [x] 4.10 测试 resolver 不写 Grid / Tree / Graph / Body / Destroy 权威事实。
- [x] 4.11 保留 `BehaviorPropagationResolver` 文件名 / 类型名，只拆 declaration validation 与 resolver strategy 扩展接口。

## 5. Claim Mapping 模块化契约

- [x] 5.1 将 claim mapping 与 claim arbitration 的职责写成代码边界。
- [x] 5.2 抽出或新增 claim mapping 扩展点，让 mapper 只负责写 `BehaviorClaimCandidate`。
- [x] 5.3 保持现有 Body / Member / Edge 到 v0 claim 的映射语义不变。
- [x] 5.4 新增 test-only claim mapper，不修改 Resolver / Arbitration。
- [x] 5.5 测试新增 claim mapper 生成的 candidate 可被现有 arbitration 裁决。
- [x] 5.6 测试 claim mapper 不选择 winner、不创建 `BehaviorResult`、不写权威事实。
- [x] 5.7 本 change 保留 `BehaviorClaimResourceKind` enum，不迁移到 `ResourceTypeId`。
- [x] 5.8 在文档记录长期 ResourceTypeId / 可配置资源锁方向，并明确资源锁模型升级留给后续 change。

## 6. Claim Arbitration 契约

- [x] 6.1 确认 arbitration 只依赖 `BehaviorClaimCandidate`，不依赖 resolver 具体输出。
- [x] 6.2 修正或记录 `BehaviorRequestId.Value` 压缩比较风险，优先改为 tuple 比较。
- [x] 6.3 消除或显式隔离 `Entity.Index / Version` 作为仲裁最终 tie-break 的不确定风险。
- [x] 6.4 为 loser 增加非权威失败 detail 或 trace 占位，至少记录失败 resource key。
- [x] 6.5 测试相同 priority / stable id / request id 的冲突不会静默依赖 ECS query 顺序。
- [x] 6.6 测试 accepted intent 不创建成功 `BehaviorResult`。
- [x] 6.7 测试 loser 仍通过 request-result lifecycle 回链。

## 7. Accepted Intent 生命周期

- [x] 7.1 定义 accepted intent 的 pending 下游状态或明确现有 `BehaviorClaimArbitrated(Accepted=1)` 的临时语义。
- [x] 7.2 测试 accepted request 在未接入 Rule Resolve / Commit 前不会被 lifecycle 误清理为成功。
- [x] 7.3 测试 accepted request 不写 GridPosition / TreeChild / GraphEdge / BodyMember / PendingDestroy。
- [x] 7.4 在 Path 文档写明 accepted intent 不是最终成功，也不是 Presentation fact。

## 8. EditMode 回归测试

- [x] 8.1 运行 `BehaviorRuntimeKernelTests`。
- [x] 8.2 运行 `BehaviorProgramRuntimeFoundationTests`。
- [x] 8.3 运行 `BehaviorRequestLifecycleTests`。
- [x] 8.4 运行 `BehaviorPropagationResolverTests`。
- [x] 8.5 运行 `BehaviorClaimCandidateTests`。
- [x] 8.6 运行 `BehaviorClaimArbitrationTests`。
- [x] 8.7 运行新增 modular contract 测试。
- [x] 8.8 运行全量 Unity EditMode 测试。

## 9. 文档

- [x] 9.1 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`。
- [x] 9.2 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`。
- [x] 9.3 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`。
- [x] 9.4 如拆出新的 Behavior Path 文档，补齐 `依赖了谁` / `被谁依赖` 双向链。
- [x] 9.5 递归检查相关 Path 双向依赖。

## 10. 验证

- [x] 10.1 运行 Path dependency checker。
- [x] 10.2 运行 `openspec validate refactor-behavior-service-modular-contracts --strict --no-interactive`。
- [x] 10.3 手动验证：新增一个 test-only request type，通过 declaration 系统补齐 resolver / claim 声明，确认 Runtime、Resolver 中心、Arbitration 中心不需要修改。
- [x] 10.4 手动验证：新增一个 test-only resolver strategy 和 scope / group declaration，确认它只通过组件契约输出 `BehaviorResolved*`，Claim 和 Arbitration 无需感知具体策略。
- [x] 10.5 手动验证：新增一个 test-only claim mapper，确认它只输出 `BehaviorClaimCandidate`，现有 arbitration 可裁决并通过 lifecycle 返回 loser result。

## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认本 change 只做 Commit v0，不实现 Rigid Move Consequence Resolve。
- [x] 0.3 确认本 change 不实现 push、rebound、rope、多计划冲突或 Plan Arbitration。
- [x] 0.4 确认本 change 不实现 GA result branch；该能力由 `add-behavior-program-result-branching` 处理。
- [x] 0.5 确认 Commit 不把 `BehaviorAcceptedClaimIntent` 直接当作可写事实。

## 1. 数据契约

- [x] 1.1 新增 Behavior Commit 组件目录。
- [x] 1.2 定义 `BehaviorGridPositionCommitPlan` 或等价待提交计划。
- [x] 1.3 计划包含 `RequestId`。
- [x] 1.4 计划包含目标 entity。
- [x] 1.5 计划包含 expected `FromCell`。
- [x] 1.6 计划包含 target `ToCell`。
- [x] 1.7 计划包含 `PlanTick`。
- [x] 1.8 定义 `BehaviorCommitApplied` 或等价已提交状态。
- [x] 1.9 定义 `BehaviorCommitFailed` 或复用 `BehaviorRequestTerminal(CommitFailed)` 的失败状态说明。
- [x] 1.10 明确计划不是权威事实，只有 Commit 写入后的 `GridPosition` 才是事实。

## 2. 系统分组与 tick 授权

- [x] 2.1 新增 `BehaviorCommitSystemGroup` 或等价 Commit 阶段。
- [x] 2.2 将 Commit 阶段接入 `TickServiceSystemGroup` 内的 `BehaviorCommitSystemGroup`。
- [x] 2.3 确认 Commit 只在 `TickPipelineEvent.Flags` 包含 `Commit` 时运行。
- [x] 2.4 确认无 `Commit` flag 时计划保留且不写事实。
- [x] 2.5 确认 Commit 阶段不要求 `BehaviorVm` flag 才能写事实。
- [x] 2.6 确认 Commit 与 request-result lifecycle 的顺序能让 terminal request 后续统一生成 `BehaviorResult`。

## 3. Commit 成功路径

- [x] 3.1 查询未提交、未 terminal、带待提交计划的 request。
- [x] 3.2 校验 request id 与 plan request id 一致。
- [x] 3.3 校验 request 已通过 accepted intent 或等价上游通过标记。
- [x] 3.4 校验 target 可用。
- [x] 3.5 校验 target 拥有 `GridPosition`。
- [x] 3.6 校验 target 当前 `GridPosition` 等于计划 `FromCell`。
- [x] 3.7 写入 target `GridPosition = ToCell`。
- [x] 3.8 写入 `BehaviorCommitApplied`。
- [x] 3.9 在原 request 上标记 `BehaviorRequestTerminal(ResultKind = Succeeded)`。
- [x] 3.10 确认成功路径不直接创建 `BehaviorResult`。
- [x] 3.11 确认成功路径不直接恢复 runtime。

## 4. Commit 失败路径

- [x] 4.1 目标 entity 不可用时标记 `BehaviorRequestTerminal(Failed, CommitFailed)`。
- [x] 4.2 request 已 terminal 时 Commit 不覆盖已有 terminal。
- [x] 4.3 缺少 accepted intent 或等价通过标记时标记 `CommitFailed`。
- [x] 4.4 缺少 `GridPosition` 时标记 `CommitFailed`。
- [x] 4.5 当前 `GridPosition` 与计划 `FromCell` 不一致时标记 `CommitFailed`。
- [x] 4.6 同一 request 存在多个 grid position plan 时确定性失败或显式拒绝，不按 query 顺序挑一个。
- [x] 4.7 同一 target 同 tick 存在多个未提交 plan 时确定性失败或显式拒绝，不按 query 顺序挑 winner。
- [x] 4.8 失败路径不写任何 `GridPosition`。
- [x] 4.9 失败路径不直接创建 `BehaviorResult`。

## 5. 边界约束

- [x] 5.1 Commit 不写 `TreeChild`。
- [x] 5.2 Commit 不写 `GraphEdge`。
- [x] 5.3 Commit 不写 `BodyMember`。
- [x] 5.4 Commit 不写 `BodySourceTag<TScope>` / `BodyDirtyTag<TScope>`。
- [x] 5.5 Commit 不写 `PendingDestroy` / `DestroyRequest`。
- [x] 5.6 Commit 不写权威 GameplayTag。
- [x] 5.7 Commit 不创建 transient event。
- [x] 5.8 Commit 不新增行为入口或并行 request/result 输出路径。
- [x] 5.9 Commit 不执行 Program Runtime result branch。

## 6. EditMode 测试

- [x] 6.1 测试 Commit 写入单个 target 的 `GridPosition`。
- [x] 6.2 测试 Commit 成功后 request 进入 lifecycle 并生成 `BehaviorResult(Succeeded)`。
- [x] 6.3 测试无 `Commit` flag 时不提交。
- [x] 6.4 测试缺少 accepted intent 时不提交并产生 `CommitFailed`。
- [x] 6.5 测试 target pending destroy 时不提交并产生 `CommitFailed`。
- [x] 6.6 测试缺少 `GridPosition` 时不提交并产生 `CommitFailed`。
- [x] 6.7 测试 current cell 不等于 `FromCell` 时不提交并产生 `CommitFailed`。
- [x] 6.8 测试已 terminal request 不被 Commit 覆盖。
- [x] 6.9 测试同一 request 多个计划不按 query 顺序提交。
- [x] 6.10 测试同一 target 多个计划不按 query 顺序提交。
- [x] 6.11 测试 Commit 不直接创建 `BehaviorResult`，只由 lifecycle 创建。
- [x] 6.12 测试 Commit 不恢复 runtime。
- [x] 6.13 测试 Commit 不写 Tree / Graph / Body / Destroy / GameplayTag 权威事实。

## 7. 文档

- [x] 7.1 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md` 的 Commit v0 边界。
- [x] 7.2 新增 `docs/Path/Service/Behavior/behavior-commit-path.md` 并更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 的当前链路和下一步。
- [x] 7.3 检查并更新 `docs/Path/Domain/Grid/grid-spatial-index-path.md`，说明 Commit 写 GridPosition 后索引后续重建。
- [x] 7.4 检查并更新 `docs/Goal/layered-implementation-roadmap.md`。
- [x] 7.5 递归检查 Path 双向依赖。

## 8. 验证

- [x] 8.1 运行新增 `BehaviorCommitTests`。
- [x] 8.2 运行行为相关 EditMode 测试。
- [x] 8.3 运行全量 Unity EditMode 测试。
- [x] 8.4 运行 Path dependency checker。
- [x] 8.5 运行 `openspec validate add-behavior-commit-v0 --strict --no-interactive`。
- [x] 8.6 手动验证：构造一个已仲裁通过、已带 grid commit plan 的 request，推进 `Commit` tick，确认 target `GridPosition` 改变，request-result lifecycle 生成成功 `BehaviorResult`。
- [x] 8.7 手动验证：构造一个未通过 accepted intent 的 plan，推进 `Commit` tick，确认 `GridPosition` 不变，最终生成 `CommitFailed` result。

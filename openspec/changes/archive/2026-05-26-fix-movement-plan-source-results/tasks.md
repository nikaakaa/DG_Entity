## 1. 前置确认
- [x] 1.1 确认 `add-movement-aggregator` 当前实现已作为本 change 的基线。
- [x] 1.2 确认本 change 不做目录迁移，不实现 Wind / Conveyor / GE。
- [x] 1.3 确认本 change 不新增 EventBus、Motion 队列、独立 result path 或 Commit 旁路。
- [x] 1.4 确认 Pushable downstream PushRequest 仍不等待 downstream result。

## 2. 数据契约
- [x] 2.1 在 Plan 数据契约中新增 `BehaviorConsequencePlanSource` 或等价 source association。
- [x] 2.2 记录 `PlanId`、plan request id、source request id、source request entity、tick 和 source role。
- [x] 2.3 确认 plan source 不是权威事实，不跨 tick 作为世界状态。
- [x] 2.4 确认 plan source 不引用 MovePush 具体 request type。

## 3. Movement Plan Build
- [x] 3.1 移除 plan build 阶段提前 `CompleteNonRepresentativeSources` 的成功 terminal 写入。
- [x] 3.2 在 `CanMove` outcome 生成 final plan 时写入所有 aggregate source 对应的 plan source association。
- [x] 3.3 保持 representative source request 承载 final plan / effects / conflict keys。
- [x] 3.4 保持 Neutralized / Unresolved / Invalid 等无 final plan outcome 的 terminal 语义。

## 4. Plan Arbitration 传播
- [x] 4.1 Plan Arbitration rejected plan 时读取 plan source association。
- [x] 4.2 对所有未 terminal 的 associated source requests 写 `BehaviorRequestTerminal(Rejected, PlanRejected)`。
- [x] 4.3 不覆盖已经 terminal 的 source request。
- [x] 4.4 保持 Plan Arbitration 不创建 `BehaviorResult`。

## 5. Commit 传播
- [x] 5.1 Commit 成功 accepted plan 后读取 plan source association。
- [x] 5.2 对所有未 terminal 的 associated source requests 写 `BehaviorRequestTerminal(Succeeded)`。
- [x] 5.3 Commit 失败 accepted plan 后对所有未 terminal 的 associated source requests 写 `BehaviorRequestTerminal(Failed, CommitFailed)`。
- [x] 5.4 保持 Commit 不创建 `BehaviorResult`，不恢复 runtime。
- [x] 5.5 保持 Commit 是唯一 `GridPosition` 写入入口。

## 6. EditMode 自动测试
- [x] 6.1 测试同向多个 source 聚合后，plan build 不提前成功非代表 source。
- [x] 6.2 测试同向多个 source 聚合后，Commit 成功才让全部 source request 进入 Succeeded terminal。
- [x] 6.3 测试同向多个 source 聚合后，Plan Arbitration rejected 会让全部 source request 进入 Rejected terminal。
- [x] 6.4 测试同向多个 source 聚合后，Commit failed 会让全部 source request 进入 Failed terminal。
- [x] 6.5 测试已 terminal source request 不被 plan source propagation 覆盖。
- [x] 6.6 测试 request-result lifecycle 为 associated source requests 生成最终 `BehaviorResult`。
- [x] 6.7 测试 Pushable downstream PushRequest 路径仍按 `Succeeded / PushRequestCreated` 终结 source request。

## 7. 文档
- [x] 7.1 更新 `docs/Path/Service/Behavior/behavior-movement-aggregator-path.md`。
- [x] 7.2 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`。
- [x] 7.3 更新 `docs/Path/Service/Behavior/behavior-commit-path.md`。
- [x] 7.4 更新 `docs/Path/Service/Behavior/move-push-business-path.md`。
- [x] 7.5 递归检查并更新受影响 Path 的 `依赖了谁` / `被谁依赖`。

## 8. 验证
- [x] 8.1 运行 `BehaviorMovePushTests`。
- [x] 8.2 运行 `BehaviorConsequencePlanTests`。
- [x] 8.3 运行 `BehaviorCommitTests`。
- [x] 8.4 运行 `BehaviorRequestLifecycleTests`。
- [x] 8.5 运行 `openspec validate fix-movement-plan-source-results --strict --no-interactive`。
- [x] 8.6 运行 `openspec validate --all --strict --no-interactive`；如其他活跃 change 导致失败，记录原因。
- [x] 8.7 手动验证同 tick 两个同向 movement source 合成后，Commit 成功才让两个 source 都成功。
- [x] 8.8 手动验证同 tick 两个同向 movement source 合成后，Commit 失败不会出现一个 source 先成功的状态。

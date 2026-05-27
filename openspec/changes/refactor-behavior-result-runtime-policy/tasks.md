## 1. 前置确认
- [x] 1.1 读取本 change 的 `proposal.md`、`design.md`、`tasks.md` 和 spec delta。
- [x] 1.2 确认用户已批准本 proposal，且 apply 阶段可以开始。
- [x] 1.3 运行 `openspec show refactor-behavior-result-runtime-policy --json --deltas-only` 检查 delta 范围。
- [x] 1.4 确认本 change 不接 `EntityLifecycle.TryRequestDestroy`、不改变 ReadyTick 推导规则、不新增 ResultKind / CloseReason 枚举、不改 system group / UpdateBefore / UpdateAfter。
- [x] 1.5 确认本 change 不处理 Trace 反应式、Movement Terminal Authority、Push 派生语义、Plan 输出契约硬化等其它职责不明问题（属于另一组 change）。

## 2. 决策表与单元
- [x] 2.1 新建 `Service/Behavior/Pipeline/Result/BehaviorResultRuntimePolicy.cs`。
- [x] 2.2 定义 `BehaviorResultDecision` enum（`TooEarly` / `Deliver` / `Close`）。
- [x] 2.3 实现 `BehaviorResultRuntimePolicy.Decide(EntityManager, Entity resultEntity, BehaviorResult, uint currentTick, out Entity runtimeEntity, out BehaviorWaitRequest wait, out BehaviorResultCloseReason closeReason)`。
- [x] 2.4 决策表覆盖：`ReadyTick > currentTick → TooEarly`；找不到 runtime → `Close(RuntimeMissing)`；runtime terminal → `Close(RuntimeTerminal)`；非 `WaitingForRequest` 或缺 `BehaviorWaitRequest` → `Close(RuntimeNotWaiting)`；wait `RequestId` 不匹配 → `Close(RequestMismatch)`；其余 → `Deliver`。
- [x] 2.5 确认 `Decide` 是纯查询函数，不写任何 component / buffer，不改变 runtime / result / wait 状态。

## 3. Resolve 接入决策表
- [x] 3.1 修改 `BehaviorResultResolveSystem.OnUpdate`，循环里直接调 `BehaviorResultRuntimePolicy.Decide`。
- [x] 3.2 `TooEarly` 分支：跳过该 result，不写 closed / consumed。
- [x] 3.3 `Close(reason)` 分支：调用现有 `MarkResultClosed(resultEntity, reason, currentTick)`。
- [x] 3.4 `Deliver` 分支：使用返回的 `runtimeEntity` / `wait` 调 `ResolveResult`，并 `MarkResultConsumed`。
- [x] 3.5 删除 `BehaviorResultResolveSystem` 内已被 policy 取代的 runtime 状态判断分支与 `TryFindRuntime` 重复实现，保留 `ResolveResult` / `SetLastResult` / `SetWaitTick` / `MarkResultClosed` / `MarkResultConsumed`。
- [x] 3.6 确认 Resolve 仍只在 `TickPipelineEvent.Flags` 包含 `BehaviorVm` 时运行，UpdateAfter / UpdateBefore 关系不变。

## 4. Cleanup 重命名为 Retirement
- [x] 4.1 把文件 `BehaviorRequestResultCleanupSystem.cs` 重命名为 `BehaviorRequestResultRetirementSystem.cs`，类名同步改为 `BehaviorRequestResultRetirementSystem`。
- [x] 4.2 把方法 `CloseOrphanResults` 改名为 `RetireOrphanResults`，方法体改为调 `BehaviorResultRuntimePolicy.Decide`：`TooEarly` 跳过；`Close(reason)` 写 `MarkResultClosed`；`Deliver` 写一条诊断 `BehaviorTraceWriter.Append`（`Stage = RequestLifecycle`，`Kind = Failed`，`Detail = RetireDeliverDiagnosis`），但不喂 runtime、不创建 result、不抢 Resolve 的活。
- [x] 4.3 删除该系统内已被 policy 取代的 `HasMatchingWaitingRuntime` / `GetCloseReason` 重复实现。
- [x] 4.4 保留 `CleanupConsumedRequests` / `CleanupConsumedResults` / `CleanupClosedResults` 三个销毁步骤，不改它们的销毁路径（仍 `EntityManager.DestroyEntity`，不接 DeferredDestroy）。
- [x] 4.5 确认系统仍只在 `TickPipelineEvent.Flags` 包含 `Cleanup` 时运行，仍 `[UpdateInGroup(typeof(TickServiceSystemGroup))]`、`[UpdateAfter(typeof(BehaviorRequestResultLifecycleSystem))]`，不改 system group 关系。
- [x] 4.6 全仓搜索 `BehaviorRequestResultCleanupSystem` 并替换为 `BehaviorRequestResultRetirementSystem`（代码 / 测试 / Path 文档 / 注释 / spec delta）。

## 5. EditMode 测试
- [x] 5.1 新增 `BehaviorResultRuntimePolicyTests`，对 `Decide` 决策表逐分支单测：`TooEarly` / `RuntimeMissing` / `RuntimeTerminal`（Finished / Failed / Interrupted 三种）/ `RuntimeNotWaiting`（非 WaitingForRequest 与缺 wait 各一例）/ `RequestMismatch` / `Deliver`。每个用例只构造最小的 runtime / wait / result 数据，断言返回值与 out 参数。
- [x] 5.2 测试 `Decide` 不修改任何 component / buffer：调用前后比较 runtime / result / wait 数据 byte-equal。
- [x] 5.3 跑现有 `BehaviorRequestLifecycleTests`，确认 terminal failure → result emission → consume 流程不变。
- [x] 5.4 跑现有 `BehaviorClaimArbitrationTests` / `BehaviorClaimCandidateTests`，确认 `Count<BehaviorResult>()` 断言仍成立。
- [x] 5.5 跑现有 `BehaviorConsequencePlanTests` / `BehaviorCommitTests`，确认 plan / commit 链路 result 生命周期不偏差一帧。
- [x] 5.6 跑现有 `BehaviorMovePushTests`，确认派生 push 链路不受重构影响。
- [x] 5.7 跑现有 `MovePushDebugPlayerControlTests` / `RuntimeWorldEditorTests`，确认 `Count<BehaviorRequest>()` 断言不偏差。
- [x] 5.8 新增一例 retirement 决策回归测试：构造 ready result + runtime 已 Failed 的场景，跑到 `Cleanup` 阶段，断言 result 被打 `BehaviorResultClosed(RuntimeTerminal)` 然后销毁；与现有 Resolve 决策回归测试形成两点对照。

## 6. 文档更新
- [x] 6.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`：在已实现组件 / 当前流程 / 设计边界 / 测试清单中把 `BehaviorRequestResultCleanupSystem` 全部替换为 `BehaviorRequestResultRetirementSystem`，并补一段 "Result / Runtime 关系判断由 `BehaviorResultRuntimePolicy.Decide` 单点提供，Resolve 与 Retirement 各自在自己时机调用同一份决策表"。
- [x] 6.2 检查并更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 的 "依赖了谁" / "被谁依赖" 双向链接是否需要补充。
- [x] 6.3 全仓搜索其他 Path 文档对 `BehaviorRequestResultCleanupSystem` 的引用并同步更新；如果只是路径或文件名提及，按事实改写。

## 7. 自动验证
- [x] 7.1 运行 Unity EditMode 测试 `BehaviorResultRuntimePolicyTests`。
- [x] 7.2 运行 Unity EditMode 测试 `BehaviorRequestLifecycleTests`。
- [x] 7.3 运行 Unity EditMode 测试 `BehaviorClaimArbitrationTests`。
- [x] 7.4 运行 Unity EditMode 测试 `BehaviorClaimCandidateTests`。
- [x] 7.5 运行 Unity EditMode 测试 `BehaviorConsequencePlanTests`。
- [x] 7.6 运行 Unity EditMode 测试 `BehaviorCommitTests`。
- [x] 7.7 运行 Unity EditMode 测试 `BehaviorMovePushTests`。
- [x] 7.8 运行 Unity EditMode 测试 `MovePushDebugPlayerControlTests` 与 `RuntimeWorldEditorTests`。
- [x] 7.9 运行 `openspec validate refactor-behavior-result-runtime-policy --strict --no-interactive`。
- [x] 7.10 运行 `openspec validate --all --strict --no-interactive`。

## 8. 手动端到端验证
- [ ] 8.1 运行 `DG Entity/Debug/Setup Move Push Playtest`。
- [ ] 8.2 Play `BootStrap` 进入 `MovePushDebug`。
- [ ] 8.3 放置 `Actor(0,0)`，前方为空，执行 Move Right + Full Tick，确认 Actor 移动且 Runtime World Editor 能看到 request → result → consume 链路正常完结。
- [ ] 8.4 放置 `Wall(1,0)`，执行 Move Right + Full Tick，确认 request 进入 `BehaviorRequestTerminal(Blocked)`、最终 `BehaviorResult(Blocked)` 被 Resolve 消费，runtime 按配置分支跳转。
- [ ] 8.5 模拟 runtime 提前 terminate（如配置 actor 销毁）后再触发 result ready，确认 result 在 BehaviorVm 阶段被 Resolve 标 `Closed(RuntimeTerminal)` 或在 Cleanup 阶段被 Retirement 标 `Closed(RuntimeTerminal)`，不卡在世界里成为孤儿。
- [ ] 8.6 确认没有新的 EventBus、没有 transient `BehaviorResult`、没有绕过 EntityLifecycle 的销毁、没有新增 system group 或 tick flag。

## 9. 完成收尾
- [ ] 9.1 确认所有任务真实完成后，再把 checklist 改为 `- [x]`。
- [ ] 9.2 最终说明列出新增的 `BehaviorResultRuntimePolicy` 决策表覆盖范围、被重命名的系统、运行了哪些测试、手动验证方式和仍未实现的范围（不在本次范围的 Movement Terminal Authority、Trace 反应式、Push 派生语义、Plan 输出契约硬化）。

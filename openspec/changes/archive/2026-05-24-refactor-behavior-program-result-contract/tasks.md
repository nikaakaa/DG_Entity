## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认本 change 只收紧 Behavior Program Runtime result 契约，不新增行为入口。
- [x] 0.3 确认本 change 不实现 ResultSlot、WaitAny / WaitAll、多 pending request 或组合条件。
- [x] 0.4 确认 `BehaviorLastResult` 语义是 runtime-local latest request answer register。
- [x] 0.5 确认 `BranchOnLastResult` 读取后不清除 `BehaviorLastResult`。

## 1. Result continuation 契约

- [x] 1.1 在 runtime program 数据中移除或废弃 `ResultAdvanceMode` 对 `BehaviorStepAdvanceMode` 的复用。
- [x] 1.2 在 `BehaviorStep` 上新增 `ResultContinuationDelayTicks` 或等价字段。
- [x] 1.3 在 `BehaviorWaitRequest` 上保存 result continuation delay，而不是 step op enum。
- [x] 1.4 定义 `0` 表示 result 消费后同 tick 继续。
- [x] 1.5 定义 `N` 表示 result 消费后 `currentTick + N` 再继续。
- [x] 1.6 确认该 delay 不表示 action cost。
- [x] 1.7 确认该 delay 不替代 `BehaviorResult.ReadyTick`。
- [x] 1.8 确认该 delay 不影响 Commit 写事实时间。

## 2. Result resolve 行为

- [x] 2.1 调整 `BehaviorProgramRuntimeAdvanceSystem` 创建 request wait 时写入 continuation delay。
- [x] 2.2 调整 `BehaviorResultResolveSystem` 消费 matching result 后记录 / 覆盖 `BehaviorLastResult`。
- [x] 2.3 当 `ReadyTick > currentTick` 时仍等待 `ReadyTick`。
- [x] 2.4 当 `ResultContinuationDelayTicks = 0` 且 result 已 ready 时让 runtime 回到 `Running`。
- [x] 2.5 当 `ResultContinuationDelayTicks > 0` 时让 runtime 进入 `WaitingForTick`。
- [x] 2.6 恢复 tick 使用 `currentTick + ResultContinuationDelayTicks`。
- [x] 2.7 确认非 matching result 不覆盖 `BehaviorLastResult`。
- [x] 2.8 确认 terminal runtime 仍关闭 stale result，不恢复 runtime。

## 3. Reason match 契约

- [x] 3.1 新增 `BehaviorResultReasonMatchMode` 或等价 enum。
- [x] 3.2 为 `BehaviorResultTransition` 增加 `ReasonMatchMode`。
- [x] 3.3 将 exact reason 匹配表达为 `ReasonMatchMode = Exact` 且 `ReasonId` 相等。
- [x] 3.4 将 any reason 匹配表达为 `ReasonMatchMode = Any`。
- [x] 3.5 确认 `ReasonId = 0` 不再隐式表示 wildcard。
- [x] 3.6 确认 exact transition 优先于 any transition。
- [x] 3.7 更新现有 transition 测试 helper，显式写入 match mode。

## 4. BehaviorDefinition validator

- [x] 4.1 新增 BehaviorDefinition validator 的最小数据结构或静态校验入口。
- [x] 4.2 校验 `Jump.TargetStepIndex` 不能越界。
- [x] 4.3 校验 `BranchOnLastResult` 的 fallback target 不能越界。
- [x] 4.4 校验 transition `FromStepIndex` 不能越界。
- [x] 4.5 校验 transition `NextStepIndex` 不能越界。
- [x] 4.6 校验同一 `FromStepIndex + ResultKind + Exact ReasonId` 不能重复。
- [x] 4.7 校验同一 `FromStepIndex + ResultKind` 不能有多个 any transition。
- [x] 4.8 校验 `BranchOnLastResult` 缺少 transition 且没有 fallback 时有明确诊断。
- [x] 4.9 确认 validator 不创建新 runtime system，不改变运行时推进路径。

## 5. EditMode 测试

- [x] 5.1 测试 `ResultContinuationDelayTicks = 0` 时 result 消费后 runtime 可同 tick 继续。
- [x] 5.2 测试 `ResultContinuationDelayTicks = 1` 时 result 消费后下一 tick 继续。
- [x] 5.3 测试 `ResultContinuationDelayTicks = N` 时 runtime 等到 `currentTick + N`。
- [x] 5.4 测试 continuation delay 不绕过 `BehaviorResult.ReadyTick`。
- [x] 5.5 测试 `BehaviorLastResult` 被下一次 matching result 覆盖。
- [x] 5.6 测试 `BranchOnLastResult` 读取后不清除 `BehaviorLastResult`。
- [x] 5.7 测试 exact reason transition 优先于 any reason transition。
- [x] 5.8 测试 `ReasonId = 0` 可作为 exact reason id，不再自动当 any reason。
- [x] 5.9 测试重复 exact transition validator 诊断。
- [x] 5.10 测试重复 any transition validator 诊断。
- [x] 5.11 测试 jump / branch / transition 越界 validator 诊断。
- [x] 5.12 测试 branch / jump 仍不写权威世界事实。

## 6. 文档

- [x] 6.1 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`。
- [x] 6.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`。
- [x] 6.3 检查并必要时更新 `docs/Goal/layered-implementation-roadmap.md`。
- [x] 6.4 递归检查 Path 双向依赖。

## 7. 验证

- [x] 7.1 运行新增 validator 相关 EditMode 测试。
- [x] 7.2 运行 `BehaviorProgramRuntimeFoundationTests`。
- [x] 7.3 运行 `BehaviorRuntimeKernelTests`。
- [x] 7.4 运行 `BehaviorRequestLifecycleTests`。
- [x] 7.5 运行行为相关 EditMode 测试。
- [x] 7.6 运行全量 Unity EditMode 测试。
- [x] 7.7 运行 Path dependency checker。
- [x] 7.8 运行 `openspec validate refactor-behavior-program-result-contract --strict --no-interactive`。
- [x] 7.9 手动验证：配置 `WaitRequest -> BranchOnLastResult`，使用 exact 和 any transition 确认 exact 优先、any fallback 生效。
- [x] 7.10 手动验证：配置 `ResultContinuationDelayTicks = 3`，确认 result ready 后 runtime 等到 `currentTick + 3` 再继续。
- [x] 7.11 手动验证：确认 Runtime / resolver / claim / commit / Presentation 都不读取或写入 `BehaviorLastResult` 之外的 runtime-local 分支寄存器，也不把 result 写成世界事实。

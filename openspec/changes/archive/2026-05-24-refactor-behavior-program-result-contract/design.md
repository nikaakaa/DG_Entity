## Context

`add-behavior-program-result-branching` 已经把 result branch 决策放回 Behavior Program Runtime：`BehaviorResultResolveSystem` 只把 matching result 回链到 runtime，`BehaviorProgramRuntimeAdvanceSystem` 再按 `BehaviorResultTransition` 更新 step。

当前抽象的方向是对的，但存在三个契约偏差：

```text
ResultAdvanceMode 复用了 BehaviorStepAdvanceMode，类型上允许 Jump / Fail / WaitRequest 等非法恢复策略
ReasonId = 0 被当作 any reason，和 None = 0 的常见 reason enum 语义冲突
runtime 会安全失败，但 definition 缺少集中 validator，配置错误只能在执行中暴露
```

本 change 的目标是收紧这些契约，而不是扩大 VM 表达力。

## Goals / Non-Goals

Goals:

- 统一 `BehaviorLastResult` 语义：它是 runtime-local latest request answer register。
- 保持单 runtime 单 active request；不让 result 成为世界事实或跨 runtime 共享数据。
- 用 tick 数表达 result 被消费后的 runtime 恢复延迟。
- 用显式 match mode 表达 exact reason 与 any reason。
- 增加可测试的 BehaviorDefinition validator，让重复 transition 和越界 target 有明确报错。

Non-Goals:

- 不实现 `ResultSlot`。
- 不实现 WaitAny / WaitAll。
- 不实现多个 pending request。
- 不实现组合条件表达式。
- 不实现行为树、子行为调用栈、stack return result 或新 VM 指令集。
- 不改变 resolver、claim、consequence resolve、commit 或 presentation 的职责。

## Decisions

### Decision: LastResult 是 runtime-local register

`BehaviorLastResult` 只挂在发起 request 的 `BehaviorRuntimeEntity` 上。它保存最近一次 matching request result：

```text
RequestId
Kind
ReasonId
Tick
```

它不是 owner / actor / target 上的世界事实，也不是多历史 result 表。下一次 matching result 覆盖旧值；`BranchOnLastResult` 读取但不清除。这样同一条行为链可以在多个后续 step 中继续参考最近一次 request 回答。

### Decision: Result continuation 使用 delay ticks

result continuation 表达的是“result 已经可消费并被写入 LastResult 后，runtime 还要延迟几个 tick 再继续解释”。

```text
ResultContinuationDelayTicks = 0 -> 当前 BehaviorVm tick 内可继续
ResultContinuationDelayTicks = N -> currentTick + N 时恢复
```

它不是 action cost，不是 `BehaviorResult.ReadyTick`，也不影响 Commit 写事实时间。

### Decision: ReasonMatchMode 显式表达 wildcard

`BehaviorResultTransition` 增加显式匹配模式：

```text
Exact：ResultKind 和 ReasonId 都必须匹配
Any：只匹配 ResultKind
```

如果同一个 `FromStepIndex + ResultKind` 同时存在 exact 和 any transition，exact 优先。`ReasonId = 0` 不再隐式表示 wildcard，可以重新作为普通 reason id，例如 `None`。

### Decision: Validator 先作为配置检查模块

新增 BehaviorDefinition validator 只负责读取 definition 的 step / transition 数据并返回诊断，不新增 runtime system，不改变 runtime 执行路径。运行时仍保留安全失败，validator 负责让 authoring / tests 更早发现错误。

第一版 validator 至少检查：

```text
Jump target 越界
Branch fallback target 越界
transition FromStepIndex / NextStepIndex 越界
重复 exact transition
重复 any transition
WaitRequest 的 ResultContinuationDelayTicks 不应通过 step op enum 表达
BranchOnLastResult 缺少 transition 且没有 fallback
```

## Risks / Trade-offs

- Trade-off: `ResultContinuationDelayTicks` 比 `SameTick / NextTick` enum 更开放，配置可能写出很大的 delay。缓解：validator 可先限制在合理范围或至少报告诊断；runtime 仍只按 simulation tick 恢复。
- Trade-off: 不做 ResultSlot 会限制多历史 result 表达。缓解：当前模型明确只支持单 active request 和 latest result 驱动的行为链条；多 result 组合需求后续单独 proposal。
- Risk: 修改字段名会影响现有测试和 helper。缓解：任务拆小，先字段迁移，再匹配模式，再 validator。

## Migration Plan

1. 将 `BehaviorStep.ResultAdvanceMode` 迁移为 `ResultContinuationDelayTicks`。
2. 将 `BehaviorWaitRequest.ContinuationMode` 迁移为 result continuation delay。
3. 调整 result resolve：根据 `ReadyTick` 和 continuation delay 计算 runtime 恢复 tick。
4. 为 transition 增加 `ReasonMatchMode`，并更新匹配优先级。
5. 增加 validator 和 EditMode 测试。
6. 更新 Goal / Path 文档和手动验证步骤。

## Open Questions

- Validator 诊断是否需要先落成简单 enum / fixed string，还是直接建立更完整的 diagnostic buffer？建议第一版只做测试可断言的最小结构。
- `ResultContinuationDelayTicks` 是否需要第一版最大值限制？建议先不限制行为语义，只测试 `0 / 1 / N`。

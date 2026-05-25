## Context

当前 runtime/kernel 已经有最小 request/result 往返，但语义还不完整：

```text
BehaviorProgramRuntimeAdvanceSystem
-> 生成 BehaviorRequest
-> runtime 进入 WaitingForRequest

BehaviorRuntimeKernel
-> 读取 BehaviorResult
-> 恢复 runtime
```

问题在于，resolver 失败、claim 失败、arbitration 失败和 commit 失败都需要同一种“结束态”承接，但它们不应该分别写自己的消费逻辑。

## Goals / Non-Goals

Goals:

- 定义 request-result 生命周期层。
- 定义 request 的终止态和可消费态。
- 定义 result 的消费和清理边界。
- 明确同 tick 新 request 的处理边界。
- 让 runtime/kernel 只关心 matching result，不关心上游是 resolver / claim / arbitration / commit 哪一层失败。

Non-Goals:

- 不实现具体 resolver。
- 不实现 claim。
- 不实现 arbitration。
- 不实现 motion / commit。
- 不扩展完整 VM 指令集。

## Decisions

### Decision: 生命周期层统一发 BehaviorResult

上游层如果判定 request 失败，不直接恢复 runtime，也不各自写一套 result 结构。它们只标记 request 的终止原因；生命周期层把这个终止原因转换成最终 `BehaviorResult`。

这样 runtime/kernel 只需要消费 `BehaviorResult`，不用知道失败来自哪一层。

### Decision: 同 tick 不做结果递归闭环

本 change 采用保守边界：

```text
本 tick 新产生的 request 可以在同 tick 内继续被 resolver / claim / arbitration / emit 处理
但由这些 request 新产生的 result 不会在同 tick 再次驱动同一 runtime 进入下一轮 VM 推进
```

这样避免“request -> result -> resume -> request -> result”的同 tick 递归闭环。

### Decision: 结果消费分两步

1. `BehaviorResult` 被 runtime/kernel 匹配并消费。
2. 消费过的 request/result 在 cleanup 阶段统一清理。

这样可以保证 result 先被看见，再被移除，而不是 result 一产生就被上游某个系统清掉。

### Decision: 未消费结果不能影响新运行

如果 runtime 已经 finished / failed / interrupted，旧结果必须被忽略，不可重新唤醒 runtime。

## Risks / Trade-offs

- Trade-off: 同 tick 不递归闭环会增加一层延迟。收益是确定性和链路清晰。
- Trade-off: cleanup 需要显式维护消费标记。收益是不会出现结果悬挂或重复消费。
- Risk: 生命周期层和 kernel 之间如果责任边界不清，容易重复实现消费逻辑。Mitigation: kernel 只管匹配与恢复，lifecycle 只管发 result 与清理。

## Migration Plan

1. 在 request 上补充终止 / 已处理状态。
2. 定义 result 发射规则。
3. 定义 result 已消费标记。
4. 定义 cleanup 系统只清理已消费的 request / result。
5. 明确 runtime/kernel 只处理当前 tick 授权下的 matching result。
6. 更新 EditMode 测试和 Path 文档。

## Open Questions

- 结果是否需要区分 `Resolved`, `Claimed`, `Arbitrated`, `Committed` 四类中间结束态，还是先统一映射为少量终止原因？第一版建议先统一少量终止原因，避免过早膨胀。

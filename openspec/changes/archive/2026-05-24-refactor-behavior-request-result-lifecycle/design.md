## Context

当前行为 runtime/request/result 链路的目标是：

```text
runtime advance
-> create BehaviorRequest
-> resolver / claim / arbitration / commit 等下游阶段处理 request
-> lifecycle 统一把终态 request 转成 BehaviorResult
-> kernel 只按 RequestId 消费 result 并恢复 runtime
-> cleanup 清理已经不再需要的 request / result
```

现有实现已经拆出 `BehaviorRequestResultLifecycleSystem` 和 `BehaviorRequestResultCleanupSystem`，但存在四类风险：

- 真实系统组顺序与测试中的手动调用顺序不一致。
- terminal runtime 或 orphan result 被 kernel 忽略后没有退休路径。
- duplicate result 被静默吞掉，冲突不显式。
- `BehaviorRequestProcessed` 当前不可观察，不能作为真实生命周期阶段。

## Goals / Non-Goals

Goals:

- 让真实 `TickServiceSystemGroup` 顺序表达 request-result 生命周期，而不是依赖测试手动拼接。
- 保证本 tick 产生的 result 不会同 tick 再次恢复同一 runtime。
- 给 stale / orphan / terminal-runtime result 一个明确的关闭和 cleanup 路径。
- 让重复 result 的幂等与冲突语义可测试、可观察。
- 让 resolver 失败的最终 result 保留具体失败细节。
- 让 Behavior Request / Result / Lifecycle 组件归属表达真实边界，而不是继续塞在 Runtime 或 Resolver 文件夹中。
- 保持 lifecycle / kernel / cleanup 不写 Domain 权威事实。

Non-Goals:

- 不实现 claim、arbitration、commit 的完整业务逻辑。
- 不新增 EventBus、动态缓存、独立调度管线或绕过 TickPipeline 的执行路径。
- 不把 request/result 生命周期变成权威事实来源。
- 不实现 motion、effect、damage、relation commit。

## Decisions

### Decision: 服务阶段采用先消费旧 result、再推进 runtime、再产出新 result 的顺序

目标系统顺序为：

```text
BehaviorStartRequestSystem
-> BehaviorControlRequestSystem
-> BehaviorResultResolveSystem
-> BehaviorProgramRuntimeAdvanceSystem
-> BehaviorPropagationResolverSystem
-> concrete resolver strategy systems
-> BehaviorRequestResultLifecycleSystem
-> BehaviorRequestResultCleanupSystem
```

这样上一轮已经 ready 的 result 会在本轮 VM 推进前恢复 runtime；runtime 本轮新建的 request 可以被本轮后续 resolver / lifecycle 处理；而 lifecycle 本轮新产出的 result 不会因为 result resolve 已经跑过而同 tick 恢复 runtime。

### Decision: `ReadyTick` 保留为数据层防线

系统顺序已经防止同 tick recursive resume，但 `BehaviorResult.ReadyTick` 仍保留。它用于：

- 表达 result 最早可消费 tick。
- 支撑手动系统调用、局部测试和未来系统重排时的防线。
- 让 kernel 可以拒绝未到授权 tick 的 result。

### Decision: Request 是跨阶段 envelope，组件归属应放在 Request 目录

`BehaviorRequest` 不是 Runtime 私有状态，也不是 Resolver 私有输入。它由 runtime 创建，但会被 resolver、claim、arbitration、commit、lifecycle 和测试共同读取，是 Service 行为链的公共 envelope。

因此本次重构应采用以下最小目录边界：

```text
Component/Service/Behavior/Runtime/
  BehaviorRuntimeComponents.cs

Component/Service/Behavior/Request/
  BehaviorRequestComponents.cs
  BehaviorResultComponents.cs
  BehaviorRequestLifecycleComponents.cs

Component/Service/Behavior/Resolver/
  BehaviorPropagationResolverComponents.cs
```

归属理由：

- Runtime 目录只保留 runtime 执行状态、栈、定义、等待状态和 request sequence。
- Request 目录承载跨下游阶段的 request envelope、request id、request type id，以及 request 的回链 result。
- Request lifecycle 组件可以先放在 Request 目录内，因为它们描述 request/result 的生命周期边界；等 result 语义继续膨胀后，再通过新的 change 拆出独立 Result 目录。
- Resolver 目录只放 resolver 声明、resolver 输出和 resolver 私有候选数据，不拥有 `BehaviorRequest`。

这不是新增执行路径，只是把已有公共契约从 Runtime 文件中移出，避免后续 claim / arbitration / commit 看起来依赖 Runtime 内部实现，或错误依赖 Resolver 目录。

### Decision: stale / orphan result 使用关闭语义，不伪装成正常消费

正常匹配等待 runtime 的 result 使用 consumed 语义；terminal runtime、找不到 runtime 或找不到 matching wait 的 result 使用 closed / retired 语义。实现可以新增 `BehaviorResultClosed` 和 `BehaviorResultCloseReason`，也可以采用等价命名，但必须区分：

```text
Consumed = waiting runtime 正常看到并处理了 result
Closed = result 不再能恢复 runtime，允许 cleanup 清理
```

如果为保持最小实现复用 `BehaviorResultConsumed`，必须在任务或实现说明里明确这是临时语义收缩，并补测试防止 stale result 泄漏。

### Decision: duplicate result 需要区分幂等与冲突

lifecycle 检查同 `RequestId` 的既有 result 时：

- 如果既有 result 与 terminal outcome 一致，可以视为幂等，标记 request 已发射。
- 如果既有 result 与 terminal outcome 冲突，必须标记 lifecycle conflict，不能把 request 当作正常完成。
- 冲突状态不得恢复 runtime，也不得写 Domain 权威事实。

### Decision: `BehaviorRequestProcessed` 必须可观察，否则删除

如果保留 `BehaviorRequestProcessed`，cleanup 必须至少分成两个可观察阶段：先标记 processed，后续 cleanup 再销毁 request。若没有系统需要观察这个状态，则本次重构应移除它，避免伪生命周期状态。

### Decision: resolver 失败保留粗粒度 reason 与细粒度 detail

`BehaviorRequestTerminalReason.ResolverFailed` 继续表达失败来自 resolver 层；具体 `BehaviorResolveStatus` 应作为 detail 保留到最终 `BehaviorResult.Reason` 或等价字段中。这样后续调试、测试和策略分支可以区分 `MissingTarget`、`MissingScopeBody`、`NoCandidate`、`MissingStrategy` 等状态。

## Risks / Trade-offs

- 系统顺序变更会影响当前手动系统测试。缓解方式：新增真实 `TickServiceSystemGroup` 顺序测试，并把旧手动调用测试改成只验证局部防线。
- result close 语义比只用 consumed 多一个状态。收益是 stale / orphan 清理可解释，不污染正常消费语义。
- duplicate conflict 会让当前“已有成功 result 抑制 rejected terminal”的测试失效。收益是冲突不再被静默隐藏。
- 删除 `BehaviorRequestProcessed` 会减少一个现有组件。若后续确实需要可观察处理状态，应通过新的 proposal 或本 change 的任务明确两阶段语义。

## Migration Plan

1. 补真实系统组顺序测试，先让当前缺陷可复现。
2. 调整 Behavior VM 服务阶段系统顺序。
3. 调整 result resolve，只消费 ready result，并关闭 stale / orphan result。
4. 调整 lifecycle duplicate 处理，区分幂等与冲突。
5. 移除或重定义 `BehaviorRequestProcessed`。
6. 保留 resolver 细粒度失败 detail。
7. 更新 EditMode 测试、Path 文档和手动验证步骤。

## Open Questions

- result close 状态最终命名采用 `BehaviorResultClosed` 还是 `BehaviorResultRetired`？
- orphan result 在没有 runtime entity 时是否立即 close，还是要求超过 `ReadyTick` 后才 close？建议只在 `ReadyTick <= currentTick` 后 close，保持 tick 授权语义一致。
- duplicate conflict 是否需要独立组件 `BehaviorRequestLifecycleConflict`，还是先用 `BehaviorRequestTerminal` 上的字段表达？建议独立组件，避免 terminal 语义变复杂。

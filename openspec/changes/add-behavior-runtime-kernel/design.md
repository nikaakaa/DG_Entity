## Context

Relation Protocol 只收口 Relation 对外 CRUD / Query。行为层自己的执行进度、等待状态和 Result 回链不属于 Relation。

当前行为层长期目标包括 VM、Resolver、Arbitration、Motion Resolve 和 Commit，但第一刀不应该同时启动这些子层。Behavior Runtime Kernel v0 只建立最小等待回链：

```text
BehaviorRuntime WaitingForRequest(RequestId)
-> BehaviorResult(RequestId)
-> BehaviorVm tick 授权
-> runtime 恢复 Running / Failed / Finished
```

## Goals / Non-Goals

Goals:

- 建立最小 Behavior runtime entity 状态模型。
- 支持 runtime 等待一个 RequestId。
- 支持 BehaviorResult 通过 RequestId 唤醒匹配 runtime。
- 支持不匹配 Result 被忽略。
- 支持 Finished / Failed / Interrupted 等终态 runtime 忽略旧 Result。
- 要求 Result 处理受 `TickPipelineEvent.Flags.BehaviorVm` 授权。
- 用 EditMode 测试锁住 kernel 不直接写 Relation / Grid / Body / Destroy / Event 权威事实。

Non-Goals:

- 不分配 RequestId。
- 不生成 BehaviorRequest / MoveRequest。
- 不实现 tick wait。
- 不实现 same-tick continuation 或最大推进深度。
- 不实现 strategy 注册、resolver、branch 策略或新行为派生。
- 不实现 rigid 位移、push、Claim Arbitration、Motion Resolve、Plan Arbitration 或 Commit。
- 不实现完整 Gameplay VM 指令集、编译器、调用栈或局部变量系统。
- 不调用 `TransientEventWriter`，不新增 EventBus。

## Decisions

### Decision: v0 只处理等待 RequestId 和 Result 匹配

Behavior Runtime Kernel v0 负责：

```text
BehaviorRuntime
BehaviorRuntimeState
BehaviorWaitRequest
BehaviorResult
```

它不负责创建请求，也不负责给请求分配 RequestId。v0 测试可以直接创建等待状态和 Result；后续 `Behavior Request Protocol` change 再决定请求形状和 RequestId 分配机制。

Alternatives considered:

- v0 同时分配 RequestId：会提前定义请求协议，导致 kernel 和 request protocol 绑定过早。
- v0 同时生成测试请求：会引入 strategy 或测试行为驱动，扩大第一刀。

### Decision: Result 恢复必须受 BehaviorVm tick 授权

Kernel v0 不在任意 ECS update 中恢复 runtime。只有存在 `TickPipelineEvent` 且包含 `BehaviorVm` 时，才处理等待 runtime 和 Result 匹配。

这保持行为层不绕过 TickPipeline。

### Decision: 默认不处理 same-tick continuation

v0 不定义 result 后同 tick 继续。匹配 Result 只把 runtime 从等待状态恢复到一个明确状态。是否在同 tick 继续推进、是否产生新行为、是否进入分支，由后续 runtime advancement / strategy change 定义。

### Decision: 终态 runtime 忽略旧 Result

`Finished`、`Failed`、`Interrupted` runtime 不因旧 Result 恢复。v0 先只锁住 stale result 边界，不定义复杂打断来源和打断优先级。

## Risks / Trade-offs

- Risk: v0 太薄，看不到真实 MoveRequest。
  Mitigation: 这是有意切分；后续 `Behavior Request Protocol` 和 rigid motion slice 消费这个 kernel。

- Risk: 不分配 RequestId 导致实现测试显得手工。
  Mitigation: v0 只验证 Result 相关性；RequestId 分配属于下一层请求协议。

- Risk: 不做 same-tick continuation 需要后续再改。
  Mitigation: 先避免递归推进复杂度；same-tick continuation 后续独立 proposal。

## Migration Plan

1. 新增 Behavior runtime v0 组件与系统目录。
2. 实现 runtime state、wait request 和 behavior result 组件。
3. 实现 BehaviorVm tick 授权下的 Result 匹配恢复系统。
4. 用 EditMode 测试覆盖等待、匹配、不匹配、终态忽略和权威事实边界。
5. 更新 Behavior Path 文档并维护 Path 双向依赖。

## Resolved Decisions

- v0 的 matching result 按 `BehaviorResultKind` 恢复：`Succeeded -> Running`，`Failed / Rejected / Blocked -> Failed`。`Finished` 仍由后续行为推进层决定，不在 kernel v0 中自动产生。

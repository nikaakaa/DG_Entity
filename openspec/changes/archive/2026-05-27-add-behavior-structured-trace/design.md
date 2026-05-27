## Context
Behavior 当前主链路已经通过 `BehaviorRequestTerminal` 和 request-result lifecycle 保证最终结果统一回链。Resolver、Claim、Movement Reducer、Plan Arbitration 和 Commit 都不能直接创建 `BehaviorResult`，也不能绕过 Commit 写权威事实。

现有问题是“解释信息”没有独立位置：

```text
terminal detail 承担少量失败文本
BehaviorConsequencePlanSource 承担 source association
plan / commit tag 表达阶段完成状态
Runtime World Editor 只能扫描 request / terminal / ready tick 等状态
```

如果把这些解释信息升级成 EventBus，会让 Trace 变成新的调度路径，违背当前架构约束。第一版应作为 request-owned diagnostic data，而不是事件中心。

## Goals / Non-Goals
- Goals:
  - 定义结构化 Behavior Trace，用于解释 request 在各阶段的关键路径。
  - 保持 Trace 为只读诊断记录，不参与执行决策。
  - 让 debug UI 能展示 request 的阶段、原因、关联 request、plan、entity 和 cell。
  - 用 EditMode 测试证明 Trace 不改变现有行为结果。
  - 更新 Path 文档和双向依赖，明确 Trace 与 Transient Event、Presentation cue、ResultLifecycle 的边界。
- Non-Goals:
  - 不新增 EventBus、Channel 或订阅分发系统。
  - 不把 `BehaviorResult` 做成 transient event。
  - 不新增 Presentation cue bridge。
  - 不让 Trace 驱动 Presentation、Commit、Resolver、Claim、Plan Arbitration 或 runtime 恢复。
  - 不实现完整 replay、rollback、profiling timeline 或网络同步日志。
  - 不重构 `BehaviorRequestTerminal` / `ReasonId` / terminal detail 的长期模型。

## Decisions
- Decision: Trace 第一版使用 request-owned dynamic buffer，而不是 transient event entity。
  - Reason: request 调试通常需要跨 tick 查看；transient event 会被 cleanup，容易丢失上下文。
  - Alternative: 通过 `TransientEventWriter` 创建 trace event。拒绝第一版采用，因为会让 trace 更像事件中心，并引入消费时序问题。
- Decision: Trace 记录只使用结构化枚举和固定字段，不使用自由扩展 payload。
  - Reason: 防止 Trace 变成隐藏参数通道。
  - Alternative: 使用通用 key/value 或 blob payload。拒绝第一版采用，因为容易绕过 typed component 边界。
- Decision: Trace writer 只能追加诊断记录，不能返回决策结果。
  - Reason: 保证调用方不能通过 Trace 影响 winner / loser、terminal、commit 或 presentation。
- Decision: Debug UI 只读 trace，不把 trace 当权威状态。
  - Reason: Debug UI 可以显示“为什么”，但实体状态仍来自 Domain facts、request terminal 和 result lifecycle。

## Trace Record Shape
第一版建议的数据含义：

```text
BehaviorTraceRecord
Tick
Stage
Kind
RequestId
RequestEntity
RelatedRequestId
RelatedRequestEntity
PlanId
TargetEntity
Cell
Reason
Detail
```

`Detail` 仅允许短 `FixedString` 调试文本；长期分支逻辑仍以现有 `BehaviorResultTransition` / `ReasonId` 为准，Trace 不参与匹配。

## Trace Stages
第一版覆盖：

```text
RuntimeRequest
RequestGate
Resolver
ClaimCandidate
ClaimArbitration
MovementReducer
MovementSolve
PlanBuild
PlanArbitration
Commit
RequestLifecycle
MovePush
```

## Risks / Trade-offs
- Risk: Trace 记录过多导致 request buffer 膨胀。
  - Mitigation: 第一版只记录关键节点，不记录每个 query candidate；必要时增加 per-request 上限并测试截断行为。
- Risk: Trace 被误用成系统通信通道。
  - Mitigation: spec 和测试明确 Trace 不创建 request/result、不写权威事实、不改变 winner / loser。
- Risk: 现有 terminal detail 与 trace reason 重复。
  - Mitigation: 第一版允许重复，terminal 继续承担最终状态，Trace 只解释过程；后续再单独整理 ReasonId。

## Migration Plan
1. 新增 Trace 数据契约和最小 writer helper。
2. 在各阶段关键点追加 trace，保持原 terminal/result/commit 行为不变。
3. 增加 EditMode 测试覆盖边界和关键样例。
4. Runtime World Editor 只读展示最近 Move / Push request trace。
5. 更新 Path 文档和双向依赖。

## Open Questions
- 第一版是否需要 trace buffer 上限；建议默认需要，避免长期 request 堆积。
- Runtime World Editor 第一版展示最近 request trace 即可，还是同时展示 selected entity 相关 request trace；建议先只展示最近 Move / Push request。

## Context
Movement Aggregator v0 introduced a useful source aggregation shape:

```text
Movement contribution
-> Movement aggregate
-> Movement solve outcome
-> CanMove: final GridDisplacement plan
```

The current implementation selects a representative source request for the final plan and marks non-representative sources `Succeeded` during plan build. That keeps requests from pending forever, but it also lets source results escape before Plan Arbitration and Commit decide whether the final plan actually succeeds.

## Goals
- Tie source request terminal semantics to the final plan outcome.
- Keep all final result entity creation inside request-result lifecycle.
- Preserve current same-tick Movement aggregation behavior.
- Preserve ready-tick PushRequest semantics for `BlockedByPushable`.
- Avoid adding a generic channel, EventBus, Motion queue, or Commit bypass.

## Non-Goals
- 不改 Behavior Pipeline 目录结构。
- 不实现 Wind / Conveyor / GE movement producer。
- 不改变 Plan Arbitration winner 选择规则。
- 不让 source request 等待 downstream PushRequest 成败。
- 不新增独立 `BehaviorResult` 创建路径。

## Decisions

### Decision: Plan carries source request associations
新增 plan source 关联契约，例如：

```text
BehaviorConsequencePlanSource
  PlanId
  PlanRequestId
  SourceRequestId
  SourceRequestEntity
  SourceRole
  Tick
```

第一版可以作为 request entity 上的 buffer，和 `BehaviorConsequencePlan` / effect / conflict key 同属 plan context。它不是权威事实，也不跨 tick 作为世界状态。

### Decision: Plan build no longer succeeds non-representative sources
Movement plan build 只负责：

```text
CanMove outcome
-> BehaviorConsequencePlan
-> BehaviorGridDisplacementEffect
-> BehaviorPlanConflictKey
-> BehaviorConsequencePlanSource entries
```

它不得在 plan build 阶段给 source request 写 `Succeeded` terminal。Neutralized / Unresolved / Invalid 这类没有 final plan 的 outcome 仍可在 Consequence Resolve 内写 terminal，因为它们已经是本阶段的最终 movement outcome。

### Decision: Plan and Commit propagate terminal to associated sources
如果 plan 被 Plan Arbitration 拒绝：

```text
representative request + associated source requests
-> BehaviorRequestTerminal(Rejected, PlanRejected)
```

如果 Commit 失败：

```text
representative request + associated source requests
-> BehaviorRequestTerminal(Failed, CommitFailed)
```

如果 Commit 成功：

```text
representative request + associated source requests
-> BehaviorRequestTerminal(Succeeded)
```

已经 terminal 的 request 不被覆盖。

### Decision: Pushable downstream path remains MovePush-specific
`BlockedByPushable` 仍由 MovePush handler 创建 ready-tick downstream PushRequest。source request 可以在 downstream PushRequest 创建成功后以 `Succeeded / PushRequestCreated` 终结，不等待 downstream PushRequest 结果。这不是 final movement plan source association。

## Risks / Trade-offs
- 风险：Plan Arbitration / Commit 写多个 source terminal 会扩大影响面。缓解：只通过 plan source buffer 传播，且不覆盖已 terminal request。
- 风险：一个 source request 可能参与多个 plan。缓解：v0 测试和实现应保持一个 source request 每 tick 只属于一个 accepted movement plan；多 plan 情况沿用 ambiguous plan failure。
- 风险：现有测试期待非代表 source 在 plan build 后成功。缓解：修改测试，把成功断言移动到 Commit 后。

## Migration Plan
1. 新增 plan source 数据契约。
2. Movement plan build 写 plan source，不再提前 complete non-representative sources。
3. Plan Arbitration loser 路径传播 terminal 到 plan source。
4. Commit success / failure 路径传播 terminal 到 plan source。
5. 更新 EditMode 测试覆盖 representative 与 non-representative source。
6. 更新 Path 文档和 OpenSpec 任务状态。

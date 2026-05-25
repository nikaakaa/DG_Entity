## Context

当前行为服务链路已经形成：

```text
BehaviorRuntime
-> BehaviorRequest
-> Resolver
-> Claim Candidate
-> Claim Arbitration
-> BehaviorAcceptedClaimIntent
-> Commit v0
-> BehaviorRequestTerminal
-> BehaviorResult
```

但 Commit v0 现在只消费测试或上游手工构造的 `BehaviorGridPositionCommitPlan`。真实行为后果还缺一个统一阶段：

```text
BehaviorAcceptedClaimIntent
-> Consequence Resolve
-> Plan Aggregation
-> Consequence Plan
-> Plan Arbitration
-> Commit
```

这一层不是特定 move 行为，而是通用 Plan 层。move、push、rebound、rope、rotate、damage、tag write、relation change 都应作为它的 rule / effect 扩展，而不是各自开事实写入路径。

## Goals / Non-Goals

Goals:

- 在 Service / Behavior 下建立通用 Consequence Plan 边界。
- 让 Plan 层只接收已通过 claim arbitration 的 request。
- 让 Plan resolve 只读 Domain facts / derived views，不写权威事实。
- 让 Plan Arbitration 对已求解 plan 做 deterministic winner / loser。
- 让 Commit 只消费 accepted plan effect 写权威事实。
- 第一版只用 Grid displacement effect 和 rigid body grid displacement rule 验证通用 Plan 层。
- 明确 future move / push / rebound / rope / rotate 只能通过统一 plan context 聚合 effect / conflict key / constraint result。

Non-Goals:

- 不实现 push chain。
- 不实现 rebound。
- 不实现 rope constraint / pull。
- 不实现 rotate。
- 不实现 damage、attribute、effect、tag write 或 relation change commit。
- 不实现 merge / queue / additive plan。
- 不新增独立 Motion 层、EventBus、GameObject proxy、Presentation 渲染路径或新的 request 入口。

## Decisions

- Decision: Plan 层属于 `Service/Behavior/Consequence`。
  - Reason: Plan 是行为请求对当前世界状态的后果求解，不是 Domain 权威事实，也不是 Runtime 控制流。

- Decision: 第一版定义通用 plan envelope 和 displacement effect，而不是只定义 `MovePlan`。
  - Reason: 组合体 move、push、rebound、rope、rotate 都需要共享 plan id、request id、tick、priority、winner / loser 和 effect 原子性。

- Decision: Plan 层必须有统一聚合点。
  - Reason: 未来 Move、Push、Rope、Rebound、Rotate rule 都只能向同一个 plan context 追加 effect、conflict key、constraint result 和诊断，不能各自建立独立 plan 管线。

- Decision: v0 一个 request 只允许一个 proposed plan，一个 plan 可以包含多个 effect。
  - Reason: 组合体移动需要多 effect 原子提交；alternative plan、fallback plan 或多候选 plan 后续单独 change 设计。

- Decision: 一个 plan 可以包含多个 effect，第一版 effect 只支持 Grid displacement。
  - Reason: 组合体平移需要多个 member 一起移动，单 target plan 会把组合体原子性切碎。

- Decision: v0 定义 `BehaviorPlanConflictKey`。
  - Reason: Plan Arbitration 的输入必须是 effect 声明出的冲突键，而不是根据行为类型或 ECS query 顺序临时猜测。

- Decision: v0 conflict key 只支持 grid displacement 所需的最小集合。
  - Reason: 先覆盖 `Write(GridPosition, entity)`、`Occupy(GridCell, cell)` 和 `MoveTarget(entity/body)`，后续 tag、attribute、relation、damage effect 再扩展 key。

- Decision: Plan Arbitration v0 只做 exclusive displacement 冲突。
  - Reason: 当前 Claim Arbitration 只决定尝试权；真实目标格和 affected cell 要到后果求解后才能知道。v0 先防止同一 target 或同一目标格按 query 顺序提交。

- Decision: Plan Arbitration 不看行为类型。
  - Reason: 仲裁只看 conflict key、priority、stable sort、request id 和 plan id；不能出现 Move beats Rotate、Push beats Move 或 Rope beats Rebound 这类行为类型特判。

- Decision: Commit 消费 accepted plan effect，仍重新校验 `FromCell` 和 target 可用性。
  - Reason: Plan 不是权威事实，Commit 是最终事实写入边界，必须防御计划生成后状态变化或非法 plan。

- Decision: Rigid body grid displacement rule 只作为 v0 验证 rule。
  - Reason: 它能证明通用 Plan 层可以从 resolved body / member 产出多 effect plan，但不把 Plan 层绑定到 move 专用实现。

- Decision: 本 change 直接移除旧 `BehaviorGridPositionCommitPlan` 长期入口。
  - Reason: Commit 只能消费 accepted consequence plan / grid displacement effect，不能保留旧单 target plan 与新 Plan 层并行，避免形成事实提交分裂路径。

- Decision: `PlanKind` v0 只定义已实现的 `GridDisplacement`。
  - Reason: `Move`、`Push`、`Rebound`、`Rotate`、`RopePull` 都是后续 rule / cause 语义，不在 v0 预留未批准枚举值。

- Decision: Plan loser detail v0 写入 `BehaviorRequestTerminal.Detail`。
  - Reason: 该 detail 只作为非权威诊断文本；结构化 Trace 后续单独 change 设计。

- Decision: Future rule 之间不直接互调。
  - Reason: push、rope、rebound、rotate 的互动必须通过 plan context、effect、conflict key、constraint result、resolve budget 和 visited set 表达，不能形成 rule-to-rule 调用链。

## Risks / Trade-offs

- Risk: 通用 plan envelope 会比单个 `BehaviorGridPositionCommitPlan` 多一些数据结构。
  - Mitigation: v0 只实现一个 effect 类型和最小 arbitration，避免一次性做完整 effect 系统。

- Risk: Plan Arbitration 与 Claim Arbitration 职责混淆。
  - Mitigation: Claim Arbitration 只处理尝试权；Plan Arbitration 只处理已求解后果 plan 的并存和冲突。

- Risk: 第一版 rigid displacement rule 被误认为完整 move 系统。
  - Mitigation: proposal / tasks / docs 明确 push、rebound、rope、rotate 不在 v0，只作为后续 rule 接入同一 Plan 层。

- Risk: 各 rule 直接创建自己的 plan 类型，形成 MovePlan / PushPlan / RopePlan 分裂。
  - Mitigation: 本 change 明确统一 plan context，新增 rule 只能追加通用 effect / conflict key / constraint result。

## Plan Aggregation Model

Plan 聚合点是 Service / Behavior 内的非权威中间状态。它聚合的是 effect、conflict key、constraint result 和诊断，不聚合行为类型。

v0 目标结构：

```text
BehaviorConsequencePlan
  RequestId
  PlanId
  PlanKind = GridDisplacement
  Priority
  StableSortKey
  CreatedTick
  Status

BehaviorGridDisplacementEffect
  PlanId
  RequestId
  Target
  FromCell
  ToCell

BehaviorPlanConflictKey
  PlanId
  KeyKind
  TargetEntity
  TargetCell
  FactKind
```

v0 只实现一个 request 一个 plan、一个 plan 多 effect。后续如果需要 alternative plan 或多候选 plan，必须单独 OpenSpec 设计。

Plan context 生命周期：

```text
只属于当前 request / tick 的 consequence resolve
不是权威事实
不跨 tick 作为事实来源
被 Plan Arbitration 标记 accepted / rejected
被 Commit 标记 applied 或通过 terminal 关闭
```

未来复杂 rule 必须通过该 context 互动：

```text
MoveRule      -> 追加 root displacement effect
PushRule      -> 追加 dependent displacement effect
RopeRule      -> 追加 constraint result 或 pull displacement effect
ReboundRule   -> 替换 / 追加 rebound displacement effect
RotateRule    -> 展开 rotated footprint displacement effects
```

不允许：

```text
MoveRule 直接调用 PushRule
PushRule 直接调用 RopeRule
RopeRule 直接写 GridPosition
RotateRule 创建独立 RotatePlan 提交入口
```

后续 push / rope / rebound / rotate 需要递归互动时，必须使用统一的 resolve budget、max depth、visited body/effect set 和 deterministic rule order。

## Migration Plan

1. 新增 Consequence Plan 组件和 system group。
2. 新增 rigid body grid displacement v0 rule 产出 displacement effect。
3. 新增 Plan Arbitration v0。
4. 调整 Commit 消费 accepted displacement effect。
5. 移除旧 `BehaviorGridPositionCommitPlan` 入口并迁移相关测试到新 plan / effect 契约。
6. 更新 Path 文档双向依赖。

## 分裂路径检查

以下实现方式是允许路径：

```text
BehaviorRequest
-> Resolver
-> Claim Arbitration
-> Consequence Plan
-> Plan Arbitration
-> Commit
-> RequestResultLifecycle
```

以下实现方式必须停止并重新提案：

```text
Plan resolve 直接写 GridPosition
Plan Arbitration 直接创建 BehaviorResult
Rigid move 系统绕过 BehaviorRequest 自己发起移动
新增独立 Motion 层或 EventBus
新增 MovePlan / PushPlan / RopePlan / RotatePlan 独立提交入口
rule 之间直接互调并绕过统一 plan context
Presentation 直接消费 plan 当权威事实
GridSpatialIndex 被当作写入入口
Runtime / Resolver / Claim 直接生成最终位移事实
```

## Open Questions

暂无。若实现时需要保留旧 plan 入口、预留未实现 plan kind、或把 loser detail 结构化为 Trace，必须先停下来更新本 change。

## Context

当前 Behavior Service 主链路已经收敛为：

```text
Runtime / Request
Resolver
Claim Arbitration
Consequence Resolve
Plan Arbitration
Commit
Result Lifecycle
```

`add-behavior-consequence-plan-v0` 已经提供 plan / grid displacement effect / conflict key / commit 闭环。`docs/Goal/Service/Behavior/move-push-business-goal.md` 已确定 Move / Push 第一版选择分 tick request 连锁，而不是同 tick原子推整条链。

本 change 需要在不新增 EventBus、不新增独立 Motion 层、不绕过 Plan / Commit 的前提下，把第一条可手动验证的 move / push 业务跑通。

## Goals / Non-Goals

Goals:

- 实现 `MoveRequest` 命中空格时移动当前 actor / body。
- 实现 `MoveRequest` 命中不可推动 blocker 时 blocked。
- 实现 `MoveRequest` 命中可推动 blocker 时创建后续 ready tick `PushRequest`。
- 实现 `PushRequest` 到 ready tick 后重新进入完整 Behavior Service 主链路。
- 实现 `PushRequest` 命中空格时移动 push subject。
- 实现 `PushRequest` 命中不可推动 blocker 时 blocked。
- 实现 `PushRequest` 命中可推动 blocker 时创建下一跳 ready tick `PushRequest`。
- 保证 source request 不等待 downstream request 成败，不回滚已完成上游 request。
- 保证 downstream push 按后续 tick 的当前权威事实重新判定。
- 保证等价后续 push request 只做确定性去重，不做向量合成、抵消或增益。

Non-Goals:

- 不实现同 tick `AtomicPushChain`。
- 不实现尾端成功后的回传提交。
- 不实现父 request pending 等待 child result。
- 不实现传送带、风场、自动球或 PushOnEnter。
- 不实现 PushVector 合成 / 抵消。
- 不实现多接触 push。
- 不实现旋转枢轴 push 响应。
- 不实现 push 免疫 tag / effect。
- 不实现完整 MovementPermission / GameplayEffect / Attribute 系统。
- 不实现网络预测 / rollback。
- 不实现结构化 Trace。

## Decisions

- Decision: Move / Push v1 使用 `ReadyTickRequestChain`。
  - Reason: DG 需要世界按逻辑 tick 逐步推进，后续 push 必须能被其他玩家或机关介入。分 tick request 连锁比同 tick 原子链更符合第一条真实业务体验。

- Decision: 后续 push 从创建时就表达为普通 `BehaviorRequest`。
  - Reason: 后续 push 必须重新走 Runtime / Request、Resolver、Claim Arbitration、Consequence Resolve、Plan Arbitration、Commit 和 Result Lifecycle。不能新增独立 Motion 队列、EventBus 或直接提交路径。

- Decision: ready tick 属于 request gate，不属于新的待处理载体。
  - Reason: 分 tick 连锁可以用多个标准 `BehaviorRequest` 表达。后续 `PushRequest` 在 Consequence Resolve 中创建时就已经是 request；Request Gate 在 ready tick 到达前阻止它进入 declaration / resolver / claim / consequence / plan / commit。这样不会产生第二条行为入口。

- Decision: move / push blocked 判断和后续 push 派生属于 Consequence Resolve。
  - Reason: 它需要读取 accepted intent、resolver output、GridSpatialIndex、PushableTag 和当前 authority facts；这些是“会发生什么后果”的规则求解，不属于 Domain fact，也不属于 Commit。

- Decision: source request 命中可推动 blocker 后以 succeeded + `PushRequestCreated` detail 或等价 succeeded outcome 终止。
  - Reason: 第一版不让 source runtime 等 downstream push 成败。成功含义是“产生了后续 push request”，不是 blocker 已移动。

- Decision: Plan 只聚合当前 request 当前 tick 的后果。
  - Reason: 分 tick push 的 downstream 位移必须在后续 request 中重新求解，不能把未来 tick 的位移塞进当前 plan。

- Decision: v1 只做等价去重，不做 push vector 合成。
  - Reason: 去重避免重复生成同一后续 request；向量合成会引入抵消、路径拆分和贡献权重，属于后续独立能力。

- Decision: Move / Push v1 使用数据驱动 ECS 写法。
  - Reason: 跨 tick 行为应由 `BehaviorRequest`、ready tick、direction、source、causality、dedupe key、plan 和 result 等数据组件表达，再由现有 stage system 批量扫描处理。不要写 `MoveController.Push()`、规则对象互相递归调用、单例 pending queue 或隐藏状态机，否则会绕开 Behavior pipeline 并破坏可测试性。

## Data Shape

建议新增或扩展的数据契约：

```text
BehaviorMovePushRequestKind 或 request type 常量
BehaviorPushRequestInput
  Direction
  SourceRequestId
  SourceEntity
  CausalityId / CausalitySample

BehaviorRequestReadyTick 或等价 gate 组件
  ReadyTick
  CreatedByRequestId / SourceKind

BehaviorPushRequestDedupeKey 或等价非权威去重字段
  RequestTypeId
  PushSubject / PushEntry
  Direction
  ReadyTick
  SourceKind
  StableSortKey
```

具体命名可以在实现阶段按现有 `BehaviorRequest` / `BehaviorGridDisplacementInput` 风格收敛，但必须保持：

```text
ready tick / causality / dedupe 数据不是权威事实
ready tick / causality / dedupe 数据不是 plan
ready tick / causality / dedupe 数据不能被 Commit 直接消费
未到 ready tick 的 request 不进入后续行为 stage
业务分支由组件和 system 阶段表达，不由对象调用链表达
```

## Flow

Move 命中空格：

```text
BehaviorRequest(Move)
-> declaration 添加显式方向输入、resolver / claim 声明
-> Resolver 输出 Body / Member
-> Claim Arbitration accepted
-> Consequence Resolve 查询目标格为空
-> 当前 request 生成 GridDisplacement plan / conflict key
-> Plan Arbitration accepted
-> Commit 写 GridPosition
-> Result Lifecycle 生成 Succeeded
```

Move 命中 pushable blocker：

```text
BehaviorRequest(Move)
-> Resolver / Claim accepted
-> Consequence Resolve 查询目标格有 Pushable blocker
-> 创建标准 BehaviorRequest(Push)，ReadyTick = currentTick + cost
-> 当前 MoveRequest 写 BehaviorRequestTerminal(Succeeded, PushRequestCreated)
-> Result Lifecycle 生成当前 MoveRequest 的 result
-> 到 ReadyTick 后该 PushRequest 通过 request gate
```

PushRequest 推进：

```text
BehaviorRequest(Push) 到达 ReadyTick
-> 通过 request gate
-> Resolver / Claim / Consequence / Plan / Commit / Result Lifecycle
-> 命中下一 PushEntry 时再创建下一跳 PushRequest
```

## Ordering

本 change 必须等待 `refactor-behavior-service-explicit-boundaries` 完成后实现。实现后 system 顺序应满足：

```text
Runtime / Request request emission
-> request ready tick gate
-> request declaration
-> Resolver
-> Claim Arbitration
-> Consequence Resolve
-> Plan Arbitration
-> Commit
-> Result Lifecycle
```

同 tick 新创建的后续 `PushRequest` 因为 `ReadyTick = currentTick + 1`，不会在创建它的同一 tick 进入 resolver。已经存在且 ready tick 到达的 `PushRequest` 可以在通过 request gate 后进入本 tick 后续 stages；但同 tick 新产生的 result 仍不能递归恢复同一 runtime。

## Risks / Trade-offs

- Risk: source request 的 succeeded outcome 容易被误解为 downstream push 成功。
  - Mitigation: result detail / reason 明确为 `PushRequestCreated`，Path 和测试说明它只代表后续 request 已创建。

- Risk: ready tick gate 被误写成新的待处理队列。
  - Mitigation: 后续 push 创建时就是标准 `BehaviorRequest`；gate 只决定 request 是否可被 declaration / resolver / claim / consequence / plan / commit 处理，不保存另一份待处理业务。

- Risk: move / push 业务被写成对象式调用链。
  - Mitigation: 实现和测试只接受 ECS component + system stage 组合；consequence 可以创建后续 request 或当前 plan，但不能直接调用下游 push 求解，也不能直接写 `GridPosition`。

- Risk: push request 去重与 future vector composition 混淆。
  - Mitigation: v1 去重只合并完全等价 key，不改变方向、不增加距离、不抵消。

- Risk: 当前 `PushableTag` 已在 Domain / Ability，但 MovementPermission 未完整实现。
  - Mitigation: v1 只读取 `PushableTag` 作为 push entry 能力；MovementPermission 后续独立 change。

## Open Questions

- `PushRequestCreated` 是新增 `BehaviorRequestTerminalReason`，还是先用 `None + Detail = PushRequestCreated` 表达？
  - 推荐：新增明确 reason 或 detail 常量，避免和真正 commit success 混淆；具体 enum 变更在实现阶段由 tests 固化。
- Push request 的 `ReadyTick` 默认 cost 是多少？
  - 推荐：v1 默认 `currentTick + 1`，后续配置化 cost 单独 change。

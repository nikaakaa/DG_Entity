# Move / Push 业务目标

## 目标

建立第一条可手动端到端验证的行为业务链路：

```text
玩家或测试输入发起 move
-> move 命中可推动 blocker
-> 当前 request 结束为 push-created success / blocked / succeeded
-> 当前 tick 创建带 ReadyTick 的标准 push request
-> push request 重新经过 Resolver / Claim / Consequence Plan / Commit
-> 世界按当前权威事实逐步推进
```

第一版选择 **分 tick request 连锁**，不选择同 tick 原子推整条链。

当前实现路径记录在 `docs/Path/Service/Behavior/move-push-business-path.md`。v1 已落地为标准 `BehaviorRequest(Move/Push)`、`BehaviorRequestReadyTick` gate、显式方向输入、source / causality / dedupe 数据、Consequence Resolve 创建当前 plan 或后续 PushRequest，以及 Commit 写 `GridPosition`。仍未落地 `AtomicPushChain`、`PushBackfill`、MovementPermission 和结构化 Trace。

这个目标不是为了最快把箱子从 A 推到 B，而是为了验证：

```text
行为 request 可以产生后续 request
后续 request 必须重新走完整行为主链路
每一步都读取当前已提交事实
source request 不直接递归提交下游结果
Plan 仍是单次 request 的后果聚合点
Commit 仍是 GridPosition 的唯一权威写入口
跨 tick 行为由 ECS 数据组件表达，不由对象调用链表达
```

## 术语

```text
MoveRequest：请求某个 actor / body 沿方向移动一步。
PushRequest：请求某个 push entry / body 沿方向被推动一步。
ReadyTickRequestChain：move 或 push 命中可推动 blocker 后，创建后续 ready tick 的 push request。
PushEntry：被接触且允许作为 push 入口的 entity 或 body member。
PushSubject：真正被推动的作用单位。单体或 resolved Body。
PushSource：产生这次 push 的上游 request、机关或 runtime。
ReadyTick：后续 request 最早可以被行为链路处理的 tick。
Causality：后续 request 和上游 request / source 的非权威因果关联，用于调试、去重和表现。
```

## 核心决策

```text
Move / Push v1 使用 ReadyTickRequestChain。
同 tick AtomicPushChain 不进入第一版。
一个 request 要么产生自己的 plan，要么产生后续 request / terminal，不在同一个 request 内同时递归展开整条 push 链。
后续 push request 不能绕过 Runtime / Request、Resolver、Claim Arbitration、Consequence Resolve、Plan Arbitration、Commit、Result Lifecycle。
后续 push request 从创建时就是标准 BehaviorRequest，ReadyTick gate 只控制它何时进入后续 stage。
Move / Push v1 按数据驱动 ECS 写法实现：组件保存输入、ready tick、source、causality、dedupe key；system 按阶段批量处理 request。
```

这意味着：

```text
第 N tick:
  A move right
  A 前方是可推动 B
  A 不在当前 request 内直接推完整条链
  系统创建 B 的标准 push request，ReadyTick = N + cost

第 N + cost tick:
  B push right
  B 的 push request 通过 ready tick gate
  B 按当前世界事实重新解析、仲裁、求解和提交
```

如果在 N 到 N + cost 之间，B 或 B 前方格子被其他行为改变，后续 push 必须按新事实重新判定。

## 为什么先做分 tick

分 tick push 更接近 DG 的核心体验：

```text
世界通过固定逻辑 tick 逐步推进
推力传播可以被其他玩家或机关介入
长链不会在一个 request 里一次性冻结世界并算完
传送带、风场、自动球可以复用同一种后续 request 语义
表现层可以看见传播过程
```

同 tick 原子链仍然是合法能力，但它属于另一个模式：

```text
AtomicPushChain
-> 一个 request 生成整条链的多个 GridDisplacement plan item
-> 同一个 plan 原子成功或失败
```

第一版不实现它，避免同时引入两套 push 语义。

## 主链路

分 tick Move / Push 仍使用当前七个 Behavior Service 主阶段：

```text
Runtime / Request
Resolver
Claim Arbitration
Consequence Resolve
Plan Arbitration
Commit
Result Lifecycle
```

`ReadyTickRequestChain` 表现为多个标准 `BehaviorRequest`。ready tick gate 位于 Runtime / Request 内部 stage，只决定 request 是否可进入 declaration / resolver / claim / consequence / plan / commit。它不是新主层，不是 EventBus，不是独立 Motion 队列，也不是独立请求载体。

## 数据驱动实现原则

Move / Push 不写对象式控制器调用链：

```text
不写 MoveController.Push()
不让 move consequence 直接递归调用 push resolve
不保存隐藏 pending queue
不把传播链藏在对象本地状态
```

第一版只接受数据驱动路径：

```text
BehaviorRequest 表达一次行为请求
BehaviorRequestReadyTick 或等价组件表达何时可处理
BehaviorPushRequestInput 表达方向和 push 输入
source / causality 组件表达非权威来源关系
dedupe key 表达等价去重
system group 按阶段扫描显式组件
```

这样后续移动、旋转、连接、反弹等业务可以继续复用同一条 request / resolver / claim / plan / commit 主链路，而不是各自长出一套调用入口。

## Move v1 语义

MoveRequest 的目标语义：

```text
actor / resolved body 尝试沿方向移动一步
```

Move Consequence Resolve 读取：

```text
BehaviorRequest
BehaviorAcceptedClaimIntent
BehaviorResolvedBody / BehaviorResolvedMember
GridPosition
GridSpatialIndex blocker 快照
PushEntry / Pushable / MovementPermission 类 public facts 或后续等价组件
```

结果分支：

```text
目标格为空：
  生成当前 request 的 BehaviorConsequencePlan
  plan 内包含 actor / body 的 GridDisplacement plan item
  Commit 成功后 request Succeeded

目标格有不可推动 blocker：
  当前 request Blocked
  不创建后续 push request

目标格有可推动 PushEntry：
  当前 request 不递归推完整条链
  创建带 ready tick 的标准 PushRequest
  当前 request 进入 PushRequestCreated 或等价 succeeded reason
```

第一版推荐：

```text
Move 命中可推动 blocker 时，当前 MoveRequest 进入 PushRequestCreated 或等价 succeeded reason。
它表示“本次 move 成功产生了后续 push”，不表示 blocker 已经移动。
source runtime 不等待下游 push 成败。
```

如果业务希望“玩家要等箱子真的推动成功才算 move 成功”，那不是本目标的默认语义，需要单独开启 wait-child-result 模式。

## Push v1 语义

PushRequest 的目标语义：

```text
push subject 沿方向被推动一步
```

PushRequest 和 MoveRequest 一样必须重新经过：

```text
Resolver
Claim Arbitration
Consequence Resolve
Plan Arbitration
Commit
Result Lifecycle
```

Push Consequence Resolve 结果分支：

```text
目标格为空：
  生成当前 PushRequest 的 GridDisplacement plan item
  Commit 成功后 PushRequest Succeeded

目标格有不可推动 blocker：
  PushRequest Blocked
  subject 不动

目标格有可推动 PushEntry：
  当前 PushRequest 创建带 ready tick 的下一跳 PushRequest
  当前 PushRequest 不等待下一跳结果
```

这会形成分 tick 链：

```text
A move -> B push request
B push -> C push request
C push -> 成功移动或 blocked
```

是否要在 push 成功后回传并移动上游 subject，不在第一版默认范围内。第一版只保证“每一步是独立 request，并按当前事实判定”。如果需要经典推箱子里尾端先动、再逐步回传让前面实体移动，需要单独定义 `PushPropagationState` 或 `PushBackfillRequest`。

## 第一版范围

第一版应该只包含：

```text
Move 命中空格并移动
Move 命中不可推动 blocker 并 blocked
Move 命中可推动 PushEntry 后创建后续 PushRequest
PushRequest 到 ready tick 后重新进入行为主链
Push 命中空格并移动
Push 命中不可推动 blocker 并 blocked
Push 命中可推动 PushEntry 后创建下一跳 PushRequest
source request 不等待 downstream request 成败
后续 request 有 ready tick、direction、source / causality、target / entry
同 tick 同 target / direction 的后续 push request 做等价去重，不做向量合成
```

第一版不包含：

```text
同 tick AtomicPushChain
尾端成功后的回传提交
父 request pending 等待 child result
传送带 / 风场 / 自动球
PushVector 合成 / 抵消
多接触 push
旋转枢轴 push 响应
push 免疫 tag / effect
完整 MovementPermission / GameplayEffect / Attribute 系统
网络预测 / rollback
结构化 Trace
```

## 去重与合并

第一版必须避免同一个 source 在同 tick 对同一个 target 重复生成多个等价 PushRequest。v1 只做等价去重，不做 push vector 合成、抵消或增益。

推荐最小 key：

```text
ReadyTick
RequestTypeId
PushSubject 或 PushEntry
Direction
SourceKind
```

等价请求只保留一个代表 request。代表选择使用 deterministic 顺序：created tick、source request id、source stable id、local sequence。被去重的来源只记录为非权威 causality 样本。去重不能增加移动距离，不能改变 direction，不能绕过 Claim / Plan Arbitration。

如果同 tick 相反方向 push 命中同一个 subject，第一版可以先不实现合成，交给独立 request 的 Claim / Plan Arbitration 决定 winner / loser；后续再单独设计 `PushVectorComposition`。

## 与 Plan 聚合点的关系

Plan 是 **单个 request 在当前 tick 的后果聚合点**。

分 tick push 不把整条传播链塞进一个 plan。它只在当前 request 内表达当前这一步的后果：

```text
当前 request 能移动：
  生成 GridDisplacement plan item + conflict key

当前 request 需要派生后续 push：
  生成带 ready tick 的标准 BehaviorRequest
  当前 request 不递归写下游 GridDisplacement plan item
```

这保证：

```text
Plan Arbitration 只仲裁当前 tick 已求解的 plan
Commit 只提交当前 tick accepted plan
后续 push 重新读取后续 tick 的权威事实
```

## 与 Claim 的关系

Claim 仍只处理“能否尝试”的资源锁。

Move / Push request 至少需要声明：

```text
ActionSlot 或 MotionSlot
当前 PushSubject / Body 的执行资源
```

目标格最终占用、写 `GridPosition`、MoveTarget 冲突仍由 Consequence Plan 的 conflict key 表达，不提前塞进 Claim candidate。

## 与 Result 的关系

每个 request 只产生自己的最终 `BehaviorResult`。

```text
MoveRequest 产生 PushRequest
MoveRequest 的 Result 不等于 PushRequest 的 Result
PushRequest 后续失败，不自动回滚 MoveRequest
```

如果某个行为程序想等待下游 push 结果，需要显式的 wait-child-request / causality join 语义；这不是第一版默认。

## 手动端到端验证目标

第一版完成后，用户应该能在 Unity 中手动验证：

```text
1. 玩家或测试 actor 面前为空，输入 move，actor 在 Commit tick 后移动一格。
2. actor 面前是不可推动 blocker，输入 move，actor 不动，request 返回 blocked。
3. actor 面前是 pushable box，输入 move，本 tick 创建后续 push request，actor 不直接递归推动整条链。
4. 到 ready tick 后，box 的 push request 重新进入行为链，box 前方为空则 box 移动。
5. 到 ready tick 前，手动或另一个行为移动 box / blocker，后续 push 按新事实重新判定。
6. 两个连续 box 的场景中，push 每 tick 只推进一跳或一个明确步骤，不在一个 request 中一次性提交整条链。
7. 任何一步 blocked 时，只影响当前 request；已完成的上游 request 不回滚。
8. 整个过程中没有绕过 TickPipeline、Plan Arbitration、Commit 或 EntityLifecycle。
```

自动验证至少运行 Unity EditMode 测试：

```text
BehaviorMovePushTests
BehaviorConsequencePlanTests
BehaviorCommitTests
BehaviorRequestLifecycleTests
BehaviorProgramRuntimeFoundationTests
BehaviorClaimCandidateTests
BehaviorClaimArbitrationTests
BehaviorPropagationResolverTests
```

## 后续能力

```text
AtomicPushChain：一个 request 内原子求解整条链。
PushBackfill：尾端成功后按传播状态回传移动上游 subject。
PushVectorComposition：同 tick 多来源 push 合成、抵消、路径拆分。
PushOnEnter：传送带 / 风场 / 地格进入或停留输出 push request。
MovementPermission：CanMove / CanBePushed / CanBeMechanismPushed 等能力事实。
PushImmunity：机关 push 免疫、tag / effect / attribute gate。
RotatePivotPush：旋转枢轴与 push 接触响应。
StructuredTrace：展示 request 派生、阻挡、合并、winner / loser 和 commit 原因。
```

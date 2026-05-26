## Context
当前 Behavior Service 主链已经收口为：

```text
Runtime / Request
Resolver
Claim Arbitration
Consequence Resolve
Plan Arbitration
Commit
Result Lifecycle
```

Move / Push v1 目前在 `BehaviorRigidBodyGridDisplacementResolveSystem` 中完成方向读取、Body member 收集、GridSpatialIndex blocker 检查、pushable 判断、downstream PushRequest 创建、plan/effect/conflict key 生成和 terminal 写入。

这个结构能验证第一条 Move / Push 链路，但它把 movement 来源直接求解成最终 plan。结果是：

```text
两个来源推同一个 Body 同方向 -> 只能变成多个 final plan 冲突
两个来源推同一个 Body 反方向 -> 不能自然抵消
Rooted / Wind / Conveyor / GE modifier -> 没有同类输入聚合点
Plan Arbitration -> 被迫处理“输入融合”，而它本来只应处理最终写事实冲突
Claim -> 容易被误用成 movement 独占剔除
```

## Goals
- 新增 Service / Behavior 内的 typed `Movement Aggregator`。
- Move / Push 第一版改为 movement contribution producer。
- Aggregator 在当前 tick 内按 movement subject / Body 聚合 contribution。
- Aggregator / Solve 产出抽象 movement outcome；Core 只把 `CanMove` outcome 转成 final `GridDisplacement` plan，MovePush 具体 handler 才能把 `BlockedByPushable` outcome 转成 ready-tick downstream PushRequest。
- 保留现有 Plan Arbitration / Commit 边界。
- 保留 ready-tick PushRequest 语义，不实现 AtomicPushChain。
- 使用 UE/GAS 接近的 Aggregator 词，不新增泛化 `Channel`。

## Non-Goals
- 不实现通用 Aggregator 框架。
- 不实现独立 Motion 层、Motion 队列或 Motion commit。
- 不实现 GameplayEffect、Attribute、Tag、ActiveEffect 的完整系统。
- 不实现 Conveyor / Wind / Rebound / Rope 的正式 producer；最多允许测试专用 movement contribution producer 验证聚合。
- 不实现 AtomicPushChain、PushBackfill 或同 request 递归整条 push 链。
- 不改变 `GridPosition` 的权威写入边界。
- 不让 Presentation / Debug 直接写 movement result。

## Decisions

### Decision: 使用 Movement Aggregator，不使用 Channel
`Channel` 太泛，会让 ability、movement、attribute、tag、plan conflict 都看起来像同一个抽象。当前需要的是 Movement 业务族内的 typed aggregator。

第一版只批准：

```text
Movement contribution
-> Movement Aggregator
-> Movement Solve Outcome
-> CanMove: Core PlanBuild -> final GridDisplacement plan
-> BlockedByPushable: MovePush handler -> ready-tick PushRequest
-> Blocked / Neutralized / Unresolved: terminal / diagnostic
```

未来如果 Attribute / Tag / GE 需要聚合，单独通过 OpenSpec 引入 `Attribute Aggregator`、`Tag Aggregator`，不提前抽公共泛型框架。

### Decision: Movement 是 Behavior / Consequence 业务族，不是独立层
Movement 处理 Move / Push / 后续 Conveyor / Wind / Rebound / Rope 等空间后果。它位于 Service / Behavior 的 Consequence Resolve 到 Plan 之间，不新增 `Service/Motion` 主层，不绕过 TickPipeline，不写权威事实。

文件夹结构采用：

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/
  Movement/
    Core/
      Components/
      Systems/
    MovePush/
      Systems/
```

含义：

```text
Consequence = 更广义的后果求解边界，承载 movement 和后续非 movement 规则
Consequence/Movement/Core = Movement contribution、aggregate、solve outcome、plan build 的通用契约和系统
Consequence/Movement/MovePush = Move / Push 如何生产 movement contribution 的具体业务实现
Plan = final plan、effect、conflict key 和 Plan Arbitration
```

Request 阶段的 MovePush 具体声明不放在 `Request/Core`：

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/
  Core/
    Components/
    Systems/
  MovePush/
    Components/
    Systems/
```

含义：

```text
Request/Core = BehaviorRequest envelope、RequestTypeId、RequestDeclaration、ready tick gate、stage filter 等通用契约
Request/MovePush = Move / Push request type id、PushRequest typed input、dedupe、causality、Move / Push declaration systems
Consequence/Movement/MovePush = Move / Push 在 Consequence 阶段如何生产 contribution、如何消费 pushable outcome
```

`Request/MovePush` 的系统仍然运行在 `BehaviorRequestDeclarationSystemGroup`。文件夹分离表达的是抽象 / 具体分离，不改变 stage 顺序：声明系统只补 request 参数和 resolver contract，不产生 contribution、plan、result，也不写权威事实。

不采用：

```text
Service/Behavior/Movement
Service/Behavior/Motion
Service/Motion
Service/Behavior/Channel
Service/Behavior/Aggregator
Service/Behavior/Request/Core/MovePush
```

这样 folder 本身表达“Movement 是 Consequence 下的一个具体业务族”，同时避免把 Aggregator 做成和 Runtime / Claim / Plan / Commit 并列的新模块。

### Decision: 抽象契约和具体实现分离
Movement 的共享数据和聚合系统放在 `Consequence/Movement/Core`。Move / Push 只作为第一批 producer，放在 `Consequence/Movement/MovePush`。

第一版分离边界：

```text
Consequence/Movement/Core/Components
  BehaviorMovementContribution
  BehaviorMovementContributionGenerated
  BehaviorMovementAggregate
  BehaviorMovementAggregateGenerated
  BehaviorMovementSolveOutcome

Consequence/Movement/Core/Systems
  BehaviorMovementAggregatorSystem
  BehaviorMovementSolveSystem
  BehaviorMovementPlanBuildSystem

Consequence/Movement/MovePush/Systems
  BehaviorMovePushMovementContributionSystem
  BehaviorMovePushBlockedByPushableSystem
```

`BehaviorMovePushMovementContributionSystem` 只知道 Move / Push request 如何转成 contribution。`BehaviorMovementAggregatorSystem` 不知道 Move / Push、Conveyor、Wind 或 GE 的具体 request 类型，只读 contribution 契约。

`BehaviorMovementSolveSystem` 只负责把 aggregate 和 grid / body facts 求解成抽象 outcome，例如：

```text
CanMove
BlockedByObstacle
BlockedByPushable
Neutralized
Unresolved
Invalid
```

`BehaviorMovementPlanBuildSystem` 只把 `CanMove` outcome 转为现有 `GridDisplacement` plan / effect / conflict key。`BehaviorMovePushBlockedByPushableSystem` 才能把 `BlockedByPushable` outcome 转为 ready-tick downstream `PushRequest`。

Core 不能：

```text
创建 BehaviorRequest(Push)
设置 PushRequestCreated terminal
引用 BehaviorMovePushRequestTypes
依赖 MovePush dedupe key / causality sample
```

同样，`Request/Core` 不能：

```text
声明 BehaviorMovePushRequestTypes
声明 BehaviorPushRequestInput
声明 BehaviorPushRequestDedupeKey
声明 BehaviorPushCausalitySample
运行 Move / Push declaration system
引用 BehaviorGridDisplacementInput、MoveDirection 或 RigidBodyScopeTag 等具体 MovePush 声明细节
```

这些内容属于 `Request/MovePush` 具体请求声明模块。这样 Request 阶段仍然可以有具体 behavior 的 adapter，但 Core 不认识任何具体 behavior。

如果后续加入 Conveyor / Wind，应新增：

```text
Consequence/Movement/Conveyor/Systems
Consequence/Movement/Wind/Systems
```

它们只能生产同一套 Core contribution，不新增自己的 plan / commit 旁路。

### Decision: Claim 不处理 movement 合成
Claim 只处理显式独占执行资源，例如 `ActionSlot`、`CastSlot`、`WeaponSlot`、`InteractionSlot`、`RotationSlot`。默认 `MotionSlot` 不能作为 Move / Push 或 movement contribution 的聚合点。

多个 movement 来源应先进入 Movement Aggregator。最终 plan 再交给 Plan Arbitration 处理写事实冲突。

### Decision: v0 只支持一格 cardinal movement
v0 聚合规则保持最小：

```text
同向 contribution -> 合成 strength
反向 contribution -> 抵消 strength
抵消为 0 -> 不生成 displacement plan，并产生明确 terminal / diagnostic
垂直轴同时存在 -> 不猜 diagonal，不按 query 顺序选轴，产生明确 unresolved / failed outcome
Rooted / blocked modifier -> 可作为 block contribution 或明确 aggregator outcome
```

`MoveDirection` 当前能表示 diagonal，但 Movement Aggregator v0 不批准 diagonal 合成。已有 diagonal 输入必须被明确拒绝或转为 failed outcome，不能悄悄斜向移动。

### Decision: Core 只产出抽象 outcome，不创建 MovePush 请求
Movement Core 可以读取 grid / body facts 判断 outcome，但不能执行 MovePush 的具体业务后续。

```text
Core 可以产出 BlockedByPushable(blocker, direction)
Core 不能创建 BehaviorRequest(Push)
Core 不能设置 PushRequestCreated
Core 不能依赖 BehaviorMovePushRequestTypes.PushRequest
```

MovePush 具体系统消费该 outcome：

```text
BlockedByPushable
-> Consequence/Movement/MovePush 创建 ready-tick PushRequest
-> source request terminal Succeeded / PushRequestCreated
```

### Decision: Movement plan 输出复用现有 Plan / Commit
Movement Core 不新增新的 commit 类型。v0 的 `CanMove` outcome 仍转成：

```text
BehaviorConsequencePlan(PlanKind = GridDisplacement)
BehaviorGridDisplacementEffect
BehaviorPlanConflictKey
```

Commit 仍只消费 accepted `GridDisplacement` plan。

### Decision: downstream PushRequest 仍是标准 request
当 movement solve outcome 为 `BlockedByPushable` 时，MovePush 具体系统创建 ready-tick downstream `PushRequest`，不在当前 request 内递归求解 downstream displacement。

当前 source request 的结果语义保持：

```text
命中 pushable blocker
-> 创建 downstream PushRequest
-> source request terminal Succeeded / PushRequestCreated
-> source request 不等待 downstream result
```

### Decision: 旧 `add-body-motion-input-v0` 不作为实现入口
旧 change 的业务目标相近，但命名会重新引入“Motion input / Body Motion”理解负担。本 change 以 Movement Aggregator 为准。后续应删除、归档为 abandoned，或重写旧 change，使它不再与本 change 重叠。

## Proposed Flow

```text
BehaviorRequest(Move/Push)
-> Request Declaration writes BehaviorGridDisplacementInput / resolver contract
-> Resolver outputs Body / members
-> Consequence/Movement/MovePush producer writes current tick contribution
-> Consequence/Movement/Core Aggregator groups contributions by MovementSubject / resolved Body + tick
-> Consequence/Movement/Core Solve validates aggregate against GridPosition + GridSpatialIndex
-> BehaviorMovementSolveOutcome
-> CanMove: Core PlanBuild creates BehaviorConsequencePlan + BehaviorGridDisplacementEffect + BehaviorPlanConflictKey
-> BlockedByPushable: MovePush handler creates downstream PushRequest
-> Plan Arbitration
-> Commit writes GridPosition
-> Request Result Lifecycle emits result
```

Pushable blocker path:

```text
Movement aggregate target cell contains PushableTag blocker
-> Movement Core Solve emits BlockedByPushable outcome
-> Movement/MovePush handler creates standard PushRequest with ready tick
-> source request terminal Succeeded / PushRequestCreated
-> no downstream displacement is written into current plan
```

## Data Shape

Names may be adjusted during implementation, but the approved semantics are:

```text
BehaviorMovementContribution
  RequestId
  SourceRequestEntity
  SubjectBody
  Direction
  Strength
  SourceKind
  Tick
  Priority
  StableSortKey

BehaviorMovementContributionGenerated
  Tick

BehaviorMovementAggregate
  SubjectBody
  Direction
  Strength
  Status
  Tick
  PrimaryRequestId or representative source

BehaviorMovementAggregateGenerated
  Tick

BehaviorMovementSolveOutcome
  SubjectBody
  Status
  Blocker
  Direction
  Tick
```

如果实现选择 buffer 而不是独立 entity，也必须满足：

```text
contribution 不是权威事实
aggregate 不是跨 tick 事实
每个 tick 可重建
不绕过 BehaviorRequest / Plan / Commit
```

## Risks / Trade-offs
- 风险：Aggregator 选一个代表 request 后，多个 source 的 result 语义可能不清楚。缓解：v0 明确记录 affected source requests，至少保证被抵消 / unresolved 的 source request 都能 terminal，不出现永远 pending。
- 风险：Move / Push 原有直接 plan 测试会大面积变化。缓解：先新增 Movement Aggregator 测试，再迁移 Move / Push 断言，保持 Debug 手动路径不变。
- 风险：旧 change `add-body-motion-input-v0` 与本 change 同时存在导致误实现。缓解：proposal 明确 supersedes，后续进入实现前先处理或停用旧 change。
- 风险：垂直轴 contribution 的 v0 结果容易争议。缓解：先选最保守策略：明确 failed / unresolved，不产生位移，不按 query 顺序猜 winner。
- 风险：Core 再次混入 MovePush 具体行为。缓解：spec 和测试必须验证 Core 不引用 `BehaviorMovePushRequestTypes`，不创建 `PushRequest`，只产出 `BlockedByPushable` outcome。
- 风险：`Request/Core` 再次变成具体 behavior 的杂物间。缓解：spec 和测试必须验证 `Request/Core` 不包含 MovePush request type、PushRequest input / dedupe / causality、Move / Push declaration systems，也不引用 movement / rigid body 具体输入。

## Open Questions
- 抵消为 0 时，source requests 的 `BehaviorResultKind` 应使用 `Blocked`、`Rejected`，还是新增更精确的 terminal detail？v0 proposal 建议复用现有 result kind，并在 detail 写 `MovementNeutralized`。
- 垂直轴冲突时，是否应进入 Plan Arbitration 让 priority 决定，还是 aggregator 直接 unresolved？v0 proposal 建议 aggregator 直接 unresolved，因为这是同类 movement 输入融合，不是最终 plan 冲突。
- Movement aggregate 是否以独立 entity 表达，还是作为 request / body 上的 dynamic buffer 表达？实现阶段可按最小改动选择，但不能成为长期权威事实。

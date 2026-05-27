## Context

当前 Behavior Service 已经把主链路拆成：

```text
Runtime / Request
-> Request Gate / Declaration
-> Resolver
-> Claim
-> Consequence Resolve
-> Plan Arbitration
-> Commit
-> Result Lifecycle
```

`refactor-behavior-module-boundaries` 已经收口目录、阶段命名和 Pipeline / Modules 归属。`add-gameplay-effect-v0` 已经让 GE 作为 `Service/Gameplay/Effect` 下的持续状态存在，但 GE 还没有被 Behavior / Movement 正式消费。

本 change 只解决 Consequence 阶段的模块接入合同，不实现新的玩法效果。

## Goals

- 让 Consequence 模块通过 ECS 数据合同接入，而不是通过运行时 C# handler registry、运行时反射扫描或对象引用。
- 明确模块输入、输出和禁止写入边界。
- 让 MovePush、未来 Rooted / Conveyor / Wind / ApplyGE / Damage / Relation intent 都能按同一个 Consequence 插槽规划。
- 保持 Plan Arbitration 和 Commit 仍然是共享阶段，不被具体模块私有化。
- 为后续 GE 只读接入和 GA -> GE bridge 留出 approved seam，但不在本 change 实现。

## Non-Goals

- 不实现 Rooted 阻止移动。
- 不读取 `OwnedGameplayTag` 或 `GameplayModifierAggregate`。
- 不实现 `BehaviorApplyGameplayEffectIntent`、GE apply ack 或 GA -> GE result bridge。
- 不实现 Damage、Attribute、Cost、Cooldown、Stacking、Periodic GE 或 Triggered GE。
- 不新增 EventBus、独立 Motion 队列、独立 result entity、独立 commit path 或新的 behavior request 入口。
- 不引入运行时可变 `IConsequenceHandler<T>` registry、运行时反射发现或运行时插件系统。

## Decisions

### Decision: 使用 ECS typed component contract，不做运行时 handler 插件框架

Consequence 模块应通过具体 ECS system、component、buffer 和 system group 排序接入。共享 helper 可以存在，但不能持有权威状态，不能作为运行时可变 handler registry。

允许编译期 / 编辑器期反射扫描并生成静态 catalog，例如模块 id、request type、effect kind 或配置 metadata。运行时只能读取生成结果；不能在运行时扫描 assembly、动态注册 handler、用 registry 绕过 ECS system group，也不能让 generated catalog 执行私有 commit / result path。

原因：

- Unity ECS 的扩展点更适合 closed concrete systems 和 typed components。
- 运行时接口分发 / 可变 registry 会让调试、AOT、排序和权威边界更难验证。
- 当前已有 resolver / claim / movement reducer 都是 component contract 模式，继续沿用能降低复杂度。

### Decision: Consequence 模块只产出“非权威后果”

模块可以写：

```text
typed reducer input
typed reducer outcome
BehaviorConsequencePlan
typed plan effect
BehaviorPlanConflictKey
BehaviorConsequencePlanSource
BehaviorRequestTerminal
approved downstream BehaviorRequest
request-owned Trace
```

模块不能写：

```text
GridPosition
TreeChild
GraphEdge
BodyMember
PendingDestroy / DestroyRequest
BehaviorResult
BehaviorRuntime state
ActiveGameplayEffect
OwnedGameplayTag / GameplayModifierAggregate
TransientEventTag / transient event entity
Presentation view / cue
```

原因：Consequence 负责算“如果这个 request 成立，会产生什么后果”，但最终事实写入仍属于 Commit、GE lifecycle、Relation Protocol 或对应权威系统。

### Decision: typed reducer 是模块内部聚合点，不是泛化 Aggregator

Movement Contribution Reducer 是 Movement 业务族内部 reducer。未来 Attribute、Tag、Damage、Relation 或 GE 聚合不能复用它当泛化 Aggregator；需要分别通过独立 OpenSpec 引入自己的 typed reducer 或权威系统。

### Decision: GE 当前只能作为未来只读输入预留

本 change 允许文档和 spec 描述未来 Consequence 模块可以读取 GE 派生视图：

```text
OwnedGameplayTag
GameplayModifierAggregate
```

但本 change 不新增读取系统，不定义 tag id，不改变 MovePush 行为。

## Proposed Contract Shape

```text
Concrete module request declaration
-> adds typed request input / resolver declaration / optional claim declaration

Resolver
-> writes BehaviorResolveResult + resolved output

Consequence module
-> reads request + resolved output + approved facts/views
-> writes typed reducer input or final plan/effect/conflict key
-> or writes terminal

Plan Arbitration
-> chooses accepted/rejected plans

Commit / domain-specific authority system
-> writes authoritative facts

Result Lifecycle
-> emits BehaviorResult
```

第一版实现可以只补最小共享 marker / helper / tests，用 MovePush 现有路径验证合同，不要求引入真实 Rooted 或 GE 消费。

## Risks / Trade-offs

- Risk: 合同写得太抽象，变成空文档。
  - Mitigation: tasks 要包含 EditMode 合同测试，验证测试模块只能通过 approved inputs/outputs 接入。
- Risk: 为未来 GE 预留被误读为已经接入 GE。
  - Mitigation: spec 和 tasks 明确不读取 `OwnedGameplayTag` / `GameplayModifierAggregate`，只记录未来输入边界。
- Risk: 过早引入运行时插件框架。
  - Mitigation: 明确禁止运行时可变 handler registry，允许编译期生成静态 catalog，但运行时执行仍由 concrete ECS systems 承担。

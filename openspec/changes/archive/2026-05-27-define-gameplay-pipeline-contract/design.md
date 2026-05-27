# Gameplay Pipeline 链路契约设计

## Context

当前项目已经形成几个相对稳定的事实：

```text
Infrastructure 提供 TickPipeline / EntityLifecycle / DeferredDestroy
Domain 持有 Grid / Tree / Graph / Body 等权威事实
Behavior pipeline 负责 request / resolver / claim / consequence / plan / commit / result
Gameplay Effect v0 负责 ActiveGameplayEffect / tag view / modifier view
Presentation 只读 view / cue，不写权威事实
```

用户当前的主要问题不是缺一个具体玩法，而是缺少“玩法概念接入统一链路”的判断依据。GAS 中的 tag、effect、attribute、cost、cooldown、execution、cue 都可以借鉴，但需要落到本项目的 ECS 分层与现有管线里，而不是引入一个中心化系统绕过现有边界。

## Goals

- 定义本项目统一 Gameplay Pipeline 语义，明确每个阶段的职责和禁止事项。
- 说明 GE、Behavior、Relation、Movement、Commit、Presentation 之间的合法连接方式。
- 给后续借鉴 GAS 概念提供落点：tag、effect、attribute、execution、cost、cooldown、granted ability、cue。
- 规定 adapter / bridge 是“翻译输入”的模块，不是新权威路径。
- 先清理链路契约，不绑定任何具体玩法闭环。

## Non-Goals

- 不实现具体玩法规则，例如 Rooted blocks Move。
- 不实现完整 GA / Ability runtime。
- 不新增 Attribute、Damage、Cooldown、Cost runtime。
- 不实现 GE periodic / triggered executor。
- 不修改现有 TickPipeline flag 或 Behavior system group 排序。
- 不将 Presentation cue 实现为新的权威事件分发系统。

## Proposed Pipeline Language

统一链路使用下面的阶段语言：

```text
Input / Runtime
-> Request
-> Gate
-> Resolve
-> Rule Producer / Rule Module
-> Plan
-> Arbitration
-> Commit
-> Result
-> State Update
-> Presentation Read
```

这些词不是要求每个模块都新增文件夹，而是用来判断职责：

- `Input / Runtime`：玩家、AI、debug、BehaviorRuntime 或后续 ActionRuntime 的执行进度。
- `Request`：跨 tick、可被 gate / resolve / lifecycle 管理的“想做什么”。
- `Gate`：根据状态、ready tick、资源、冷却、tag、lifecycle 判断请求能否继续。
- `Resolve`：把 request 的 subject / target / scope 解析成当前世界可用的候选视图。
- `Rule Producer / Rule Module`：把合法 request 和 resolved input 转成非权威 consequence、typed contribution、terminal 或下游标准 request。
- `Plan`：当前 tick 待提交的非权威结果和冲突键。
- `Arbitration`：对显式 claim 或 plan conflict 进行稳定仲裁。
- `Commit`：唯一写入对应权威事实的阶段。
- `Result`：把 terminal / commit outcome 回链给 runtime / debug。
- `State Update`：状态类模块在自己授权 tick 内更新自己的权威玩法状态和派生视图。
- `Presentation Read`：只读事实、view、cue，物化显示，不写权威事实。

## Decisions

### Decision: Gameplay State 不是行为入口

Gameplay State 包括当前 GE v0 的：

```text
ActiveGameplayEffect
OwnedGameplayTag
GameplayModifierAggregate
```

后续也可能包括：

```text
Attribute
Cooldown state
Action state
```

这些状态可以被 Gate、Rule Producer、Apply Gate、Presentation Read 读取，但不能自行创建 BehaviorRequest、写 Grid / Graph / Body 或控制 BehaviorRuntime 跳转。

### Decision: Request 是跨模块协作入口

当前标准请求包括：

```text
BehaviorRequest
GameplayEffectApplyRequest
GameplayEffectRemoveRequest
Relation Protocol command request
```

后续 DamageRequest、AttributeChangeRequest 或 ActionActivationRequest 必须说明自己属于哪个 pipeline 阶段，并通过 TickPipeline 授权消费。

### Decision: Adapter / Bridge 只做翻译

Adapter / bridge 可以做：

```text
GE tag view -> request gate input
GE modifier view -> movement parameter / typed contribution producer input
Behavior result / rule outcome -> GameplayEffectApplyRequest
GE relation tag / intent -> Relation Protocol command
State or result cue -> Presentation input
```

Adapter / bridge 不能做：

```text
直接写 ActiveGameplayEffect
直接写 GridPosition
直接写 GraphEdge / TreeChild / BodyMember
直接创建 BehaviorResult
绕过 TickPipeline 消费请求
绕过 EntityLifecycle 销毁 entity
```

### Decision: GAS 语义可借鉴，但不搬中心化形状

本项目可以借鉴：

```text
GameplayTag
GameplayEffect
ActiveGameplayEffect
Modifier
Attribute
ExecutionCalculation
Cost GE
Cooldown GE
GrantedAbility
ActivationOwnedTags
ActivationBlockedTags
Immunity
Stacking
Duration policy
Periodic execution
GameplayCue 语义
```

但落点必须是本项目现有分层：

```text
GameplayTag -> Gameplay State view / Gate
GameplayEffect -> Gameplay State lifecycle
Modifier -> Gameplay State view / typed adapter input
Attribute -> Gameplay State + Attribute Commit
ExecutionCalculation -> Rule Module / Effect Executor
Cost -> Attribute request / Attribute Commit / gate
Cooldown -> GE 或 Gameplay State + Gate
GrantedAbility -> 后续 Action/Ability registry adapter
GameplayCue -> Presentation cue adapter
```

不引入中心化 `AbilitySystemComponent` 作为所有玩法状态和执行的唯一入口。

### Decision: Authority 按事实类型归属

权威写入归属必须明确：

```text
GridPosition -> Behavior Commit
GraphEdge / Tree / Relation semantic -> Relation Protocol / Relation systems
BodyMember / Body lifecycle -> Relation Body lifecycle
ActiveGameplayEffect -> GE lifecycle
OwnedGameplayTag / GameplayModifierAggregate -> GE derived view rebuild
Attribute current/base -> 后续 Attribute authority / commit
BehaviorResult -> request-result lifecycle
Presentation object / materialization -> Presentation runtime，只代表显示状态
```

如果一个新模块要写新的权威事实，必须在对应事实的 Path / OpenSpec 中声明，而不是作为 adapter 旁路写入。

## Risks / Trade-offs

- 风险：contract 过抽象，不能指导实现。
  缓解：tasks 要求把现有模块逐一归位，并补 Path 文档与 contract tests。
- 风险：和 `behavior-service-modular-contracts` 重叠。
  缓解：本 change 只定义跨 Gameplay / Behavior / Effect / Relation / Presentation 的链路契约；Behavior 内部模块边界仍由现有 spec 负责。
- 风险：误以为 contract 已实现所有桥。
  缓解：proposal 和 spec 明确本 change 不实现玩法 adapter，只规定后续 adapter 的合法接入方式。
- 风险：GAS 概念被拒绝得太早。
  缓解：设计承认 GAS 语义可大量借鉴，只限制其落地形状必须符合项目分层。

## Migration / Apply Plan

apply 阶段建议顺序：

```text
1. 新增 Goal / Path 文档，定义 Gameplay Pipeline Contract。
2. 更新 GE、Behavior、Movement、Commit、Relation、Presentation 相关 Path 的双向依赖。
3. 补 contract tests，优先验证现有模块没有越权行为。
4. 不新增具体玩法闭环。
```

## Open Questions

- 是否把 `Gameplay Pipeline Contract` 作为 Service/Gameplay 下的长期顶层文档，还是同时在 Goal roadmap 中作为跨层章节？
- 后续具体玩法闭环的第一个 change 仍未确定；本 change 不做选择。

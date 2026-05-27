# Gameplay Effect v0 设计

## Context

项目当前已经有两条清晰边界：

```text
Behavior pipeline = GA-like 行为执行与跨 tick request 编排
Domain Relation / Grid / Lifecycle = 权威事实写入与派生事实
```

之前文档多次明确：Behavior Tag Policy 不是完整 GameplayTag，Movement Reducer 不是 GE Aggregator，Commit v0 不写 GameplayTag / Effect。现在要补的是第三块：

```text
GameplayEffect = 目标身上的持续状态、granted tag 和 modifier 来源
```

GE v0 应接近 UE GAS 的核心语义，但不一次性实现完整 GAS。

## Goals

- 建立 `ActiveGameplayEffect` 作为 `Service/Gameplay` 下的权威玩法状态。
- 让 GE apply / remove 走 request + TickPipeline，而不是外部直接写 active effect。
- 用 `SimulationTick` 表达 duration、expire 和 remove timing。
- 支持 `GameplayEffectSpec` 静态 registry，后续可替换为 Luban provider。
- 支持 granted tag，并生成 target 上可查询的 tag count 派生视图。
- 支持简单 int modifier，并生成 target 上可查询的 modifier aggregate 派生视图。
- 保持 Behavior pipeline、Relation、Move / Push 只读取 GE 产出的稳定视图，不认识具体 GE spec。

## Non-Goals

- 不做 Attribute base/current、Attribute set、clamp、cost、damage、heal。
- 不做 stack、refresh、replace、source aggregation、immunity、dispel query。
- 不做 periodic / triggered executor。
- 不让 GE v0 自动创建 BehaviorRequest。
- 不做 tag hierarchy 查询，只预留 tag 命名空间和 id。
- 不做编辑器；后续实现后再接调试编辑器 / Luban。
- 不做网络同步实现，只保持 deterministic 数据形状。

## Decisions

### Decision: GE 是 Service/Gameplay 权威玩法状态

`ActiveGameplayEffect` 表达“某个效果当前真实存在于目标上”。它不是 Domain/Grid/Relation 的基础事实，不是 Behavior runtime 私有状态，也不是 Presentation 状态。

GE 可以成为 tag / modifier / intent 的来源；具体空间行为、移动求解、Graph / Body 生命周期仍由对应模块负责。

### Decision: Apply 和 Remove 都是 request

外部不能直接创建或删除 active effect。第一版入口是：

```text
GameplayEffectApplyRequest
GameplayEffectRemoveRequest
```

系统只在 ActiveGameplay 授权 tick 中消费 request。这样避免绕过 TickPipeline，也让 EditMode 测试能覆盖等待、消费和失败路径。

### Decision: Spec 第一版用 static registry

第一版用 C# 静态 registry 提供 `GameplayEffectSpec`：

```text
SpecId
DurationTicks
GrantedTags
Modifiers
Priority
```

后续 Luban 只替换 spec provider，不改变 active effect、tag view、modifier view 的 runtime 语义。

### Decision: Tag 是 id，v0 只精确匹配

`GameplayTagId` 用数值 id 表达，不为每个 tag 创建 ECS component 类型。tag 可以采用层级命名约定，例如：

```text
State.Rooted
State.Stunned
Relation.Connectable.Left
```

但 v0 只支持精确 id 匹配。父级查询、tag query expression、include / exclude group 后续单独做。

### Decision: Modifier v0 使用 int 与 Add / Override

第一版 modifier 使用 deterministic int 值。操作类型只支持：

```text
Add
Override
```

聚合规则：

```text
Add：求和
Override：按 Priority 取最高；Priority 相同按 SpecId / ActiveEffectId 稳定打破平局
```

不做 Multiply，避免先引入顺序、float、rounding、clamp 和 attribute base/current。

### Decision: Derived view 不是来源事实

权威来源是 `ActiveGameplayEffect` 和它关联的 spec。target 上的：

```text
OwnedGameplayTag
GameplayModifierAggregate
```

是派生视图。它们可以被 Behavior / Relation / Presentation 读取，但不解释“为什么存在”；原因仍追溯到 active effect。

### Decision: GE v0 不自动发 BehaviorRequest

GE v0 不实现 periodic / triggered executor。原因不是“不能做”，而是当前缺少 stack、period、last executed tick、missed tick 补偿、失败重试、归因和幂等语义。

后续可以新增：

```text
PeriodicGameplayEffectExecutor
TriggeredGameplayEffectExecutor
```

由它们读取 active effect，再创建标准 BehaviorRequest。该能力需要单独 OpenSpec。

## Data Shape

建议 runtime 数据形状：

```text
GameplayEffectSpecId
GameplayTagId
GameplayModifierChannelId
GameplayModifierOp

GameplayEffectApplyRequest
  SpecId
  Source
  Instigator
  Target

ActiveGameplayEffect
  ActiveEffectId
  SpecId
  Source
  Instigator
  Target
  StartTick
  ExpireTick
  State

GameplayEffectRemoveRequest
  ActiveEffect

OwnedGameplayTag
  TagId
  Count

GameplayModifierAggregate
  ChannelId
  AddValue
  OverrideValue
  HasOverride
```

实际实现可以拆成多个组件 / buffer，但必须保持 request、active fact、derived view 的边界清晰。

## Flow

```text
ApplyRequest + ActiveGameplay
-> 读 static spec
-> 验证 target 可用
-> 创建 ActiveGameplayEffect
-> 根据 duration 写 StartTick / ExpireTick
-> 标记 tag / modifier view dirty
-> 消费 apply request
```

```text
ActiveGameplayEffect exists
-> tag view rebuild 读取所有 active GE granted tags
-> modifier view rebuild 读取所有 active GE modifiers
-> 写 target 上的派生 tag / modifier aggregate
```

```text
SimulationTick >= ExpireTick 或 RemoveRequest
-> ActiveGameplay 授权时把 active effect 标记 expired / removed
-> 标记 tag / modifier view dirty
-> 通过 EntityLifecycle 清理 active effect entity
```

## Relationship To Behavior

Behavior pipeline 可以读取 GE 产出的派生视图，但不能认识具体 GE spec：

```text
Rooted GE -> OwnedGameplayTag(State.Rooted)
Move / Push 后续读取 State.Rooted 或 Movement modifier
```

```text
Heavy GE -> GameplayModifierAggregate(Movement.PushWeight)
Push solve 后续读取 aggregate
```

Behavior Program Runtime 仍只负责执行进度、等待 request、分支和 result。GE 不属于 runtime stack，也不是 BehaviorRequest 的私有状态。

## Relationship To Relation

GE v0 可以为后续 Relation bridge 提供 tag / modifier / intent，但本 change 不自动创建 `GraphEdge`。

后续如果要做“临时连接”：

```text
GE grants Relation.Connectable.Left
Relation bridge 读取 tag / intent
Relation bridge 通过 RelationCrud 创建 GraphEdge + HardEdgeTag
Body lifecycle 派生 Body
```

GE 不直接写 `GraphEdge`、`TreeChild`、`BodyMember` 或 `BodyDirtyTag<TScope>`。

## Risks

- 风险：GE 被做成万能行为调度器。
  缓解：v0 不实现 periodic / triggered executor，spec 明确 GE v0 不创建 BehaviorRequest。
- 风险：Tag 派生视图被误当权威来源。
  缓解：文档和测试要求 active effect 是来源，tag view 是派生。
- 风险：Modifier 过早泛化成完整 Attribute。
  缓解：v0 只有 int Add / Override 和 aggregate view，不做 base/current、clamp、cost 或 damage。
- 风险：后续 Luban 接入改 runtime。
  缓解：v0 只依赖 spec provider 接口语义，static registry 是临时 provider。

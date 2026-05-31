## Context

当前 GE v0 的来源是 C# 静态注册：

```text
GameplayEffectStaticSpecRegistry.Register(GameplayEffectSpec)
```

运行时流程是：

```text
GameplayEffectApplyRequest
-> GameplayEffectApplySystem
-> ActiveGameplayEffect
-> GameplayEffectViewRebuildSystem
-> OwnedGameplayTag / GameplayModifierAggregate
```

Behavior VM 当前的职责是执行配置好的 `BehaviorDefinition`，通过 `WaitRequest` 发标准 `BehaviorRequest`，再由 request / resolver / module / plan / commit / result lifecycle 处理世界后果。VM 不读 GE spec，不维护 GE duration，不自己扫描 tag。

这个 change 要补的是两件事：

```text
GE 配置从 C# registry 迁到 Excel / Luban 表源
GE 状态触发行为时，有一个清楚的 adapter 聚合点
```

## Goals

- 让 GE spec 可以由 Excel / Luban 配置，运行时消费生成后的数字 catalog / provider。
- 让 `Ropeable` 成为 GE granted tag 的普通配置案例，而不是独立能力系统。
- 为周期、中毒、燃烧、状态触发等“被动触发行为”提供统一 GE Trigger Adapter 边界。
- 明确 GE core、GE Trigger Adapter、Behavior VM、具体模块的职责。
- 明确 trigger 的聚合点和去重键，避免每个 active effect 直接发 request 形成分裂路径。

## Non-Goals

- 不在 proposal 阶段写 C# 实现。
- 不实现完整 Attribute、Damage、Heal、Cost、Cooldown authority。
- 不让 GE core 直接创建 `BehaviorRequest` 或执行 `BehaviorDefinition`。
- 不让 GE core 写 `GridPosition`、`GraphEdge`、`RopeEdgeTag`、`BodyMember` 或 Presentation authority。
- 不把 Behavior VM 改成 GE executor。
- 不把 RopeConstraint 改成 GE lifecycle 的一部分。
- 不实现 runtime mutable handler registry、反射调度、EventBus、隐藏队列或第二套 TickPipeline。

## Decisions

### Decision: GE 表源只配置静态状态包

GE 第一版表源拆成三张基础表：

```text
GameplayEffectDefinition
GameplayEffectGrantedTag
GameplayEffectModifier
```

人话就是：

```text
这个 effect 是谁
持续多久
优先级多少
给哪些 tag
给哪些 modifier
```

表里不放：

```text
当前 target entity
当前 tick
当前距离
当前方向
blocker
winner
rope correction
resolver 结果
plan 结果
```

### Decision: GE Trigger Binding 只配置触发契约，不执行触发

Trigger 表源单独放：

```text
GameplayEffectTriggerBinding
```

它表达：

```text
哪个 GE
哪个 TriggerEventId
触发哪个 BehaviorDefinitionId
Owner / Anchor / Target 怎么绑定
周期 / 延迟 / 冷却 / 每 tick 最大次数等静态参数
```

它不表达运行时查询结果，也不塞具体模块输入。例如移动方向仍是运行时输入，不会从 GE trigger 表里读。

### Decision: GE core 不创建行为，Trigger Adapter 创建 BehaviorStartRequest

GE core 继续只维护：

```text
ActiveGameplayEffect
ActiveGameplayEffectGrantedTag
ActiveGameplayEffectModifier
OwnedGameplayTag
GameplayModifierAggregate
GameplayEffectRuntimeState
```

GE 导致行为发生时，必须经过：

```text
ActiveGameplayEffect / OwnedGameplayTag / GameplayModifierAggregate
-> GE Trigger Adapter collect
-> trigger reduce / dedupe / budget
-> BehaviorStartRequest
-> BehaviorStartRequestSystem
-> Behavior VM
```

这样 GE 只管状态，VM 只管行为流程，具体后果仍由 request / module / plan / commit 管。

### Decision: Trigger Adapter 是聚合点

Trigger Adapter 不允许每看到一个 active effect 就直接 fire。它要先收集候选，再按确定性 key 聚合：

```text
Target
TriggerEventId
BehaviorDefinitionId
Tick
可选 Source / Instigator / ActiveEffectId 策略
```

第一版推荐最小 key：

```text
Target + TriggerEventId + BehaviorDefinitionId + Tick
```

如果以后需要同一个 target 同 tick 被多个来源分别触发，再通过 trigger policy id 扩展，而不是偷偷改 adapter。

### Decision: Trigger Adapter 运行在 GE view 之后、Behavior start 之前

当前系统顺序中 GE 在 `GameplayEffectSystemGroup`，Behavior start 在 `TickServiceSystemGroup` 中的 `BehaviorStartRequestSystem`。Trigger Adapter 应该在 GE apply / lifecycle / view rebuild 之后运行，并在 `BehaviorStartRequestSystem` 前创建 start request。

概念顺序：

```text
ActiveGameplay tick
-> GE apply / lifecycle
-> GE view rebuild
-> GE Trigger Adapter
-> BehaviorStartRequestSystem
-> Behavior Program Runtime
```

如果当前 system group 顺序不足以表达，需要在实现 change 中补明确的 group / update ordering，但不能新增第二套 pipeline。

### Decision: Ropeable 是 GE granted tag 的消费案例

`Ropeable` 的长期表达是：

```text
GameplayEffectDefinition: 可被绳子拉动
GameplayEffectGrantedTag: Ropeable
```

运行时：

```text
Apply GE
-> OwnedGameplayTag(Ropeable)
-> RopeConstraint semantic query 只读 tag
-> RopeConstraint 产生 movement correction contribution
-> Movement Reducer / Plan / Commit
```

`RopeableTag` 只能作为测试或迁移兼容事实，不能成为正式配置源。

### Decision: 枚举只用于稳定流程，业务扩展使用 id

允许使用 enum-like 值：

```text
GameplayModifierOp.Add / Override
ActiveGameplayEffectState.Active / Expired / Removed
TriggerEvent 运行阶段枚举如果只表达固定生命周期点
```

必须使用 id：

```text
GameplayEffectId
GameplayTagId
GameplayModifierChannelId
BehaviorDefinitionId
TriggerEventId
TargetBindingId
TriggerPolicyId
```

原因是这些会随配置和玩法扩展增长，不能写死在 pipeline core。

## Risks / Trade-offs

- 风险：GE Trigger Adapter 变成第二套行为入口。
  - 缓解：只允许它创建标准 `BehaviorStartRequest`，后续全部交给现有 VM 和行为管线。
- 风险：GE 表源变成宽表，新增 tag / modifier / trigger 时空列爆炸。
  - 缓解：用 definition + child list 表，利用 Luban ref / index 校验。
- 风险：trigger 去重 key 太粗或太细。
  - 缓解：第一版使用 `Target + TriggerEventId + BehaviorDefinitionId + Tick`，需要多来源并发触发时另开 policy 扩展。
- 风险：Ropeable 被误解为新能力系统。
  - 缓解：文档和 spec 使用 “GE granted tag / OwnedGameplayTag” 表达，避免新增 ability/capability 术语。

## Open Questions

- 第一版 trigger 是否只支持 `OnActiveTick` 周期触发，还是同时支持 `OnApplied` / `OnExpired` / `OnRemoved`？推荐回答：先做 `OnActiveTick` + `OnApplied`，因为一个覆盖周期效果，一个覆盖进入状态触发。
- Trigger dedupe key 是否使用推荐的 `Target + TriggerEventId + BehaviorDefinitionId + Tick`？推荐回答：是，先不区分多个 active effect 来源，避免同 tag stack 同 tick 重复触发。
- Trigger target binding 第一版是否只支持 `EffectTargetAsOwner` 和 `EffectInstigatorAsOwner`？推荐回答：是，先不做复杂查询和范围选择。
- `RopeableTag` 是否允许继续作为测试兼容组件？推荐回答：允许短期保留，但正式配置和 RWE 数据优先通过 GE granted tag。

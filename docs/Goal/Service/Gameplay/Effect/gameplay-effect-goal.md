# Gameplay Effect 目标

## 目标

Gameplay Effect 是 `Service/Gameplay` 层的持续状态与 modifier 入口，用于表达类似 UE GAS 中 GE 的核心语义：

```text
某个 spec 在某个 tick 被 source / instigator 施加到 target 上
它在目标上持续存在一段 tick
它在存在期间授予 tag、提供 modifier 或表达后续系统可读的状态意图
它到期或被移除后，贡献随之消失
```

GE 不是行为执行器，不是 Move / Push 求解器，不是 Relation Graph 写入器，也不是 Presentation view。

## 分层位置

```text
Service/Gameplay/Effect
```

GE 与 Behavior pipeline 并列位于 Service 层。原因是 GE 不只是基础事实模型；它还负责 apply / remove、duration、granted tag、modifier 聚合和后续 periodic / triggered executor 预留，更接近 UE GAS 中 AbilitySystemComponent 管理的玩法状态。

`ActiveGameplayEffect` 是权威玩法状态，但不是 Domain/Grid/Relation 的基础事实。Behavior / GA-like runtime 可以申请施加 GE，但不拥有 GE 的生命周期事实。

## 与 Behavior pipeline 的关系

Behavior pipeline 负责“做事”：

```text
Behavior Runtime / Request
-> Resolver
-> Claim
-> Consequence / Reducer
-> Plan Arbitration
-> Commit / Result
```

Gameplay Effect 负责“状态存在”：

```text
ApplyRequest
-> ActiveGameplayEffect
-> GrantedTag / Modifier contribution
-> OwnedGameplayTag / ModifierAggregate derived view
-> Expire / Remove
```

Behavior 可以读取 GE 派生视图，但不应按具体 GE spec 写规则。

```text
推荐：Move / Push 读取 State.Rooted tag 或 PushWeight modifier aggregate
避免：Move / Push 判断 spec == HeavyBoxBuff
```

## v0 范围

```text
GameplayEffectSpecId
GameplayTagId
GameplayModifierChannelId
GameplayEffectApplyRequest
ActiveGameplayEffect
GameplayEffectRemoveRequest
Granted tag
Owned tag count view
int modifier
modifier aggregate view
SimulationTick duration
C# static spec provider
```

`DurationTicks = 0` 表示无限持续，直到显式 remove 或实体生命周期结束。

## v0 不做

```text
完整 Attribute 系统
Damage / Heal / Cost / Cooldown
stack / refresh / replace
immunity / dispel query
periodic / triggered executor
GE 自动创建 BehaviorRequest
tag hierarchy / query expression
Relation bridge 自动创建 GraphEdge
编辑器和 Luban 接入
网络同步
```

这些能力需要后续 OpenSpec 单独引入。

## Tag 目标语义

GameplayTag 使用 id 表达，不为每个 tag 创建 ECS component 类型。

```text
State.Rooted
State.Stunned
State.Burning
Relation.Connectable.Left
Movement.Blocked
```

v0 只做精确 id 匹配。层级匹配、tag query、父级包含关系后续再做。

`OwnedGameplayTag` 是派生视图，不是来源事实。来源事实是 active GE。

## Modifier 目标语义

Modifier v0 使用 deterministic int。

```text
Add：同 channel 求和
Override：同 channel 按 priority 选最高
```

Override priority 相同时，用 spec id / active effect id 稳定打破平局，不能依赖 ECS query 顺序。

Modifier aggregate 是派生视图，不是完整 Attribute。Attribute base/current、clamp、damage、cost、cooldown 后续单独设计。

## 生命周期

```text
GameplayEffectApplyRequest + ActiveGameplay
-> 读取 static spec
-> 验证 target 可用
-> 创建 ActiveGameplayEffect
-> 写 StartTick / ExpireTick
-> 标记 tag / modifier view dirty
```

```text
ActiveGameplayEffect
-> GrantedTag / Modifier contribution
-> Rebuild target derived views
```

```text
ExpireTick 到达或 GameplayEffectRemoveRequest
-> ActiveGameplay 授权
-> active effect 标记 expired / removed
-> 派生 tag / modifier view 移除贡献
-> 通过 EntityLifecycle 清理 active effect entity
```

## 与 Relation 的关系

GE 可以为后续 Relation 连接提供状态入口，但 v0 不直接写 Relation。

后续目标：

```text
GE grants Relation.Connectable.Left
Relation bridge 读取 tag / intent
Relation bridge 通过 RelationCrud 创建 GraphEdge + HardEdgeTag
Body lifecycle 派生 Body
```

GE 自身不直接写：

```text
GraphEdge
HardEdgeTag
TreeChild
BodyMember
BodyDirtyTag<TScope>
```

## 与 Move / Push 的关系

Move / Push 可以读取 GE 派生视图影响规则，例如：

```text
State.Rooted -> 阻止移动 contribution
PushWeight modifier -> 影响 push 求解
PushPower modifier -> 影响 push strength
Relation tag -> 后续 Relation bridge 影响 Body
```

但 Move / Push 的空间求解仍属于 Behavior / Movement 业务族，GE 不查格子、不生成 displacement plan、不直接写 `GridPosition`。

## 配置目标

v0 使用 C# static registry：

```text
SpecId
DurationTicks
GrantedTags
Modifiers
Priority
```

后续接 Luban 时，只替换 spec provider，不改变 active effect 和派生视图语义。

## 验收方向

```text
Apply request 只能在 ActiveGameplay tick 创建 ActiveGameplayEffect
无 ActiveGameplay 时 request 等待
finite duration 到 tick 后过期
DurationTicks = 0 不自动过期
remove request 能移除 active effect
granted tag 在 active 时存在，过期后消失
同 tag 多 GE 使用 count
Add modifier 求和
Override modifier deterministic
GE 不直接写 Grid / Tree / Graph / Body / BehaviorRequest / Presentation fact
```

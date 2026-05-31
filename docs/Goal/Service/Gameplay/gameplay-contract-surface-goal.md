# Gameplay Contract Surface 目标

## 目标

Gameplay Contract Surface 是 `Service/Gameplay` 下的公开语义契约层，用来把玩法代码面对的入口从 ECS 细节中收口出来。

它提供薄入口：

```text
GE apply / remove command helper
Gameplay tag / modifier semantic query
Movement / Rope / Relation capability query 的共同读取边界
Concrete marker catalog owner 规则
```

它不新增运行时管线、不拥有 tick、不缓存跨 tick 状态、不写权威事实。

## 分层位置

```text
Service/Gameplay/Contract
```

Contract Surface 属于 Service/Gameplay，因为它只定义玩法服务层的公开读写入口。它不替代 GE lifecycle、Relation Protocol、Movement module、Behavior pipeline 或 Presentation。

## 概念分类

```text
公开语义契约：GameplayEffectCommands、GameplaySemanticQuery、MovementCapabilityQuery、RopeConstraintCapabilityQuery、Relation adapter marker catalog。
派生视图：OwnedGameplayTag、GameplayModifierAggregate。
兼容事实：PushableTag、RopeableTag、GameplayPort* alias。
权威事实：ActiveGameplayEffect、GridPosition、GraphEdge、BodySourceTag<TScope>、BodyMember、BehaviorResult。
```

公开语义契约可以读取派生视图和短期兼容事实，但不能把它们提升为权威事实。

## 边界

Contract Surface 可以创建：

```text
GameplayEffectApplyRequest
GameplayEffectRemoveRequest
```

Contract Surface 可以只读：

```text
OwnedGameplayTag
GameplayModifierAggregate
```

Contract Surface 不能写：

```text
ActiveGameplayEffect
GridPosition
GraphEdge
BodySourceTag<TScope>
BodyMember
BehaviorRequest
Presentation state
```

## 验收方向

```text
玩法入口能通过薄 helper / query 表达。
新玩法模块不直接扫描 GE internal buffer。
legacy ECS tag 只在 approved query 内兼容读取。
Concrete marker catalog 靠近消费方，不放入 GE core。
EditMode 测试证明公开入口只创建 request / 只读 view / 不写权威事实。
```

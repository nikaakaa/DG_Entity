# Gameplay Contract Surface 路径

## 目的

Gameplay Contract Surface 是 Service/Gameplay 下的薄公开语义入口，用来隔离玩法代码和底层 ECS / GE 派生事实。

它解决：

```text
玩法申请 GE -> 只创建 GameplayEffectApplyRequest / GameplayEffectRemoveRequest
玩法读取 GE 派生状态 -> 通过 GameplaySemanticQuery 精确读取 tag / modifier view
Movement / Rope / Relation 语义 -> 通过 approved capability query / adapter 读取
legacy ECS tag -> 只在兼容 query 内读取
```

它不解决 Attribute、Damage、Heal、Cost、Cooldown、GameplayCue，也不新增 EventBus、AbilitySystemComponent、TickPipeline stage、长期缓存或权威事实。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Contract/GameplayEffectCommands.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Contract/GameplaySemanticQuery.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/MovementCapabilityQuery.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/RopeConstraint/Semantics/RopeConstraintCapabilityQuery.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/HealthBody/Systems/GameplayHealthBodyRelationAdapterSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayContractSurfaceTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Contract Surface 运行时代码和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Contract Surface 位于 `Service/Gameplay/Contract`，不放入 GE lifecycle、Domain Relation 或 concrete Movement module。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Contract Surface 只映射到 Request、State View、Adapter / Bridge 和 Rule Module 输入，不新增 pipeline stage。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：`GameplayEffectCommands` 只创建 GE request，`GameplaySemanticQuery` 只读 GE 派生视图。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：tag semantic query 复用精确 `OwnedGameplayTag` 查询规则。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement capability query 通过 Contract Surface 读取 GE-derived marker，并把 `PushableTag` 保留为兼容入口。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：Rope capability query 通过 Contract Surface 读取 `Ropeable` marker，并把 `RopeableTag` 保留为兼容入口。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：GE 路径依赖 Contract Surface 说明对外 apply / remove 入口只创建 request。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：Gameplay Tag 路径依赖 Contract Surface 说明共享 tag abstraction 与公开语义 query 的区别。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\health-body-relation-adapter-path.md：HealthBody adapter 通过 `GameplaySemanticQuery` 读取 `BodySource.Health`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement capability query 通过 `GameplaySemanticQuery` 读取 `Movement.Pushable` 与 `Movement.TranslationLocked`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：RopeConstraint capability query 通过 `GameplaySemanticQuery` 读取 `Ropeable`。

## 当前公开入口

```text
GameplayEffectCommands.Apply(specId, target, source, instigator)
-> GameplayEffectApplyRequest

GameplayEffectCommands.Remove(activeEffect)
-> GameplayEffectRemoveRequest

GameplaySemanticQuery.HasTag(target, tag)
-> exact OwnedGameplayTag count > 0

GameplaySemanticQuery.TryGetModifier(target, channel, out aggregate)
-> exact GameplayModifierAggregate channel
```

这些入口不运行系统，不推进 tick，不创建 `ActiveGameplayEffect`，不重建派生视图。

## 兼容入口

```text
PushableTag
RopeableTag
GameplayPortTagIds / GameplayPortEffectSpecIds
```

这些只作为迁移兼容入口存在。`PortEffectSpecRegistration` 等 C# registration helper 已归入 Relation adapter 的 `Migration` 目录，不是 Contract Surface 的常规公开入口。新玩法不应直接读取兼容别名；读取必须收在 `MovementCapabilityQuery`、`RopeConstraintCapabilityQuery` 或对应 Relation adapter 内部。

## 设计边界

Contract Surface 可以写：

```text
GameplayEffectApplyRequest
GameplayEffectRemoveRequest
```

Contract Surface 可以读：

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
BehaviorResult
Presentation state
```

## 测试清单

```text
GameplayContractSurfaceTests
GameplayEffectCommands_CreateRequestsOnly
GameplaySemanticQuery_ReadsTagAndModifierViewsOnly
MovementQuery_IsolatesPushableCompatibilityAndGameplayMarker
RopeQuery_IsolatesRopeableCompatibilityAndGameplayMarker
ContractSurface_DoesNotWriteAuthorityFacts
```

## 手动端到端验证

```text
1. 通过 Runtime World Editor 或测试入口对 target 施加一个授予 gameplay marker 的 GE。
2. 推进 ActiveGameplay tick，确认 GE lifecycle 生成 ActiveGameplayEffect 和 OwnedGameplayTag / GameplayModifierAggregate。
3. 通过对应 capability query 或 adapter 验证玩法语义生效，而不是直接读取 GE internals。
4. 移除 GE 后推进 ActiveGameplay tick，确认派生 view 消失，query 返回 false。
5. 全程确认 Contract Surface 没有写 GridPosition、GraphEdge、BodyMember、BehaviorRequest 或 Presentation state。
```

# Gameplay Effect 路径

## 目的

Gameplay Effect v0 是 `Service/Gameplay/Effect` 下的权威玩法状态路径，用于表达目标身上的持续效果、granted tag 和简单 modifier。

它解决：

```text
GameplayEffectApplyRequest
-> ActiveGameplay 授权 tick
-> ActiveGameplayEffect
-> target owned tag count / modifier aggregate 派生视图
-> ExpireTick 或 GameplayEffectRemoveRequest
-> EntityLifecycle 清理 active effect entity
```

GE 不属于 Behavior Runtime 私有状态，不自动创建 `BehaviorRequest`，不写 Grid / Tree / Graph / Body / Presentation 权威事实。GE 触发行为时只能通过 `GameplayEffectTriggerAdapterSystem` 聚合后创建标准 `BehaviorStartRequest`，后续仍交给 Behavior VM 和行为管线。

在 Gameplay Pipeline Contract 中，GE 当前落在 `State Update` 与 `Gameplay State / State View`：`ActiveGameplayEffect` 是来源状态，`OwnedGameplayTag` 与 `GameplayModifierAggregate` 是派生只读视图。后续 adapter 只能把这些视图翻译成已批准 gate input、typed contribution input、Relation Protocol command 或 Presentation cue input，不能直接写其他权威事实。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/RuntimeData/GameplayEffectRuntimeData.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Spec/GameplayEffectSpecProvider.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Spec/GameplayEffectGeneratedSpecProvider.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/StaticConfig/Generated/GameplayEffectGeneratedStaticCatalog.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Migration/GameplayEffectStaticSpecRegistry.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Trigger/GameplayEffectTriggerData.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Trigger/Systems/GameplayEffectTriggerAdapterSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Systems/Core/GameplayEffectApplySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Systems/Core/GameplayEffectLifecycleSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Systems/Core/GameplayEffectViewRebuildSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Debug/GameplayEffectMenuCatalog.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Debug/GameplayEffectDiagnostics.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Systems/GameplaySystemGroups.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Systems/GameplayRelationUpdateSystemGroup.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Tag/GameplayTagComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Tag/GameplayTagViewQuery.cs
Config/Luban/Defines/gameplay_effect_static_config.xml
Config/Luban/Datas/GameplayEffectDefinition.xlsx
Config/Luban/Datas/GameplayEffectGrantedTag.xlsx
Config/Luban/Datas/GameplayEffectModifier.xlsx
Config/Luban/Datas/GameplayEffectTriggerBinding.xlsx
Config/Luban/Generated/Data/gameplay_effect_definitions.json
Config/Luban/Generated/Data/gameplay_effect_granted_tags.json
Tool/GameplayEffectStaticConfig/generate_gameplay_effect_static_catalog.py
Tool/GameplayEffectStaticConfig/write_gameplay_effect_static_config_tables.py
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayEffectTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayEffectStructureTests.cs
```

## 当前文件夹编排

```text
Effect/RuntimeData
-> GE core runtime data：apply/remove request、ActiveGameplayEffect、runtime state、dirty tag、active contribution buffer、derived modifier view。

Effect/Spec
-> runtime spec model 和 provider。`GameplayEffectSpecProvider` 先读 generated provider，再回退到 Migration registry。

Effect/StaticConfig/Generated
-> 生产 generated catalog。Ropeable、BodySource.Rigid、Port.*、BodySource.Health 等当前生产 GE spec 都来自 GE Excel / Luban / Python 生成链路。

Effect/Migration
-> EditMode 测试和旧兼容使用的 C# registry，不作为生产配置源。

Effect/Systems/Core
-> GE core lifecycle：apply、duration/remove、derived view rebuild。

Effect/Trigger
-> trigger ids / binding / emission 和 GE-to-BehaviorStart adapter 聚合点。

Effect/Debug
-> Runtime World Editor 菜单和诊断 helper，只创建 request 或记录日志，不提供生产 spec。

Service/Gameplay/Systems
-> GameplayEffectSystemGroup 与 GameplayRelationUpdateSystemGroup，表达 State Update 和 Relation Update 的阶段顺序。
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Gameplay Effect 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Gameplay Effect 当前代码路径遵守 AOT 四层目录布局，并位于 `Service/Gameplay/Effect`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Apply / expire / remove / view rebuild 只在 TickPipelineEvent.Flags 包含 ActiveGameplay 时处理，duration 使用 SimulationTick。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：GE 通过 EntityLifecycle.CanUse 判断 target / active effect 可用性，并用 EntityLifecycle.TryRequestDestroy 清理 expired / removed active effect entity。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：GE 作为 Gameplay State / State View，遵守 State Update、Adapter / Bridge 和 authority ownership 边界。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-contract-surface-path.md：GE 对外 apply / remove 入口和派生视图读取需要通过 Contract Surface 说明公开读写边界。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：GE view rebuild 写入共享 `OwnedGameplayTag` 派生视图，并通过 `GameplayTagViewQuery` 提供只读精确查询。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 依赖 GE 作为当前 Gameplay State / State View 落地路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Runtime 只把 GE 视为并列 Service/Gameplay 权威状态；后续 Behavior 可以申请 apply request 或读取派生视图，但不拥有 active effect 生命周期。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement 后续如需 Rooted / PushWeight 等 GE 派生参数，只能读取 GE 派生视图或经过批准的 typed producer，不复用 Movement Reducer 作为 GE aggregator。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：RopeConstraint 可通过只读 capability query 读取 `Ropeable` 或 movement lock 这类 GE 派生 tag view；GE 不遍历 rope graph、不计算距离约束、不写 movement contribution。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 当前不消费 GE；后续 MovementPermission / PushWeight 只能读取 GE 派生视图，不建立第二套 movement path。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 的 GE 调试入口只创建 GameplayEffectApplyRequest，layout 通过 `ActiveGameplayEffect` 反查 target 当前 active 的 `SpecId` 列表重建 `ActiveSpecIds`，不再把 `OwnedGameplayTag` 作为 layout 真相；inspection 仍只读 `OwnedGameplayTag` 做 port 标签展示。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Gameplay RigidBody relation adapter 只读 `OwnedGameplayTag` 派生视图，并通过 `GameplayTagViewQuery` 做精确 tag 查询后提交 Relation Protocol input。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\health-body-relation-adapter-path.md：Gameplay HealthBody relation adapter 只读 `OwnedGameplayTag` 派生视图，并通过 `GameplayTagViewQuery` 做精确 tag 查询后提交 HealthBody grant input。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-contract-surface-path.md：Contract Surface 依赖 GE apply/remove request 与 GE 派生视图的公开读写边界。

## 当前组件

```text
GameplayEffectSpecId
GameplayTagId
GameplayModifierChannelId
GameplayModifierOp
GameplayEffectApplyRequest
ActiveGameplayEffect
ActiveGameplayEffectState
GameplayEffectRemoveRequest
GameplayEffectRuntimeState
GameplayEffectViewDirty
GameplayEffectTriggerBindingId
GameplayEffectTriggerEventId
GameplayEffectTriggerPolicyId
GameplayEffectEntityBindingId
GameplayEffectTriggerBinding
GameplayEffectTriggerEmission
ActiveGameplayEffectGrantedTag
ActiveGameplayEffectModifier
OwnedGameplayTag
GameplayModifierAggregate
GameplayEffectSpec
GameplayEffectModifierSpec
GameplayEffectStaticSpecRegistry
GameplayEffectSpecProvider
GameplayEffectGeneratedSpecProvider
GameplayTagViewQuery
```

## 当前系统

```text
GameplayEffectSystemGroup
GameplayEffectApplySystem
GameplayEffectLifecycleSystem
GameplayEffectViewRebuildSystem
GameplayEffectTriggerAdapterSystem
```

`GameplayEffectSystemGroup` 挂在 `TickServiceSystemGroup`，早于 Behavior request gate。`GameplayEffectTriggerAdapterSystem` 挂在 `TickServiceSystemGroup`，明确 `UpdateAfter(GameplayEffectSystemGroup)` 且 `UpdateBefore(BehaviorStartRequestSystem)`，是 GE state / view 到 Behavior start 的唯一聚合点。

## 当前流程

Apply：

```text
GameplayEffectApplyRequest
-> ActiveGameplay tick
-> GameplayEffectSpecProvider 读取 generated catalog，测试 / 迁移 spec 才回退到 static registry
-> EntityLifecycle.CanUse 校验 target
-> 创建 ActiveGameplayEffect
-> 复制 spec granted tags 到 ActiveGameplayEffectGrantedTag
-> 复制 spec modifiers 到 ActiveGameplayEffectModifier
-> 写 StartTick / ExpireTick / ActiveEffectId
-> 标记 target GameplayEffectViewDirty
-> 销毁 apply request entity
```

无 `ActiveGameplay` flag 时，apply request 保留。missing spec 或 unavailable target 会在 ActiveGameplay 授权 tick 中 deterministic 消费，但不创建 active effect 或派生视图。

GE 诊断日志默认关闭，`GameplayEffectApplySystem` 不在普通 tick 或每个 apply request 上写 Console；需要排查 Runtime World Editor 的 GE 调试入口时，才显式启用 `GameplayEffectDiagnostics.Enabled`。

Duration：

```text
DurationTicks > 0 -> ExpireTick = StartTick + DurationTicks
DurationTicks = 0 -> ExpireTick = 0，表示无限持续
SimulationTick >= ExpireTick -> active effect State = Expired
```

Remove：

```text
GameplayEffectRemoveRequest(ActiveEffect)
-> ActiveGameplay tick
-> active effect State = Removed
-> 标记 target dirty
-> EntityLifecycle.TryRequestDestroy(active effect, "GameplayEffect")
-> 销毁 remove request entity
```

View rebuild：

```text
GameplayEffectViewDirty target
-> 扫描 ActiveGameplayEffect(State = Active, Target = target)
-> 聚合 ActiveGameplayEffectGrantedTag 到 OwnedGameplayTag(Tag, Count)
-> 聚合 ActiveGameplayEffectModifier 到 GameplayModifierAggregate
-> 移除 GameplayEffectViewDirty
```

Trigger Adapter：

```text
ActiveGameplayEffect + generated trigger binding
-> 收集 OnApplied / OnActiveTick 候选
-> 按 Target + TriggerEventId + BehaviorDefinitionId + Tick 去重
-> 按 binding budget 限制创建数量
-> 创建标准 BehaviorStartRequest
-> BehaviorStartRequestSystem / Behavior VM 继续执行
```

Tag v0 只做精确 id 聚合，不做层级查询。`GameplayTagViewQuery` 是当前只读查询 helper，只判断目标是否拥有精确 tag 且 count > 0，不做父级 / 前缀匹配。

Modifier v0 规则：

```text
Add -> 同 channel int 求和
Override -> priority 高者胜
priority 相同 -> spec id 小者胜
spec id 相同 -> active effect id 小者胜
```

## 设计边界

GE v0 可以写：

```text
ActiveGameplayEffect
ActiveGameplayEffectGrantedTag
ActiveGameplayEffectModifier
OwnedGameplayTag
GameplayModifierAggregate
GameplayEffectRuntimeState
GameplayEffectViewDirty
GameplayEffectTriggerEmission
DestroyRequest(active effect only, through EntityLifecycle.TryRequestDestroy)
```

GE v0 可以读：

```text
SimulationTick
TickPipelineEvent
GameplayEffectApplyRequest
GameplayEffectRemoveRequest
GameplayEffectSpecProvider / generated static catalog
PendingDestroy / EntityLifecycle.CanUse
```

GE v0 不能写：

```text
GridPosition
TreeChild
GraphEdge
BodyMember
BodySourceTag<TScope>
BodyDirtyTag<TScope>
BehaviorRequest
BehaviorResult
BehaviorRuntime state
TransientEventTag / transient event entity
Presentation cue / view
```

`OwnedGameplayTag` 和 `GameplayModifierAggregate` 是派生视图，不是来源事实。来源事实是 `ActiveGameplayEffect` 加静态 spec provider 中的 spec 数据。

`GameplayEffectGeneratedStaticCatalog` 是正式配置源，来自 Excel / Luban / Python 生成链路。`GameplayEffectStaticSpecRegistry` 只保留为测试 / 迁移支持，不再是生产配置路径。当前 Ropeable、`BodySource.Rigid`、`Port.*`、`BodySource.Health` 均已进入 generated catalog；Runtime World Editor 菜单只创建 `GameplayEffectApplyRequest`，不再先调用 C# registration。

`GameplayEffectTriggerAdapterSystem` 可以创建 `BehaviorStartRequest`，但不能创建 `BehaviorRequest`、不能执行 VM step、不能写 GE source authority，也不能写 Grid / Graph / Body / Presentation 权威事实。

## 当前问题

```text
GE provider 已接入 Excel / Luban generated catalog；C# registry 只作为测试 / 迁移兼容入口保留。
active effect 清理当前只发 DestroyRequest，真实销毁仍等待 Cleanup 授权 tick。
view rebuild 当前按 dirty target 全量扫描 active effects，尚未做增量索引。
OwnedGameplayTag / GameplayModifierAggregate 目前由 Gameplay RigidBody / HealthBody relation adapter 消费 body source 与 port tag；Movement 通过 MovementCapabilityQuery 读取 `Movement.Pushable` 与 `Movement.TranslationLocked`。RopeConstraint 通过 RopeConstraintCapabilityQuery 读取 `Ropeable` 兼容 tag / GE tag view 与 movement translation lock，但 rope 求解仍属于 Behavior / Movement module。Presentation 仍只做只读 inspection。
没有 stack / refresh / replace / immunity / dispel query。
没有 Attribute base/current、damage、heal、cost、cooldown。
Trigger Adapter 第一版只支持 GE state/view 到 `BehaviorStartRequest`，不支持直接 damage、heal、relation write 或 Presentation cue。
```

## 下一步

```text
1. 后续删除 migration registry 或旧别名前，先确认 Runtime World Editor layout、EditMode 测试和 archived change 的兼容需求。
2. 后续 Behavior / Movement 读取 Rooted / PushWeight 时，只读 OwnedGameplayTag / GameplayModifierAggregate，不按 concrete spec id 写规则。
3. 后续新增 Relation adapter 读取 GE tag / intent 后，必须沿用 Gameplay Relation adapter 的边界：只读派生视图，并通过 Relation Protocol request 或 BodySource grant input 改变 Relation。
4. 如需 stack / refresh / replace、Attribute、damage、cooldown 或 Presentation cue，单独 OpenSpec。
```

## 测试清单

```text
GameplayEffectApply_WaitsWithoutActiveGameplay
GameplayEffectApply_CreatesActiveEffect
GameplayEffectApply_MissingSpecConsumesWithoutActiveEffect
GameplayEffectApply_UnavailableTargetConsumesWithoutActiveEffect
GameplayEffectDuration_ExpiresAtSimulationTick
GameplayEffectDuration_ZeroIsInfinite
GameplayEffectTagView_CountsSharedGrantedTags
GameplayEffectTagView_RemovingOneEffectKeepsRemainingContribution
GameplayEffectTagView_ExactTagDoesNotMatchParentId
GameplayEffectModifierView_SumsAddModifiers
GameplayEffectModifierView_SelectsHighestPriorityOverride
GameplayEffectModifierView_TieBreaksBySpecThenActiveEffectId
GameplayEffectRemove_RemovesActiveEffectAndUpdatesViews
GameplayEffectLifecycle_DoesNotWriteGridTreeGraphBodyOrBehaviorRequest
GeneratedGameplayEffectProvider_ResolvesRopeableSpec
GeneratedGameplayEffectProvider_ResolvesRelationMarkerSpecs
GeneratedRopeableGameplayEffectApply_GrantsOwnedTag
GeneratedRopeableGameplayEffectRemove_RemovesOwnedTagView
GeneratedRopeableGameplayEffectApply_DoesNotWriteGraphOrMovementFacts
GameplayEffectCore_DoesNotCreateBehaviorStartRequest
GameplayEffectTriggerAdapter_CreatesStandardBehaviorStartRequest
GameplayEffectTriggerAdapter_DedupesDuplicateActiveEffectsSameTick
PortGameplayEffectApply_GrantsOwnedPortTag
PortGameplayEffectApply_DoesNotCreateRelationBodyOrBehaviorFacts
PortGameplayEffectApply_WaitsWithoutActiveGameplay
GameplayTagViewQuery_ExactTagDoesNotMatchParentLikeTag
GameplayEffectStructureTests
```

## 手动端到端验证

```text
1. 在测试 world 或临时调试入口注册一个 GameplayEffectSpec，包含 DurationTicks、一个 tag 和一个 modifier。
2. 创建 target entity。
3. 创建 GameplayEffectApplyRequest(SpecId, Source, Instigator, Target)。
4. 推进一次包含 ActiveGameplay 的 tick。
5. 确认 active effect entity 存在，ActiveGameplayEffect.Target 指向 target，StartTick 等于当前 SimulationTick。
6. 确认 target 上有 OwnedGameplayTag，count 为 1。
7. 确认 target 上有 GameplayModifierAggregate，Add / Override 结果符合 spec。
8. 再应用一个授予同 tag 的 effect，确认 tag count 变为 2。
9. 推进到 finite duration 的 ExpireTick 或创建 GameplayEffectRemoveRequest。
10. 推进 ActiveGameplay tick，确认对应 active effect 状态变为 Expired / Removed，并创建 DestroyRequest。
11. 确认 target 上 tag count 和 modifier aggregate 只移除该 active effect 的贡献。
12. 推进 Cleanup tick，确认 active effect entity 通过 DeferredDestroySystem 进入 PendingDestroy / 后续销毁。
13. 全程确认没有写 GridPosition / TreeChild / GraphEdge / BodyMember / BehaviorRequest / Presentation view。
```

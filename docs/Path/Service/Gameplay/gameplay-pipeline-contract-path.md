# Gameplay Pipeline Contract 路径

## 目的

Gameplay Pipeline Contract 记录当前项目中 Gameplay State、Behavior pipeline、Relation Protocol、Movement Reducer、Commit 和 Presentation 的合法链路。它只定义阶段契约，不实现具体玩法闭环。

它解决：

```text
后续 GAS-like 概念接入时先归入统一阶段
明确 state / request / gate / adapter / rule / plan / commit / result / presentation 的读写边界
防止 GE、Behavior、Relation、Presentation 通过旁路写入权威事实
```

它不解决：

```text
Rooted blocks Move
Cooldown / Cost / Damage / Heal
Attribute base/current
Granted Ability runtime
Periodic / triggered GE executor
GameplayCue bridge
```

这些能力需要后续 OpenSpec 单独引入。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/RuntimeData/GameplayEffectRuntimeData.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Spec/GameplayEffectSpecProvider.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Spec/GameplayEffectGeneratedSpecProvider.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/StaticConfig/Generated/GameplayEffectGeneratedStaticCatalog.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Systems/Core/GameplayEffectApplySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Systems/Core/GameplayEffectLifecycleSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Systems/Core/GameplayEffectViewRebuildSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Trigger/Systems/GameplayEffectTriggerAdapterSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Systems/GameplaySystemGroups.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Systems/GameplayRelationUpdateSystemGroup.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Systems/BehaviorServiceSystemGroups.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/Systems/BehaviorProgramRuntimeAdvanceSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Core/Systems/BehaviorRequestReadyTickGateSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Declaration/BehaviorPropagationResolverSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Claim/Systems/BehaviorClaimArbitrationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Systems/BehaviorMovementContributionReducerSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementSolveSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementPlanBuildSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/Systems/BehaviorPlanArbitrationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Commit/Systems/BehaviorGridPositionCommitSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/Systems/BehaviorRequestResultLifecycleSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Components/RelationCrud.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization/Systems/PresentationMaterializationSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayPipelineContractTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Gameplay Pipeline Contract 的 EditMode contract tests 需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：统一阶段契约遵守 AOT 四层目录布局，并约束 Service/Gameplay、Service/Behavior、Domain/Relation 和 Presentation 的连接方式。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：所有 request、state update、behavior、commit 和 presentation read 都必须通过已授权 TickPipeline 阶段执行。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：所有 target / active effect / presentation source 可用性判断和销毁请求必须通过 EntityLifecycle / DeferredDestroy 边界。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：future cue 或 bridge 只能复用已批准 transient event / cue 输入，不新增 EventBus。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：GE 是 Gameplay State / State View 的当前落地路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：Owned tag 是 Gameplay State View，只能被 approved adapter / query 读取。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：RigidBody relation adapter 是 GE rigid body intent 到 Relation Protocol input 的当前 adapter。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\health-body-relation-adapter-path.md：HealthBody relation adapter 是 GE health body intent 到 Relation Protocol input 的当前 adapter。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Runtime / Request / Gate / Resolve / Result 是当前行为链路落地路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Behavior Consequence Plan 是 Rule Producer / Plan 的当前落地路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Reducer 是 Rule Module 内的 typed movement reducer，不是独立 Motion 层或 GE aggregator。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit 是当前 GridPosition authority commit 落地路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation adapter 后续只能通过 Relation Protocol command 接入 Relation 写请求。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Presentation Read 只能消费 view / cue 并维护 presentation-only display state。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Gameplay Effect 依赖本契约确认 GE 是 Gameplay State / State View，不是 Behavior 入口、Relation writer 或 Presentation view。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-contract-surface-path.md：Contract Surface 依赖本契约确认公开入口只映射到 Request、State View、Adapter / Bridge 和 Rule Module 输入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Runtime 依赖本契约确认 request / gate / resolve / result 阶段，以及 GE / adapter 不属于 runtime 私有事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Behavior Consequence Plan 依赖本契约确认 Rule Producer / Plan / Arbitration 只能写 plan、effect、conflict key、terminal 和 Trace，不写权威事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Reducer 依赖本契约确认自己是 Rule Module，不是独立 Motion 层或通用 GE / Attribute / Tag aggregator。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit 依赖本契约确认 Commit 是唯一写入对应权威事实的阶段，当前只写 GridPosition。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 依赖本契约确认 future GE / Behavior relation adapter 只能提交协议 request，不直接写 Relation 底层事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：Gameplay Tag 路径依赖本契约确认 Owned tag 是只读派生视图，不是 authority source。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Gameplay RigidBody relation adapter 依赖本契约确认 adapter 只能把 GE view 翻译为 Relation Protocol input，不直接写 Relation 权威事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\health-body-relation-adapter-path.md：Gameplay HealthBody relation adapter 依赖本契约确认 adapter 只能把 GE view 翻译为 Relation Protocol input，不直接写 Relation 权威事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Presentation Layer 依赖本契约确认 Presentation Read 只消费 view / cue，不写 Domain / Gameplay authority。

## 阶段映射

```text
Input / Runtime -> BehaviorProgramRuntimeAdvanceSystem、玩家 / AI / debug 后续入口
Request -> BehaviorRequest、GameplayEffectApplyRequest、GameplayEffectRemoveRequest、RelationCrud command request
Gate -> BehaviorRequestReadyTickGateSystem、BehaviorRequestTagGateSystem、future cooldown / cost / immunity gate
Resolve -> BehaviorPropagationResolverSystem 与 concrete resolver strategy systems
Rule Producer / Rule Module -> Behavior consequence modules、Movement contribution producer / reducer / solve
Plan -> BehaviorConsequencePlan、BehaviorGridDisplacementEffect、BehaviorPlanConflictKey
Arbitration -> BehaviorClaimArbitrationSystem、BehaviorPlanArbitrationSystem
Commit -> BehaviorGridPositionCommitSystem 与 future typed commit
Result -> BehaviorRequestResultLifecycleSystem、BehaviorResultResolveSystem
State Update -> GameplayEffectApplySystem、GameplayEffectLifecycleSystem、GameplayEffectViewRebuildSystem
Adapter / Bridge -> GameplayEffectTriggerAdapterSystem、GameplayRigidBodyRelationAdapterSystem、GameplayHealthBodyRelationAdapterSystem、MovementCapabilityQuery
Relation Update -> BodySource grant request / release / resolution、Relation Protocol command systems、Graph lifecycle、Body lifecycle
Presentation Read -> BehaviorPresentationNodeEmissionSystem、PresentationMaterializationSystem
```

DOTS / Burst-friendly hot path 改造只允许在既有 stage 内部拆 collect / decide / apply：

```text
GridSpatialIndexBuildSystem 仍属于 TickPipeline 授权的 GridSpatialIndex rebuild 路径
BehaviorMovementContributionReducerSystem 仍属于 BehaviorConsequenceReduceSystemGroup
BehaviorMovementSolveSystem 仍属于 BehaviorConsequenceRuleSystemGroup
BehaviorMovementPlanBuildSystem 仍属于 BehaviorConsequencePlanBuildSystemGroup
RigidTargetScopedBodyResolverSystem / HealthTargetScopedBodyResolverSystem 仍属于 BehaviorResolverStrategySystemGroup
GameplayRigidBodyRelationAdapterSystem 仍属于 GameplayRelationUpdateSystemGroup
GraphIncidentIndexBuildSystem 仍属于 GameplayRelationUpdateSystemGroup
```

decider / job 只消费 collect 阶段采样出的 unmanaged input；ECS buffer / component / terminal / Trace / RelationCrud request 写入仍停留在原 system 的 apply 阶段。本改造不新增 Gameplay pipeline stage、Motion layer、EventBus、singleton authority snapshot、跨帧 job queue 或 alternate Commit path。

## 允许链路

```text
GE tag / modifier view -> approved request gate input
GE modifier view -> approved typed movement parameter 或 contribution producer input
Behavior result / rule outcome -> approved GameplayEffectApplyRequest
GE state / view -> GameplayEffectTriggerAdapterSystem -> BehaviorStartRequest
GE relation tag / intent -> approved Relation Protocol command
State / result cue -> Presentation cue adapter
Movement final outcome -> BehaviorConsequencePlan -> Plan Arbitration -> Commit
Commit terminal -> request-result lifecycle -> BehaviorResult
Presentation view / cue -> Presentation materialization
Behavior config source -> BehaviorDefinition / BehaviorStep / BehaviorResultTransition runtime data
```

## 禁止链路

```text
GE 自动创建 BehaviorRequest
GE core 自动创建 BehaviorStartRequest
GE Trigger Adapter 直接创建 BehaviorRequest
GE 直接写 GridPosition / TreeChild / GraphEdge / BodyMember / Presentation view
Adapter / bridge 直接写 ActiveGameplayEffect 或任何 Domain authority fact
Gate / Resolver / Claim / Rule Producer / Plan Arbitration 直接写 GridPosition
Movement Reducer 读取 concrete GE spec id 或承担 GE / Attribute / Tag aggregator
Behavior config source 直接写权威事实、直接创建 final plan 或绕过 declaration / reducer / Plan Arbitration / Commit
Relation adapter 直接写 GraphEdge / TreeChild / BodyMember / dirty tag
Presentation 写 Domain / Behavior / GE / Attribute / Relation / Destroy authority
任何模块绕过 TickPipeline 消费 request
任何模块绕过 EntityLifecycle 销毁 entity
```

## 当前问题

```text
本 contract 目前只记录链路语义，不实现任何具体 gameplay loop。
GE v0 的 tag / modifier view 当前尚未被 Behavior / Movement / Relation / Presentation 正式消费。
Attribute、Damage、Heal、Cost、Cooldown、GrantedAbility 和 GameplayCue bridge 尚未落地。
GE Trigger Adapter 当前只桥接到标准 BehaviorStartRequest，不执行行为、不写请求结果、不写权威事实。
当前只用 contract tests 和现有模块测试证明不越权，后续每个具体接入仍需要自己的 OpenSpec 与 EditMode 测试。
```

## 下一步

```text
1. 后续 Rooted / MovementPermission 接入时，先设计 GE view -> gate 或 movement typed producer 的读取边界。
2. 后续 Attribute / Damage / Cost / Cooldown 必须新增 Attribute authority / commit 或明确落在 GE + Gate，不能复用 Movement Reducer。
3. 后续新增 Relation bridge 必须通过 RelationCrud / Relation Protocol request 接入，不直接写 Relation 权威事实。
4. 后续 GameplayCue bridge 必须落到 Presentation cue adapter，不新增权威事件分发路径。
```

## 测试清单

```text
GameplayPipelineContractTests
GameplayStateUpdateDoesNotCreateBehaviorOrAuthorityFacts
GeneratedGameplayEffectCodeStaysOutsideBehaviorPipelineFolders
BehaviorPreCommitStagesDoNotWriteAuthorityFactsOrResults
PresentationReadConsumesViewsWithoutDomainGameplayOrDestroyAuthority
GameplayEffectLifecycle_DoesNotWriteGridTreeGraphBodyOrBehaviorRequest
BehaviorPropagationResolver_DoesNotWriteWorldFactsDirectly
BehaviorClaimCandidate_DoesNotWriteWorldFactsDirectly
BehaviorClaimArbitration_DoesNotWriteWorldFactsDirectly
BehaviorConsequencePlan_ResolveAndArbitrationDoNotWriteAuthorityFacts
BehaviorCommit_DoesNotWriteUnrelatedAuthorityFacts
PresentationCue_DisplacementCueDoesNotWriteDomainFacts
PresentationMaterialization_DoesNotReadTreeGraphOrBodyDirectly
GridSpatialIndexBuildJob_MatchesBuilderOutput
MovementReductionDecider_ReducesSameDirectionAndSelectsRepresentative
MovementSolveDecider_UsesSampledBlockerSemantics
BehaviorMovementPlanDraftBuilder_CreatesEffectsAndSourcesWithoutWritingEcs
```

## 手动端到端验证

```text
1. 阅读本 Path 的阶段映射，确认现有 GE、Behavior、Movement、Commit、Relation、Presentation 都能归入一个阶段。
2. 阅读允许链路，确认 future GAS-like 概念只通过 request、gate input、typed contribution、plan、commit 或 presentation cue 接入。
3. 阅读禁止链路，确认没有 GE、Behavior、Relation、Presentation 的旁路写入。
4. 在 Unity Test Runner 运行 EditMode 测试 `GameplayPipelineContractTests`。
5. 同时运行 `GameplayEffectTests`、`BehaviorServiceModularContractTests`、`BehaviorConsequencePlanTests`、`BehaviorCommitTests`、`PresentationSystemTests`。
6. 运行 `openspec validate define-gameplay-pipeline-contract --strict --no-interactive`。
7. 运行 Path link checker，确认 Path 双向依赖没有断链。
```

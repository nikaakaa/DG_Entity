# Behavior Consequence Plan 路径

## 目的

Behavior Consequence / Plan 是 Service / Behavior 链路中位于 resolver / optional claim 和 commit 之间的规则求解、最终计划承载、计划来源关联与计划仲裁边界。

当前职责收敛为：

```text
BehaviorRequest + BehaviorResolveResult(Succeeded)
-> Consequence Resolve / typed reducer / concrete rule
-> final BehaviorConsequencePlan + effect + conflict key
-> Plan Arbitration
-> accepted plan
-> Commit
```

Consequence 可以包含 Movement、后续 GE / Attribute / Tag / Destroy / Relation 等业务族，但通用 Plan 只保存最终计划、effect 和 conflict key。Movement 输入融合已经迁到 `Modules/Movement/Core`，Move / Push 具体 downstream PushRequest 创建已经迁到 `Modules/Movement/MovePush`。Plan Arbitration 不读取 contribution，也不负责运动合成。

在 Gameplay Pipeline Contract 中，本路径承担行为侧 `Rule Producer / Rule Module` 到 `Plan` / `Arbitration` 的中段边界。它只能写 plan、typed effect、conflict key、terminal 和 request-owned Trace；GE / Attribute / Tag / Relation 的后续 effect 必须先有 approved typed reducer 或 authority boundary，不能绕过 Commit 写事实。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Components/BehaviorRuleInputComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Components/BehaviorMovementGridPlanComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementGridPlanWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Components/BehaviorConsequenceReadyComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Systems/BehaviorConsequenceRequestReadySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Systems/BehaviorConsequenceWriters.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/Components/BehaviorPlanComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/BehaviorPlanSourcePropagator.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/Components/BehaviorTraceComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/BehaviorTraceWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/BehaviorRequestTerminalWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/Systems/BehaviorPlanArbitrationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Systems/BehaviorServiceSystemGroups.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorConsequencePlanTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorMovePushTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorServiceModularContractTests.cs
```

Movement 具体求解路径见：

```text
D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md
D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Consequence Plan 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Consequence / Plan 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Consequence Resolve / Plan Arbitration 只在 TickPipelineEvent.Flags 包含 BehaviorVm 时处理当前 tick 的 outcome 和 proposed plan。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Plan 前的规则求解通过 EntityLifecycle.CanUse 跳过 PendingDestroy / 不可用 entity，Plan Arbitration 不写销毁事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Consequence Resolve 和 Plan Arbitration 不创建 transient event；blocked / failed / loser detail 写入 BehaviorRequestTerminal，request-owned Trace 只能作为非权威诊断输出。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Consequence Plan 消费 BehaviorRequest、BehaviorResolveResult(Succeeded)、resolver output、可选显式 BehaviorAcceptedClaimIntent 和 request-result lifecycle 的 terminal 契约。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：RopeConstraint 不创建 private plan；rope correction 通过 Movement Reducer / Solve 进入同一 GridDisplacement plan 输出。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Consequence Plan / Plan Arbitration 写入 request-owned Trace 来解释 plan、source 和 loser，不让 Trace 参与 arbitration。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Consequence Plan 作为 Rule Producer / Plan / Arbitration 边界受 Gameplay Pipeline Contract 约束，不写权威事实。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 依赖 Behavior Consequence Plan 作为当前 Rule Producer / Plan 的落地路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Trace 记录 plan proposed、source association、accepted / rejected loser 和 plan reason，但不参与 Plan Arbitration。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Runtime / Request / Resolver / optional Claim 链路把有效 request 交给 Consequence Resolve；Plan 只写 plan / effect / terminal，不写权威事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Plan Build 复用现有 GridDisplacement plan、effect 和 conflict key 作为 final movement plan 输出。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：RopeConstraint 依赖当前 plan writer 支持同一 request 下追加 rope correction body 的 displacement effects。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit 依赖 accepted consequence plan 和 grid displacement effects 作为唯一 GridPosition 提交输入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 通过 Movement Contribution Reducer 产出 final GridDisplacement plan，再交给 Plan Arbitration 和 Commit；downstream push 位移不写入当前 request plan。

## 当前组件

```text
BehaviorConsequencePlanId
BehaviorPlanKindId
BehaviorConsequencePlanStatus
BehaviorConsequencePlan
BehaviorGridDisplacementEffect
BehaviorGridDisplacementInput
BehaviorConsequencePlanGenerated
BehaviorConsequencePlanArbitrated
BehaviorPlanConflictKind
BehaviorPlanConflictKeyKindId
BehaviorAuthorityFactKindId
BehaviorFinalEffectKindId
BehaviorPlanConflictKey
BehaviorConsequencePlanSource
BehaviorConsequencePlanSourceRole
BehaviorConsequenceReady
BehaviorPlanArbitrationLoserDetail
BehaviorPlanArbitrationInput
BehaviorPlanArbitrationConflictKey
BehaviorPlanArbitrationDecision
```

通用 Plan 只保存 `BehaviorPlanKindId`、`BehaviorPlanConflictKeyKindId`、`BehaviorAuthorityFactKindId` 和 `BehaviorFinalEffectKindId` 这类 id。`GridDisplacement` plan id、grid effect、GridPosition fact id 和 conflict key id 归 `Modules/Movement/Grid` 所有，不再由 Pipeline Plan common 声明业务 enum。`BehaviorGridDisplacementInput` 是 request 上的显式方向输入，当前由 `Modules/Movement/MovePush/Request` declaration 写入。Plan 模块不保存 PushRequest input / dedupe / causality，这些属于 `Modules/Movement/MovePush/Request`。

## 当前系统

```text
BehaviorConsequenceResolveSystemGroup
-> BehaviorConsequenceInputSystemGroup
   -> BehaviorConsequenceRequestReadySystem
   -> concrete consequence input producer
-> BehaviorConsequenceReduceSystemGroup
   -> typed reducer
-> BehaviorConsequenceRuleSystemGroup
   -> rule / solve system
-> BehaviorConsequencePlanBuildSystemGroup
   -> final plan build system
-> BehaviorConsequenceDownstreamRequestSystemGroup
   -> approved downstream request handler

BehaviorPlanArbitrationSystemGroup
-> BehaviorPlanArbitrationSystem
```

系统组顺序：

```text
BehaviorClaimArbitrationSystem
-> BehaviorConsequenceResolveSystemGroup
-> BehaviorPlanArbitrationSystemGroup
-> BehaviorCommitSystemGroup
-> BehaviorRequestResultLifecycleSystem
```

Consequence Resolve / Plan Arbitration 只在 `BehaviorVm` 授权阶段运行。Commit 使用独立 `Commit` 授权阶段写权威事实。

## Consequence 模块接入合同

具体 Consequence 模块只能作为 concrete ECS system / closed generic system 接入 `BehaviorConsequenceInputSystemGroup`、`BehaviorConsequenceReduceSystemGroup`、`BehaviorConsequenceRuleSystemGroup`、`BehaviorConsequencePlanBuildSystemGroup` 或 `BehaviorConsequenceDownstreamRequestSystemGroup`。`BehaviorConsequenceResolveSystemGroup` 是主管线阶段容器，不再作为具体模块直接挂载点。共享 helper 可以读 ECS 数据、写 approved output，但不能保存权威状态，不能变成运行时可变 handler registry，也不能通过运行时反射扫描、隐藏队列、EventBus 或对象引用绕过 system group。

未来 Rotate / Rope / Pull / Constraint 不能通过修改主阶段顺序或复用 MovePush / Movement Grid 作为默认业务入口来接入。它们必须新增自己的 typed module contracts、contribution / outcome / plan effect 或 approved commit seam，并继续通过 shared Consequence stage、Plan Arbitration 和 Commit 边界落地。若需要新的 plan kind、effect kind 或 typed commit，必须先通过单独 OpenSpec 批准。

`BehaviorConsequenceRequestReadySystem` 是 Consequence Resolve 的统一入口 gate。它只在 `BehaviorVm` 授权 tick 内，为未 terminal、stage filter 允许且 `BehaviorResolveResult(Succeeded)` 的 request 写入当前 tick 的 `BehaviorConsequenceReady`；具体模块必须读取该标记，不允许直接绕过 ready 输入处理 request。

模块允许读取：

```text
BehaviorRequest
BehaviorConsequenceReady
BehaviorRequestStageFilter
BehaviorResolveResult(Succeeded)
BehaviorResolvedBody / BehaviorResolvedMember / BehaviorResolvedEdge
可选 BehaviorAcceptedClaimIntent
SimulationTick / TickPipelineEvent
Domain facts
approved derived read views
```

模块允许写：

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

通用写入 helper 只封装 approved output：

```text
BehaviorMovementGridPlanWriter
-> 创建 GridDisplacement plan / effect / conflict key / source association
-> 每个 conflict key 显式写入 KeyKind、FactKindId 和 EffectKindId

BehaviorConsequenceFailure
-> 写 ConsequenceFailed terminal 和 request-owned Trace
-> 内部委托 BehaviorRequestTerminalWriter.TrySet，复用 EntityLifecycle.CanUse + HasComponent<BehaviorRequestTerminal> 双守卫

BehaviorRequestTerminalWriter
-> 任何阶段写 BehaviorRequestTerminal 的唯一入口；TrySet 同步追加 Trace，TryMark 仅写 terminal

BehaviorPlanSourcePropagator
-> Plan Arbitration rejected 与 Commit success / failed 共享的 source 扇出 helper；内部循环调 BehaviorRequestTerminalWriter.TrySet
```

模块不能写：

```text
GridPosition
TreeChild
GraphEdge
BodyMember
BodySourceTag<TScope>
BodyDirtyTag<TScope>
PendingDestroy
DestroyRequest
BehaviorResult
BehaviorRuntime state
ActiveGameplayEffect
OwnedGameplayTag
GameplayModifierAggregate
TransientEventTag / transient event entity
Presentation view / cue
```

未来 Rooted / Conveyor / Wind 只能作为 Movement producer 或 approved typed movement input 接入，不直接写 `GridPosition`。未来 ApplyGE 只能通过单独批准的 GE boundary 或 downstream request 接入，不直接写 `ActiveGameplayEffect`。未来 Damage / Attribute / Tag / Relation intent 需要各自的 typed effect、typed reducer 或 authority boundary，不能复用 Movement Contribution Reducer 作为通用 Aggregator。

## 当前流程

final GridDisplacement plan：

```text
具体 Consequence / typed reducer 产出 CanMove 或等价 final outcome
-> 通过 BehaviorMovementGridPlanWriter 写一个 BehaviorConsequencePlan(Proposed, PlanKindId = Movement/Grid GridDisplacementPlan)
-> 每个 moved member 通过 writer 写 BehaviorGridDisplacementEffect
-> writer 为每个 effect 写 WriteGridPosition / OccupyGridCell / MoveTarget conflict key
-> 每个 conflict key 包含 FactKindId(GridPositionFact) 与 EffectKindId(WriteGridPosition / OccupyGridCell / MoveTarget)
-> 如 final plan 来自 reduction source，通过 writer 写 BehaviorConsequencePlanSource 记录 representative / associated source request
```

当同一 request 因 RopeConstraint correction 在同 tick 对多个 movement body 产生 CanMove outcome 时，Movement Plan Build 会复用该 request 当前 tick 已有的 `GridDisplacement` proposed plan，并向同一个 plan 追加 effect / conflict key / source association。Plan Arbitration 仍只看到最终 plan 和 conflict key，不读取 raw contribution 或 rope graph。

Plan Arbitration v0：

```text
同 tick BehaviorConsequencePlan(Proposed)
-> collect：复制 BehaviorPlanArbitrationInput 与 BehaviorPlanArbitrationConflictKey 快照
-> decide：BehaviorPlanArbitrationDecider 只读快照并输出 BehaviorPlanArbitrationDecision
-> apply：系统按 decision 写 plan status / arbitrated tag / terminal / source propagation / Trace
```

Plan Arbitration apply 阶段写 representative request 的 terminal 通过 `BehaviorRequestTerminalWriter`，写 source request 的 terminal 通过 `BehaviorPlanSourcePropagator.Propagate`。Plan Arbitration 不再保留本地 `PropagateTerminalToPlanSources` / `TerminalRequest` / `AddUnique`；source request 的 trace 现在与 representative request 一致带有 `PlanId`，作为后续 timeline 检索基础。

Decision 阶段的规则仍是：

```text
同一 request 多 plan：整体 rejected
同一 plan 内重复占用同一 conflict key：该 plan rejected
同一 FactKindId + EffectKindId + WriteGridPosition key 多 plan：priority / stable sort / request id / plan id 选 winner
同一 FactKindId + EffectKindId + OccupyGridCell key 多 plan：priority / stable sort / request id / plan id 选 winner
同一 FactKindId + EffectKindId + MoveTarget key 多 plan：priority / stable sort / request id / plan id 选 winner
任一 conflict key 冲突导致整个 loser plan rejected
非冲突 plan 可并行 accepted
```

同一 plan 内部也会检查 `BehaviorPlanConflictKey` 自冲突。若一个 request 的同一个 proposed plan 包含两个相同 `FactKindId + EffectKindId + KeyKind + target/cell` 的 conflict key，例如两个 GridDisplacement effect 都声明占用同一 `OccupyGridCell`，Plan Arbitration 会拒绝整个 plan，而不是等到 Commit 写出同格重叠。该兜底只读取 conflict key，不读取 typed effect，也不新增私有 commit 路径。

Plan Arbitration collect / apply 阶段可以读取 ECS 和写 ECS 副作用；`BehaviorPlanArbitrationDecider` 不访问 `EntityManager`，不读写 DynamicBuffer，不追加 Trace，不写 terminal，也不写任何权威事实。当前 change 只是 job-ready 数据边界，不实现 Burst、IJob、并行分桶或新的 conflict key kind。

Plan Arbitration 只读取 `BehaviorPlanConflictKey`、priority、stable sort、request id 和 plan id；冲突匹配先比较 `FactKindId + EffectKindId + KeyKind`，再比较 target entity 或 target cell。它不读取 claim candidate，不读取 movement contribution，不从 effect 或 ECS query 顺序临时推断 winner。它不写 `GridPosition`，不创建 `BehaviorResult`，不恢复 runtime，不写 Tree / Graph / Body / Destroy / GameplayTag 权威事实。

## 与 Movement Contribution Reducer 的关系

Movement Contribution Reducer 负责同类 movement 输入融合：

```text
Movement contribution
-> reduction / solve outcome
-> CanMove 时转成 final GridDisplacement plan
```

Plan Arbitration 只处理聚合后的最终计划与其他最终计划之间的写事实冲突。

```text
Movement contribution 的加和 / 抵消 / unresolved
Attribute modifier 的 add / multiply / override / stack
Tag operation 的 grant / remove 聚合
```

这些都不属于 Plan Arbitration。它们必须先由对应 typed reducer 形成最终 plan，再交给 Plan Arbitration。

配置驱动的行为流程也遵守同一边界：Runtime 配置只能生成 request envelope、等待 result 并按 result branch；movement 输入仍必须经模块声明入口成为 typed input，再成为 `BehaviorMovementContribution`，再经 Movement Contribution Reducer / Solve / Plan Build 形成 final GridDisplacement plan。配置不能直接创建 `BehaviorConsequencePlan`、`BehaviorGridDisplacementEffect` 或私有 commit 输出。

## 与 Commit 的关系

Commit 只消费：

```text
BehaviorConsequencePlan(Status = Accepted, PlanKindId = Movement/Grid GridDisplacementPlan)
BehaviorGridDisplacementEffect
```

Commit 会重新校验 request id、plan tick、target 可用性、target 当前 `GridPosition == FromCell`、effect count 和同 request accepted plan 数量。任一 effect 校验失败时，Commit 不写 partial `GridPosition`，只写 `BehaviorRequestTerminal(Failed, CommitFailed)`。

## 设计边界

Consequence / Plan 可以写：

```text
BehaviorConsequencePlan
BehaviorGridDisplacementEffect
BehaviorPlanConflictKey
BehaviorConsequencePlanSource
BehaviorConsequencePlanGenerated
BehaviorConsequencePlanArbitrated
BehaviorRequestTerminal
```

Plan Arbitration 可以读：

```text
SimulationTick
TickPipelineEvent
BehaviorRequest
BehaviorConsequencePlan
BehaviorPlanConflictKey
```

Plan Arbitration decider 可以读：

```text
BehaviorPlanArbitrationInput
BehaviorPlanArbitrationConflictKey
```

Plan Arbitration apply 可以写：

```text
BehaviorConsequencePlan.Status
BehaviorConsequencePlanArbitrated
BehaviorRequestTerminal
request-owned Trace
```

Consequence / Plan 不能写：

```text
GridPosition
TreeChild
GraphEdge
BodyMember
BodySourceTag<TScope>
BodyDirtyTag<TScope>
PendingDestroy
DestroyRequest
BehaviorResult
BehaviorRuntime state
GameplayTag authoritative facts
TransientEventTag / transient event entity
Presentation view / cue
```

## 当前问题

```text
Plan/Components/BehaviorPlanComponents.cs 仍同时承载通用 plan envelope 和具体 GridDisplacement effect。后续扩展 Attribute / Tag / Destroy / Relation effect 时应拆成 Plan/Core 与 typed effect 文件夹。
Trace 是 request-owned 非权威诊断输出；terminal detail 仍保留最终状态的短原因文本。
Plan Arbitration v0 已把 conflict key 扩展为 `FactKindId + EffectKindId + KeyKind + target/cell`；当前落地的 fact/effect 仍是 GridPosition / GridDisplacement 系列，后续 Attribute / Tag / Destroy / Relation effect 需要自己的 typed effect 和 approved commit boundary。
Plan Arbitration 已拆出 job-ready 纯数据 decision seam，但还没有 Burst / IJob，也没有 conflict-key bucketing。
BehaviorConsequencePlanSource 是 request-owned plan context，不是权威事实；buffer 清理策略仍随 request 生命周期处理。
```

## 下一步

```text
1. 独立 change 拆分 Plan/Core 与 typed effect 文件夹。
2. 如需更完整 plan timeline UI，基于 request-owned Trace 做只读展示。
3. 如需 damage / tag / relation / destroy effect，按 effect 类型单独扩展 GameplayEffect / Aggregator 或 typed reducer / Plan / Commit 边界；GE / Attribute / Tag Aggregator 不能复用 Movement Contribution Reducer。
```

## 测试清单

```text
BehaviorConsequencePlan_DataExpressesMultiEffectRequestPlan
BehaviorConsequencePlan_RequestWithoutAcceptedIntentCanGeneratePlan
BehaviorConsequencePlan_RigidBodyDisplacementCreatesEffectPerMember
BehaviorConsequencePlan_OwnOldCellDoesNotBlockRigidDisplacement
BehaviorConsequencePlan_ExternalBlockerMarksBlockedTerminal
BehaviorConsequencePlan_MissingDirectionMarksFailedTerminal
BehaviorConsequencePlan_RequestEnvelopeDoesNotProvideDirection
BehaviorConsequencePlan_MissingMemberGridPositionMarksFailedTerminal
BehaviorConsequencePlan_ArbitrationDeciderAcceptsNonConflictingInputs
BehaviorConsequencePlan_ArbitrationDeciderSelectsDeterministicConflictWinner
BehaviorConsequencePlan_ArbitrationDeciderRejectsSamePlanDuplicateTargetCell
BehaviorConsequencePlan_ArbitrationDeciderRejectsSameRequestMultiplePlans
BehaviorConsequencePlan_ArbitrationAcceptsNonConflictingPlans
BehaviorConsequencePlan_SameTargetConflictSelectsDeterministicWinner
BehaviorConsequencePlan_RejectedReductionPlanRejectsAssociatedSources
BehaviorConsequencePlan_RejectedReductionPlanDoesNotOverwriteTerminalSource
BehaviorConsequencePlan_SameTargetCellConflictSelectsStableWinner
BehaviorConsequencePlan_SamePlanDuplicateTargetCellRejectsRequest
BehaviorConsequencePlan_MoveTargetConflictSelectsDeterministicWinner
BehaviorConsequencePlan_ArbitrationUsesConflictKeysNotEffectGuessing
BehaviorConsequencePlan_ArbitrationIgnoresRawMovementContributions
BehaviorConsequencePlan_SameRequestMultiplePlansRejectsRequest
BehaviorConsequencePlan_LoserUsesRequestResultLifecycle
BehaviorConsequencePlan_CommitWritesMultiMemberGridPosition
BehaviorConsequencePlan_ResolveAndArbitrationDoNotWriteAuthorityFacts
BehaviorServiceModularContract_ConsequenceModuleEmitsApprovedPlanOnly
BehaviorServiceModularContract_ConsequenceModuleFailureUsesLifecyclePath
BehaviorServiceModularContract_ConsequenceContractDoesNotRequireGameplayEffectFacts
ModulesDoNotAttachConcreteSystemsDirectlyToConsequenceRoot
MovePushProducerRequiresUnifiedConsequenceReadyInput
```

## 手动端到端验证

```text
1. 创建两个 rigid body source entity，并组成同一个 Body<RigidBodyScopeTag>。
2. 给两个 member 添加 GridPosition + GridPresenceTag + GridBlockerTag + StableEntityId。
3. 创建 BehaviorRequest，让 resolver 输出该 rigid body 与两个 members。
4. 给 request 添加 BehaviorGridDisplacementInput(Direction = +X)。
5. 推进包含 BehaviorVm 的 tick，并确保 GridSpatialIndex 已构建。
6. 确认 Movement Plan Build 生成一个 BehaviorConsequencePlan(Proposed)、两个 BehaviorGridDisplacementEffect 和对应 conflict keys。
7. 推进 Plan Arbitration，确认 plan 变为 Accepted。
8. 推进 Commit tick，确认两个 member 的 GridPosition 同 tick 原子更新。
9. 再放置一个外部 blocker 到目标 cell，重走流程，确认 request 进入 Blocked，且两个 member 都不移动。
10. 推进 request-result lifecycle，确认 Succeeded / Blocked 最终 BehaviorResult 由 lifecycle 产生，而不是 Plan 或 Commit 直接创建。
```


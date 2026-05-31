# Behavior VM Runtime 路径

## 目的

Behavior VM Runtime 是行为执行进度层。它负责保存行为运行进度、等待世界结果、接收结果后恢复或失败，以及被外部控制请求打断。

长期目标中，GA Program 的控制语句也属于这一层：runtime 收到 `BehaviorResult` 后，应由 `BehaviorDefinition` / step transition 配置决定继续、跳转、失败或结束。该能力不是新的后果求解层，也不属于 resolver、claim、commit 或 Presentation。

当前已经实现的行为链路是：

```text
Runtime / Request
  BehaviorStartRequest
  -> BehaviorRuntime entity
  -> BehaviorProgramRuntimeAdvanceSystem
  -> BehaviorRequest
  -> BehaviorRequestDeclarationSystemGroup
  -> BehaviorRequestGateSystemGroup
Resolver
  -> BehaviorResolverDeclarationCountResetSystem
  -> BehaviorResolverDeclarationValidationSystemGroup
  -> BehaviorPropagationResolverSystem
  -> BehaviorResolverStrategySystemGroup
-> BehaviorResolveResult / BehaviorResolvedBody / BehaviorResolvedMember / BehaviorResolvedEdge
Claim
  -> BehaviorClaimCandidateBuildSystemGroup
-> BehaviorClaimCandidateSystem
-> BehaviorClaimCandidate buffer
-> BehaviorClaimArbitrationSystem
-> 可选 BehaviorAcceptedClaimIntent 或 BehaviorRequestTerminal(ArbitrationFailed)
Consequence Resolve
-> BehaviorConsequencePlan / BehaviorGridDisplacementEffect / BehaviorPlanConflictKey
Plan Arbitration
-> Commit
-> Result Lifecycle
```

失败链路是：

```text
Resolver / Claim Candidate / Claim Arbitration / Consequence Resolve / Plan Arbitration / 后续 Behavior Commit
-> BehaviorRequestTerminal
-> BehaviorRequestResultLifecycleSystem
-> BehaviorResult
-> BehaviorResultResolveSystem
-> BehaviorRuntime 恢复或失败
```

当前仍不是完整 VM，不做 motion resolve、完整 GAS、完整 AI adapter 或行为树。当前已经实现 GA result branch：`BehaviorResultResolveSystem` 匹配 result 后记录 `BehaviorLastResult`，非 `Succeeded` result 不再被固定转成 runtime `Failed`；是否失败、跳转或结束由 `BranchOnLastResult` / `Jump` 和 `BehaviorResultTransition` 配置决定。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Core/Components/BehaviorRuntimeComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Control/Components/BehaviorControlComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/Components/BehaviorProgramComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Wait/Components/BehaviorWaitComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Core/Components/BehaviorRequestComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/Components/BehaviorTraceComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/BehaviorTraceWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Result/Components/BehaviorResultComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/Components/BehaviorRequestLifecycleComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Policy/Components/BehaviorTagPolicyComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Components/BehaviorPropagationResolverComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Components/BehaviorPropagationResolverGenericRegistrations.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Claim/Components/BehaviorClaimCandidateComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Components/BehaviorRuleInputComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/Components/BehaviorPlanComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Commit/Components/BehaviorCommitComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Systems/BehaviorServiceSystemGroups.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Control/Systems/BehaviorStartRequestSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Control/Systems/BehaviorControlRequestSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/Systems/BehaviorProgramRuntimeAdvanceSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/Systems/BehaviorRuntimeRequestInputTransfer.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/Systems/BehaviorDefinitionValidator.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/Systems/BehaviorDefinitionConfigWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Components/BehaviorStaticConfigComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/BehaviorGeneratedStaticRequestCatalog.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/BehaviorGeneratedDefinitionCatalog.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/BehaviorGeneratedCommandBindingCatalog.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Systems/BehaviorGeneratedRequestDeclarationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Systems/BehaviorGeneratedDefinitionBootstrapSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Result/BehaviorResultRuntimePolicy.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Result/Systems/BehaviorResultResolveSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/BehaviorRequestTerminalWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/Systems/BehaviorRequestResultLifecycleSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/Systems/BehaviorRequestResultRetirementSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Policy/Systems/BehaviorTagPolicyCopy.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Policy/Systems/BehaviorRequestTagGateSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Policy/Systems/BehaviorRuntimeInterruptPolicySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Groups/BehaviorResolverDeclarationValidationSystemGroup.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Groups/BehaviorResolverStrategySystemGroup.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Declaration/BehaviorResolverDeclarationCountResetSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Declaration/BehaviorPropagationResolverSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Declaration/BehaviorResolverDeclarationCounter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Declaration/BehaviorResolverContractWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Declaration/BehaviorResolveStrategyDeclarationSystems.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Declaration/BehaviorResolveScopeDeclarationSystems.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Declaration/BehaviorResolveEdgeFilterDeclarationSystems.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Output/BehaviorResolverOutput.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Lookup/BehaviorResolverBodyLookup.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Lookup/BehaviorScopedBodyLookupResult.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Lookup/BehaviorResolverEdgeFilter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Strategy/TargetScopedBody/TargetScopedBodyResolverSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Strategy/TargetScopedBody/RigidTargetScopedBodyResolverSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Strategy/TargetScopedBody/HealthTargetScopedBodyResolverSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Strategy/IncidentEdgeScopedBody/IncidentEdgeScopedBodyResolverSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Strategy/IncidentEdgeScopedBody/RigidHardIncidentEdgeScopedBodyResolverSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Strategy/IncidentEdgeScopedBody/HealthHealthIncidentEdgeScopedBodyResolverSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Claim/Systems/BehaviorClaimCandidateSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Claim/Systems/BehaviorClaimArbitrationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Systems/BehaviorMovementContributionReducerSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementSolveSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementPlanBuildSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushMovementContributionSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushBlockedByPushableSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/BehaviorPlanSourcePropagator.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/Systems/BehaviorPlanArbitrationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorGridPositionCommitSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorPresentationNodeEmissionSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Components/BehaviorPresentationBodyMotionBridgeComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorPresentationBodyMotionBridgeSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorRuntimeKernelTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorResultRuntimePolicyTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorProgramRuntimeFoundationTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorRequestLifecycleTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorPropagationResolverTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorClaimCandidateTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorClaimArbitrationTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorConsequencePlanTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorCommitTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorPresentationEmissionTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorServiceModularContractTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorTagPolicyTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorStructuredTraceTests.cs
```

当前文件拆分表达物理归属和 DOTS 排序 stage，不等于新增主层。主阶段只有 Runtime / Request、Request Gate / Declaration、Resolver、Claim、Rule / Consequence Resolve、Plan Arbitration、Commit、Result Lifecycle。Request declaration 和 Tag policy 属于 Runtime / Request 内部 stage；Resolver declaration / count reset 属于 Resolver 内部校验；Claim mapping 属于 Claim 内部 candidate build。拆分不改变 `BehaviorVm` tick flag 名称，也不新增并行行为入口。

`Pipeline` 目录只承载稳定 stage、共享契约和共享 helper，不承载 MovePush、Rotate、Rope 等具体业务 adapter。`BehaviorResolverContractWriter` 属于 Resolver declaration seam，只能写通用 resolver marker / scope contract，例如 `BehaviorResolveWithTargetScopedBody` 与 `BehaviorResolveScope<TScope>`；它不读取具体 request type，不写 resolver output、terminal、plan、result 或权威事实。

`BehaviorTraceRecord` 是 request-owned 诊断 buffer。Runtime / gate / resolver / claim / lifecycle 可以追加 Trace 解释阶段原因，但 Trace 不是新执行阶段，不创建 `BehaviorResult`，不恢复 runtime，不写权威事实，也不参与 resolver、claim 或 plan 决策。

### Terminal 写入合约

所有阶段写 `BehaviorRequestTerminal` 必须经过 `BehaviorRequestTerminalWriter`，不再允许 system 内联手写 terminal 组件、Trace 与 `EntityLifecycle.CanUse` 守卫。Helper 暴露两个入口：

```text
BehaviorRequestTerminalWriter.TrySet  // 同步追加 Trace + 写 terminal + 双守卫
BehaviorRequestTerminalWriter.TryMark // 仅写 terminal + 双守卫（trace 已由调用方独立写）
```

`Plan Source` 扇出（PlanArb 拒绝、Commit 成功 / 失败）必须通过 `BehaviorPlanSourcePropagator.Propagate`，propagator 内部只调 `TerminalWriter.TrySet`。这样 plan source request 与 representative request 共享同一守卫与 trace 形态，不再各自实现 `PropagateTerminalToPlanSources` / `TerminalRequest` / `AddUnique`。

约束：

```text
所有 BehaviorRequestTerminal 写入只能通过 BehaviorRequestTerminalWriter
所有 plan source 扇出必须通过 BehaviorPlanSourcePropagator
helper 不放业务判断：调用方仍负责 stage filter / generated tick / status 校验
helper 不消费 trace 上下文外的额外参数：如需更多 trace payload，先扩 BehaviorTraceWriter，再扩 helper 签名
```

在 Gameplay Pipeline Contract 中，本路径承担 `Input / Runtime`、`Request`、`Gate`、`Resolve`、`Arbitration` 和 `Result` 的行为侧主链路。GE / Effect 仍是并列 Gameplay State；GE 触发行为时只允许 `GameplayEffectTriggerAdapterSystem` 创建标准 `BehaviorStartRequest`，然后由本路径的 `BehaviorStartRequestSystem` 和 Behavior VM 接管执行。GE 不能成为 Behavior Runtime 私有事实。

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Behavior Runtime 组件、Service 系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：行为运行时、resolver、claim candidate、claim arbitration、consequence resolve 和 plan arbitration 只在 TickPipelineEvent.Flags 包含 BehaviorVm 时处理行为链；Behavior Commit 只在 Flags 包含 Commit 时提交 accepted GridPosition plan effect。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：resolver、显式 claim mapper 和后果求解只通过 EntityLifecycle.CanUse 判断实体可用性，不绕过 EntityLifecycle 写销毁事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：BehaviorRequest / BehaviorResult 是跨 tick 状态组件，claim candidate、claim arbitration、consequence resolve 和 commit 不创建 transient event。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：IncidentEdgeScopedBody resolver 只读 GraphEdge / GraphIncidentEdge / edge tags；只有显式 claim mapper 才会把 resolved edge 映射为 TagWrite 候选。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：resolver 读取 scoped Body 视图和 BodyMemberOwner；claim candidate 只保留显式资源锁候选，resolver output 本身不自动变成 MotionSlot / CurrentGridCell。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：行为计划可以通过 TreeChild / root 理解结构目标和边界，但当前 claim candidate 不写 Tree。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：行为侧后续要改变 Relation 结构时必须通过 Relation Protocol。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Move / Push consequence resolve 读取 GridPosition 与 GridSpatialIndex 查询目标 cell blocker；CurrentGridCell 只在显式 claim mapper 声明时作为当前格资源锁候选。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Behavior / Service 侧复用 Presentation 输入契约，当前通过 BehaviorPresentationNodeEmissionSystem 发出 node presentation view，Presentation 本体不读取 Behavior 内部状态。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Behavior Runtime / Request / Resolver / optional Claim 链路把有效 request 交给 Consequence Plan；Plan 只写 plan / effect / terminal，不写权威事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Runtime / gate / resolver / claim / lifecycle 只写 request-owned Trace 诊断记录，不把 Trace 当执行入口或 ResultLifecycle。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Behavior Runtime / Request / Gate / Resolve / Result 阶段受 Gameplay Pipeline Contract 约束，GE / adapter 不能成为 runtime 私有事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Behavior Runtime 只把 GE 视为并列 Service/Gameplay 权威状态；后续 Behavior 可以申请 apply request 或读取派生视图，但不拥有 active effect 生命周期。
## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Presentation 复用 BehaviorPresentation*View 和 Presentation*Cue 输入契约，并消费 BehaviorPresentationNodeEmissionSystem 发出的 node view。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 依赖 Behavior Runtime / Request / Gate / Resolve / Result 作为当前行为链路落地路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Behavior Structured Trace 依赖 BehaviorRequest、terminal、resolver、claim 和 request-result lifecycle 的阶段契约。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Behavior Consequence Plan 依赖 BehaviorRequest、BehaviorResolveResult(Succeeded)、resolver output、可选 BehaviorAcceptedClaimIntent 和 request-result lifecycle terminal 契约。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit 依赖 BehaviorRequest、Plan Arbitration accepted 标记和 request-result lifecycle；Commit 不需要 BehaviorAcceptedClaimIntent，不直接恢复 runtime 或创建 BehaviorResult。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Contribution Reducer 复用 BehaviorRequest、ready tick gate、declaration、resolver output、terminal 和 request-result lifecycle 契约；Claim 不是默认 movement 合成入口。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 复用 BehaviorRequest、request gate、declaration、resolver、可选显式 claim、terminal 和 request-result lifecycle 契约。

## 已实现组件

### Runtime / Request / Result

```text
BehaviorRuntime
BehaviorRuntimeState
BehaviorRuntimeId
BehaviorResultRuntimePolicy
BehaviorResultDecision
BehaviorDefinitionRef
BehaviorDefinitionId
BehaviorStackFrame
BehaviorRequestSequence
BehaviorDefinition
BehaviorStep
BehaviorStepAdvanceMode
BehaviorStartRequest
BehaviorControlRequest
BehaviorWaitRequest
BehaviorWaitTick
BehaviorRequest
BehaviorRequestId
BehaviorRequestTypeId
BehaviorRequestDeclaration
BehaviorResult
BehaviorRequestTerminal
BehaviorResultConsumed
BehaviorResultClosed
BehaviorRequestLifecycleConflict
BehaviorRequestReadyTick
BehaviorRequestWaitingForReadyTick
```

### Policy

```text
BehaviorTagId
BehaviorTagPolicy
BehaviorTagPolicySourceKind
BehaviorGrantedTag
BehaviorBlockedByTag
BehaviorInterruptByTag
BehaviorRemovedTag
BehaviorTagPolicyObservedTag
BehaviorRequestGateSystemGroup
BehaviorTagPolicyCopy
BehaviorRequestTagGateSystem
BehaviorRuntimeInterruptPolicySystem
```

### Resolver

```text
BehaviorResolveWithTargetScopedBody
BehaviorResolveWithIncidentEdgeScopedBody
BehaviorResolveScope<TScope>
BehaviorResolveEdgeFilter<TEdgeTag>
BehaviorResolveStatus
BehaviorResolveResult
BehaviorResolvedBody
BehaviorResolvedMember
BehaviorResolvedEdge
BehaviorResolverDeclarationValidationSystemGroup
BehaviorResolverStrategySystemGroup
BehaviorResolverOutput
```

### Claim Candidate

```text
BehaviorRequestDeclarationSystemGroup
BehaviorClaimCandidateBuildSystemGroup
BehaviorClaimResourceKind
BehaviorClaimCandidate
BehaviorClaimCandidateGenerated
BehaviorAcceptedClaimIntent
BehaviorClaimArbitrated
BehaviorClaimCandidateSystem
BehaviorClaimArbitrationSystem
```

### Consequence / Movement / Plan / Commit

```text
BehaviorConsequencePlan
BehaviorGridDisplacementEffect
BehaviorPlanConflictKey
BehaviorConsequencePlanGenerated
BehaviorConsequencePlanArbitrated
BehaviorMovementContribution
BehaviorMovementReduction
BehaviorMovementReductionSource
BehaviorMovementSolveOutcome
BehaviorCommitApplied
BehaviorConsequenceResolveSystemGroup
BehaviorPlanArbitrationSystemGroup
BehaviorCommitSystemGroup
BehaviorMovePushMovementContributionSystem
BehaviorMovementContributionReducerSystem
BehaviorMovementSolveSystem
BehaviorMovementPlanBuildSystem
BehaviorMovePushBlockedByPushableSystem
BehaviorPlanArbitrationSystem
BehaviorGridPositionCommitSystem（Movement/Grid commit adapter）
```

### Presentation emission

```text
BehaviorPresentationNodeEmissionSystem
BehaviorPresentationBodyMotionBridgeSystem（Movement/Grid presentation adapter）
BehaviorPresentationBodyMotionBridgeEmitted
BehaviorPresentationNodeView
```

`BehaviorClaimResourceKind` 第一版只包含：

```text
ActionSlot
MotionSlot
CurrentGridCell
RotationSlot
TagWrite
```

## 关键概念与接口约束

### BehaviorRequest

`BehaviorRequest` 是行为层唯一稳定入口。Runtime、AI、玩家输入、测试 bootstrap 和未来网络输入都应先落成同一组 request envelope，再由配置或声明阶段补齐目标解析策略、scope / group / cache 选择、claim 资源和后续规则求解所需参数。

`BehaviorRequest` 的稳定接口字段是：

```text
RequestId
Runtime
Owner
Anchor
Actor
Target
RequestTypeId
CreatedTick
Priority
```

`RequestTypeId` 后续来自配置表，是行为请求语义、目标解析策略、claim 映射、执行策略和具体规则求解的稳定 id。`Priority` 是显式优先级字段，claim mapping 和 arbitration 只从 `Priority` 读取优先级。`BehaviorRequest` 和 `BehaviorStep` 不再保留旧的无类型整数参数字段；方向、push 输入和后续行为参数必须由 typed request input 组件或未来单独批准的参数系统表达。

`BehaviorDefinitionId` 是外部启动行为使用的稳定 id。`BehaviorGeneratedDefinitionBootstrapSystem` 运行在 `StaticConfig` 边界内，读取生成后的 `BehaviorGeneratedDefinitionCatalog`，预创建 `BehaviorDefinition` entity，写入 `BehaviorStep` / `BehaviorResultTransition` buffer，并调用 `BehaviorDefinitionValidator`。通过校验的 definition entity 才会挂上 `BehaviorDefinitionId`；未通过校验的 definition entity 只保留 `BehaviorGeneratedDefinitionValidationDiagnostic` 诊断，不暴露给 start lookup。`BehaviorStartRequest` 只携带 `Owner`、`Anchor`、`RuntimeId` 和 `DefinitionId`；`BehaviorStartRequestSystem` 通过该 id查找已预创建 definition，找到后才创建 runtime，找不到则消费 start request 且不创建 runtime / request / 权威事实。

`BehaviorRuntimeRequestInputTarget` 是行为启动到 request step 的最小通用 target 转交上下文。`BehaviorStartRequestSystem` 创建 runtime 后会把启动 entity 临时保留为 `BehaviorRuntimeInputCarrier`，`BehaviorRuntimeStartInputTransferSystemGroup` 允许模块 adapter 把本次启动的 typed runtime input 复制到 runtime；`BehaviorProgramRuntimeAdvanceSystem` 执行匹配 `RequestTypeId` 的 `WaitRequest` step 时只创建标准 `BehaviorRequest` envelope 和 target，不直接认识具体 typed input；随后 `BehaviorRuntimeRequestInputTransferSystemGroup` 允许模块 adapter 把匹配 request type 的 typed runtime input 复制到 request。Move / Push v1 的 `MoveDirection` 转交由 `BehaviorMovePushStartInputTransferSystem` 和 `BehaviorMovePushRequestInputTransferSystem` 负责，不属于 Program Runtime core。整个转交链只搬运本次行为启动的运行时数据，不读取 Excel / Luban 静态源，不解析目标、不聚合 movement、不创建 downstream request、不写 `GridPosition`、resolver output、movement contribution、plan、commit fact 或 `BehaviorResult`。

`BehaviorDefinitionConfigWriter` 是第一版面向 Luban / 生成配置的最小落地入口：它只把已准备好的 runtime step / transition 数据写成 `BehaviorDefinition`、`BehaviorStep` 和 `BehaviorResultTransition`，并调用 `BehaviorDefinitionValidator` 报告越界 target、重复 transition 和非法 continuation 等配置错误。它不是运行时解析 Luban 原始表、文本、反射 metadata 或 editor object 的 hot path。

`BehaviorStaticRequestDeclaration` 是第一版 request declaration catalog 合约，只保存 `RequestTypeId`、`ModuleId`、必需输入槽、resolver contract、policy、claim resource、missing-input reason 和 trace label 等稳定 id。当前 Move / Push 静态声明源来自 `Config/Luban/Datas/BehaviorIdRegistry.xlsx` 和 `Config/Luban/Datas/BehaviorRequestDeclaration.xlsx`，由 Luban 生成 JSON，再由 `Tool/BehaviorStaticConfig/generate_behavior_static_catalog.py` 生成 `BehaviorGeneratedStaticRequestCatalog`。VM 控制流静态表源来自 `BehaviorDefinition.xlsx`、`BehaviorProgramStep.xlsx` 和 `BehaviorResultTransition.xlsx`，同一个生成器把它们转换成 `BehaviorGeneratedDefinitionCatalog`。运行时只读生成后的 C# catalog，不读取 Excel、Luban schema、JSON、反射 metadata 或 editor object。静态配置生成物位于 `Service/Behavior/StaticConfig`，不放入 `Pipeline`；`Pipeline` 目录只承载稳定 stage、共享契约和共享 helper。

`BehaviorStaticCommandBinding` 是入口命令到行为定义的静态绑定合约，只保存 `CommandId`、`DefinitionId`、`RuntimeInputSlotId`、`RequestTypeId` 和 `TargetBindingId`。Runtime World Editor / Debug PlayerControl 使用稳定 `调试移动` command id 读取 `BehaviorGeneratedCommandBindingCatalog`，据此创建 `BehaviorStartRequest` 与 `BehaviorRuntimeRequestInputTarget`。该 catalog 属于 StaticConfig / Presentation 入口边界，不属于 `BehaviorProgramRuntimeAdvanceSystem` hot path；Program Runtime 只消费已经创建好的 start request、通用 target context 和 runtime data，不读取 command binding catalog、Excel 或 JSON，也不引用 `MoveDirection` 等具体模块输入。

`BehaviorRequestDeclaration` 表示 request 已经过声明阶段处理，并只保留 `RequestTypeId` 和声明来源。Move / Push declaration 系统现在读取生成 catalog，再翻译成既有 `BehaviorRequestDeclaration`、typed direction input 和 resolver contract；方向仍来自 `MoveDirection` 或 `BehaviorPushRequestInput` 等运行时输入。缺少运行时输入时，declaration 只通过 `BehaviorRequestTerminalWriter` 写 terminal，交给 request-result lifecycle，不猜方向，不创建 contribution、plan、result、downstream request 或权威事实。

旧的手写 `BehaviorMovePushStaticCatalog` 已移除，不能作为生产运行时第二条 catalog 路径。`BehaviorGeneratedRequestDeclarationSystem` 只在 `BehaviorRequestDeclarationSystemGroup` 之后兜底：如果模块没有声明但 catalog 有条目，或 request type 缺少 catalog 条目，它只写 terminal 进入 request-result lifecycle，不写 declaration、resolver output、contribution、plan、result 或权威事实。

### Behavior Tag Policy

`BehaviorTagPolicy` 是行为层的策略描述，不是权威世界 tag。第一版只区分四类语义：

```text
BehaviorGrantedTag
BehaviorBlockedByTag
BehaviorInterruptByTag
BehaviorRemovedTag
```

`BehaviorStartRequestSystem` 会把 definition 默认 policy 复制到 runtime；`BehaviorProgramRuntimeAdvanceSystem` 创建 request 时会把 runtime policy 复制到 request。`BehaviorTagPolicySourceKind` 记录 policy 来自 definition 默认值还是 request 覆盖值，方便后续配置、Trace 和调试。

`BehaviorRequestTagGateSystem` 运行在 `BehaviorRequestGateSystemGroup`，位于 request declaration 之后、resolver declaration 之前。它只读取 request / runtime / owner / anchor / actor / target 上的 `BehaviorTagPolicyObservedTag` 测试视图；命中 `BehaviorBlockedByTag` 时，只在原 request 上写：

```text
BehaviorRequestTerminal(ResultClassId = Blocked, ReasonId = TagBlocked, Detail = TagBlocked:<TagId>)
```

后续 `BehaviorRequestResultLifecycleSystem` 统一创建 `BehaviorResult`。policy gate 不创建 `BehaviorResult`，不恢复 runtime，也不写任何 Domain 权威事实。

`BehaviorRuntimeInterruptPolicySystem` 读取 runtime 上的 `BehaviorInterruptByTag` 和 runtime / owner / anchor 上的 observed tag。命中时只创建 `BehaviorControlRequest(Interrupt)`，复用现有 `BehaviorControlRequestSystem` 让 runtime 进入 `Interrupted`。它不直接改 tag，也不取消旧 request。

`BehaviorGrantedTag` 和 `BehaviorRemovedTag` 当前只作为策略记录被复制和保留。真正 grant / remove GameplayTag 必须由后续 commit 或专门规则系统写入。

### Runtime / Request / Result

```text
BehaviorRuntime：行为实例的执行进度实体，只保存 state / stack / wait / sequence。
BehaviorDefinition / BehaviorStep：第一版 runtime 配置载体，由 Luban / 配表生成或等价导入步骤提前写入，Runtime hot path 只消费 ECS runtime data。
BehaviorWaitRequest：runtime 等待某个 RequestId 的回链状态。
BehaviorRequestTerminal：resolver / claim / arbitration / 后续规则失败的统一 terminal 标记。
BehaviorResult：世界规则或 lifecycle 返回给 runtime 的最终 request 回链结果。
```

Runtime 只能写自身执行状态、栈、等待状态和 request sequence。它不直接写 Relation、Grid、Body、Destroy 或 tag 权威事实。

GA Program 控制流已属于 Runtime / Program 边界，并使用下面的纯数据配置：

```text
BehaviorLastResult：runtime-local latest request answer register，只保存当前 runtime 最近一次匹配并消费的 request result。
BehaviorResultTransition：从某个 Branch step 按 ResultClassId / ReasonMatchMode / ReasonId 跳到 NextStepIndex。
BranchOnLastResult / Jump：BehaviorStep 的最小控制 op。
```

`BehaviorLastResult` 挂在 `BehaviorRuntimeEntity` 上，不挂 owner / actor / target，不是世界事实，也不是多历史 result slot。它由 matching request result 覆盖旧值，`BranchOnLastResult` 读取但不清除。当前 runtime 同时只等待一个 active request，不做 ResultSlot、WaitAny / WaitAll 或多 request pending。

该扩展只改 runtime 的 StepIndex / state / wait，不写权威世界事实。`ReasonId` 是运行时分支主键，`FixedString Reason` 只作为调试和 Trace 文本。当前 transition 使用显式 `ReasonMatchMode = Exact / Any` 表达 exact reason 与 any reason，`ReasonId = 0` 可以作为普通 exact reason id，不再隐式表示 wildcard。新增行为优先通过 step / transition 配置组合已有 request；只有新增世界后果、resolver、claim 或 commit 语义时才新增对应系统。

VM branch 只比较数字 `BehaviorResultReasonId`。模块专属 reason（例如 MovePush 的 `PushRequestCreated`）由模块静态 id 或 generated static config 提供，不要求 Pipeline common 的 `BehaviorResultReasons` 认识模块业务名。request-result lifecycle 仍创建同一套 `BehaviorResult`，不会因为模块 reason 另开 result path。

### Resolver Strategy / Scope / Group / Cache

Resolver strategy 是目标解析策略，不等于具体行为类型。不同 `RequestTypeId` 可以复用同一个 strategy，例如 `TargetScopedBody`、`IncidentEdgeScopedBody`，后续也可以扩展 self、area、nearest、visibility 或自定义策略。

`Scope` 在行为侧不只表示 Body scope。当前代码里的 `BehaviorResolveScope<TScope>` 第一版指向 `Body<TScope>` 视图；但长期语义应是“本次行为解析使用的预定义作用域 / group / cache 选择”。这些 group / cache 可以由 Domain 或 Service 预先 materialize，行为侧可以直接复用；如果行为语义需要，也可以由独立 resolver strategy 自行解析，不要求所有行为都先落到同一类 Body cache。

约束：

```text
预定义 group / cache 是派生视图，不是权威事实。
行为可以读取预定义 group / cache，也可以通过 resolver strategy 自行解析候选。
Scope / group / cache 选择必须由 request 声明或配置决定，不能由 resolver 静默回退默认路径。
新增 scope / group / edge filter 时，应新增声明系统和策略系统，中心校验只读声明计数，不硬编码具体业务类型。
```

### Resolver Output

Resolver 输出的接口是：

```text
BehaviorResolveResult
BehaviorResolvedBody
BehaviorResolvedMember
BehaviorResolvedEdge
```

Claim / arbitration / 后续规则只依赖这些输出组件，不依赖具体 resolver system。Resolver 成功只表示找到候选，不表示行为成功；Resolver 失败只写 `BehaviorRequestTerminal`，最终 `BehaviorResult` 仍由 lifecycle 统一产生。

### Claim Candidate / Arbitration

`BehaviorClaimCandidate` 是显式独占执行资源锁候选，不是最终行动结果，也不是 movement 合成入口。当前中心系统只接收显式 mapper / declaration 已写入的候选，不再从 resolver output 自动生成默认资源锁。v0 resource kind 仍保留为：

```text
ActionSlot
MotionSlot
CurrentGridCell
RotationSlot
TagWrite
```

新增 claim mapper 可以在 `BehaviorClaimCandidateBuildSystemGroup` 内先写 `BehaviorClaimCandidate`。没有 `BehaviorClaimCandidate` buffer 表示 request 无需 claim，中心系统只标记 `BehaviorClaimCandidateGenerated`；存在空 candidate buffer 表示 request 声明了 claim 但 mapper 没产出候选，此时写 `ClaimFailed` terminal。长期更准确的接口仍是：`RequestTypeId` 或配置决定本 request 要锁哪些资源；resolver output 只提供候选对象，claim mapping 不应把所有行为都写死成同一组资源锁。

`BehaviorClaimArbitrationSystem` 只决定同资源冲突 winner。winner 获得 `BehaviorAcceptedClaimIntent`，这只是显式资源锁 winner 记录，不是已经发生的事实，也不是所有后续规则的通用前置；loser 进入 `BehaviorRequestTerminal(ArbitrationFailed)`，由 request-result lifecycle 回链。loser detail 记录非权威 resource key，结构化 Trace 同步记录 winner / loser 诊断。

Claim 不负责判断 movement 是否合法，也不负责多个 movement 来源的融合、抵消或覆盖。Move / Push 默认不需要 `MotionSlot` 或 `CurrentGridCell` claim 才能进入 Consequence；目标格占用、MoveTarget、写 `GridPosition` 冲突由 `BehaviorPlanConflictKey` 进入 Plan Arbitration。后续 Move / Push / Conveyor / Wind / 已批准的 movement 参数或规则来源的同 tick 合成，应作为 Movement 业务族的 typed reducer 接入，不新增泛化 Channel，也不恢复独立 Motion 层。

### 后续规则求解 / Behavior Commit

当前文档不再把后续阶段称为独立 Motion 层。后续应按 request type 和业务族拆为 Service / Behavior 内部的具体后果求解或规则系统，例如 Movement(Move / Push / Conveyor / Wind)、damage、attach、interact 等。它们消费 resolver output、可选显式 claim winner 和 public facts，产出待提交计划、typed contribution 或 terminal failure；权威事实仍只能由 Commit 或具体规则系统写入。

推荐后续 movement 路线：

```text
Move / Push / Conveyor / Wind / 已批准的 movement 参数或规则来源
-> Movement contribution
-> Movement Contribution Reducer
-> final GridDisplacement plan
-> Plan Arbitration
-> Commit 写 GridPosition
```

GameplayEffect 后续应接近 UE GAS：GE 产生 `GameplayEffectSpec`、`ActiveGameplayEffect`、granted tag 和 modifier contribution。`ActiveGameplayEffect` 属于 `Service/Gameplay/Effect` 权威玩法状态，由 GE lifecycle 在 ActiveGameplay 授权 tick 中创建、过期和移除；owned tag 与 modifier aggregate 是从 active effect 派生的查询视图。GE 可以影响 Rooted、MoveSpeed、PushPower、PushWeight 等 movement 参数，但不直接查格子、不直接求 push 链、不直接写 `GridPosition`、`GraphEdge` 或 `BodyMember`。

Behavior Consequence Plan v0 已单独记录在 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`。它位于 resolver / optional claim arbitration 和 commit 之间，只把有效 request 求解为非权威 plan / effect / conflict key 或 terminal failure；第一版只实现 rigid body grid displacement rule，不实现 rebound / rope / rotate。

Behavior Commit v0 已单独记录在 `docs/Path/Service/Behavior/behavior-commit-path.md`。它只消费 accepted consequence plan / grid displacement effect，第一版只写 `GridPosition`，并通过 `BehaviorRequestTerminal` 接入 request-result lifecycle。Runtime、resolver、claim candidate、claim arbitration、consequence resolve、plan arbitration 和 GA result branch 都不能绕过该边界直接写权威事实。

Move / Push v1 已单独记录在 `docs/Path/Service/Behavior/move-push-business-path.md`。它把 move / push 业务落在标准 `BehaviorRequest` 链路上：ready tick gate 只控制 request 何时进入后续 stage，declaration 添加方向和 resolver scope，consequence resolve 只生成当前 request 的 plan / terminal 或后续标准 PushRequest，Commit 仍是 `GridPosition` 的唯一写入口。

当前 Commit v0 的落地流程是：

```text
BehaviorRequest + BehaviorResolveResult(Succeeded)
-> Consequence Resolve 显式产出 BehaviorConsequencePlan + BehaviorGridDisplacementEffect + BehaviorPlanConflictKey
-> Plan Arbitration 把 plan 标记为 Accepted
-> TickPipelineEvent.Flags 包含 Commit
-> BehaviorGridPositionCommitSystem（Movement/Grid commit adapter）
-> 校验 request id / PlanTick / PlanArbitrated / target 可用性 / FromCell
-> 写 GridPosition
-> 写 BehaviorCommitApplied
-> 写 BehaviorRequestTerminal(Succeeded)
-> BehaviorRequestResultLifecycleSystem 后续创建 BehaviorResult(Succeeded)
```

Plan resolve 失败只写 `BehaviorRequestTerminal(Failed, ConsequenceFailed)`；外部 blocker 命中只写 `BehaviorRequestTerminal(Blocked, ConsequenceBlocked)`；plan arbitration loser 只写 `BehaviorRequestTerminal(Rejected, PlanRejected)`；Commit 失败只写 `BehaviorRequestTerminal(Failed, CommitFailed)`。最终 `BehaviorResult` 都由 request-result lifecycle 创建。Plan Arbitration 只看 conflict key、priority、stable sort、request id 和 plan id，不看行为类型；同 request 多 accepted plan、缺少 Plan Arbitration accepted 标记、target PendingDestroy、缺少 `GridPosition`、`FromCell` 不匹配都会 deterministic failure，不按 ECS query 顺序选择 winner。

## 语义待校准

以下概念已经能支撑当前测试，但命名或边界还不够准，后续 OpenSpec 应优先校准：

```text
Behavior request params：`BehaviorRequest` / `BehaviorStep` 已移除旧的无类型整数参数字段。当前方向、push 输入和 request 业务参数必须走 typed input components；完整 params 留到配置表接入，不能复用无类型整数旁路。
ResultContinuationDelayTicks：当前已从 step op 中拆出。`BehaviorStep` 在 WaitRequest step 上配置该值，`BehaviorWaitRequest` 保存 result 消费后的 runtime 恢复延迟；0 表示同 tick 恢复，N 表示 currentTick + N 再恢复。它不是 action cost，不是 BehaviorResult.ReadyTick，也不影响 Commit 写事实时间。
BehaviorResultTransition：当前使用显式 ReasonMatchMode = Exact / Any；Any reason 不再由 ReasonId=0 隐式表达。
BehaviorDefinition validator：当前提供静态配置检查入口，报告 Jump / Branch target 越界、transition from / next 越界、重复 exact transition、重复 any transition、非法 result continuation 和非法 branch fallback 等配置错误；runtime 仍保留安全失败路径。
BehaviorVm tick flag：当前授权了 runtime、request declaration、resolver、claim mapping、arbitration 和 lifecycle，实际更像 BehaviorService 阶段；本次不做 rename，只记录并测试此阶段语义。
BehaviorTagPolicyObservedTag：当前是 behavior policy 的最小可测试 tag 视图，不是完整 GameplayTag 存储。后续接入真正 tag / effect 系统时，应替换为只读 public fact 或快照读取窗口。
BehaviorClaimResourceKind：当前仍是 v0 enum；本次只抽 claim mapping，ResourceTypeId / configurable resource key 留到资源锁模型升级。
BehaviorPropagationResolver：当前不是通用传播遍历，只做声明校验和具体 target resolver；本次不做 rename，只拆 declaration validation 与 resolver strategy 扩展接口。
BehaviorResolveScope<TScope>：当前实现是 Body scope marker；长期应明确为可选择预定义 group / cache 或自定义解析策略的声明，不应只绑定 Body。
CurrentGridCell claim：当前锁的是 member 当前 GridPosition，不代表目标格；后续应通过配置区分 CurrentGridCell / TargetGridCell / AffectedGridCell 等语义。
MotionSlot / Motion Resolve：Motion 不作为独立主层存在。后续命名应迁移到 Movement 业务族、Consequence / Rule Resolve 或具体 Move / Push / Conveyor / Wind rule；同 tick 多来源 movement 融合用 typed Movement Contribution Reducer，不用泛化 Channel，也不用默认 MotionSlot claim 提前剔除。
BehaviorTagPolicy：当前只覆盖 granted / blocked-by / interrupt-by / removed tag 语义，不是完整 BehaviorExecutionPolicy；后续仍应扩展能否启动、能否继续、能否发 request、打断优先级、打断窗口和旧 request 取消策略。
BehaviorResult：只应表示 request 最终回链结果；中间层不能把 resolver 成功或 claim 成功当成最终成功 result。它也不承载 GA 下一步逻辑，下一步应由 Program Runtime 的 transition 配置决定。
BehaviorAcceptedClaimIntent：只是显式资源锁 winner 记录，不是所有 consequence / commit 的通用前置条件，不是权威事实也不是最终成功。
```

## 当前流程

### Program Runtime

```text
StaticConfig / BehaviorGeneratedDefinitionBootstrapSystem
-> BehaviorGeneratedDefinitionCatalog
-> 预创建 BehaviorDefinition entity
-> 写入 BehaviorDefinition / BehaviorStep / BehaviorResultTransition
-> 校验通过后写入 BehaviorDefinitionId
-> 校验失败时写入 BehaviorGeneratedDefinitionValidationDiagnostic 且不暴露给 start lookup
```

```text
BehaviorStartRequest(Owner, Anchor, RuntimeId, DefinitionId)
-> BehaviorStartRequestSystem
-> 通过 BehaviorDefinitionId 查找预创建 definition entity
-> 创建 runtime entity
-> runtime entity 持有 BehaviorRuntime / BehaviorRuntimeId / BehaviorDefinitionRef / BehaviorStackFrame / BehaviorRequestSequence
-> 可选复制同次启动请求上的运行时输入到 runtime entity
```

```text
BehaviorRuntime Running
-> BehaviorProgramRuntimeAdvanceSystem
-> 按 BehaviorStep 推进
-> WaitRequest step 创建 BehaviorRequest
-> 若 runtime input target 与 RequestTypeId 匹配，复制 typed runtime input 到该 request
-> BehaviorRequest 携带 RequestTypeId / Priority 和 typed request input 所需的声明上下文
-> runtime 进入 WaitingForRequest
```

当前 result resume：

```text
BehaviorResultResolveSystem
-> 匹配 runtime 的 BehaviorWaitRequest
-> 记录 / 覆盖 runtime-local BehaviorLastResult
-> runtime 回 Running 或 WaitingForTick
-> BehaviorProgramRuntimeAdvanceSystem 执行 BranchOnLastResult
-> 按 ResultTransition 更新 StepIndex
```

这样 `Blocked` 可以由一个 GA 配置成进入 `PushRequest` 分支，也可以由另一个 GA 配置成 `Fail`，而不是写进 Move consequence resolve 或 request 类型本身。

### Request Declaration

Request declaration 属于 Runtime / Request 主阶段内部的 request build / declaration stage，不是独立主层。

```text
BehaviorRequest
-> BehaviorRequestDeclarationSystemGroup
-> test-only 或后续配置表声明系统按 RequestTypeId 补齐 target / resolver marker / scope / claim mapper
-> 写 BehaviorRequestDeclaration
```

Runtime 只创建 envelope，不直接依赖 resolver strategy、scope、edge filter、claim resource 或 arbitration 具体类型。Request declaration 不解析目标、不生成 `BehaviorClaimCandidate`、不选择 winner、不生成 plan、不写权威事实、不创建 `BehaviorResult`。

### Policy Gate / Interrupt

Policy gate / interrupt 属于 Runtime / Request 主阶段内部的 request gate / execution policy stage，不是完整 GameplayTag / Effect / Attribute 权威层。

```text
BehaviorDefinition + BehaviorTagPolicy buffers
-> BehaviorStartRequestSystem
-> policy 复制到 runtime
-> BehaviorProgramRuntimeAdvanceSystem 创建 BehaviorRequest
-> policy 复制到 request
-> BehaviorRequestGateSystemGroup
-> BehaviorRequestTagGateSystem 检查 BlockedByTags
-> 命中时写 BehaviorRequestTerminal(TagBlocked)
-> request-result lifecycle 后续统一产生 BehaviorResult
```

```text
BehaviorRuntime + BehaviorInterruptByTag
-> BehaviorRuntimeInterruptPolicySystem
-> 命中 observed tag 时创建 BehaviorControlRequest(Interrupt)
-> BehaviorControlRequestSystem 统一把 runtime 置为 Interrupted
```

Policy 系统只读取策略和 observed tag 视图，只能 gate request 或通过 `BehaviorControlRequest` 复用 runtime control 入口；不写 GameplayTag 权威事实，不创建 transient event，不创建 `BehaviorResult`，不直接销毁实体。Resolver declaration / strategy 遇到已 terminal request 会跳过，避免覆盖 policy gate 的 terminal 原因。

### Resolver

Resolver declaration / count reset 属于 Resolver 主阶段内部的 declaration validation，不是独立主层。

```text
BehaviorRequest
-> strategy marker / scope marker / edge filter marker
-> BehaviorResolverDeclarationCountResetSystem 重置声明计数
-> BehaviorResolverDeclarationValidationSystemGroup 由各声明系统累加 strategy / scope / edge filter count
-> BehaviorPropagationResolverSystem 校验声明
-> TargetScopedBody 或 IncidentEdgeScopedBody strategy system
-> 在同一个 request entity 上写 BehaviorResolveResult 和 resolver candidate buffer
```

Resolver 成功只代表“找到了候选对象”，不代表 request 成功，不创建 `BehaviorResult`，不恢复 runtime。声明计数重置和声明系统只负责校验 strategy / scope / edge filter 声明数量，不写权威事实。

Resolver 物理文件按职责拆分：

```text
Groups：声明阶段组和策略阶段组。
Declaration：计数重置、声明计数、声明校验、strategy / scope / edge filter 声明系统。
Declaration seam：BehaviorResolverContractWriter 只封装通用 marker / scope 写入。
Output：BehaviorResolverOutput 统一写 resolver output 和 terminal resolver failure。
Lookup：BodyMemberOwner<TScope> lookup、lookup result 和 edge filter helper。
Strategy/TargetScopedBody：target scoped body 抽象策略与 Rigid / Health concrete system。
Strategy/IncidentEdgeScopedBody：incident edge scoped body 抽象策略与 Rigid+Hard / Health+Health concrete system。
```

TargetScopedBody concrete system 当前把 request、target availability、`BodyMemberOwner<TScope>` 和 `BodyMember` 采样成 unmanaged snapshot，再通过 `[BurstCompile] IJob` 计算 resolve status、body 与 member output。job 不读取 `EntityManager`、不写 `BodyMember` / `BodyMemberOwner<TScope>` / `BodyDirtyTag<TScope>`；apply 阶段仍由 resolver system 通过 `BehaviorResolverOutput` 写 `BehaviorResolveResult`、`BehaviorResolvedBody` 和 `BehaviorResolvedMember`。

### Claim Candidate

Claim mapping 属于 Claim 主阶段内部的 candidate build stage，不是独立主层。

```text
BehaviorResolveResult(Succeeded)
-> BehaviorClaimCandidateBuildSystemGroup
-> test-only 或后续配置 mapper 可以先写 BehaviorClaimCandidate
-> BehaviorClaimCandidateSystem
-> 不从 BehaviorResolvedBody / BehaviorResolvedMember / BehaviorResolvedEdge 自动生成默认 candidate
-> 添加 BehaviorClaimCandidateGenerated
```

显式 mapper 可继续使用 v0 resource kind：

```text
ActionSlot(body)
MotionSlot(body) // 仅显式独占运动模式保留，Move / Push 默认不使用
CurrentGridCell(member 当前 GridPosition.Value，对应 ResourceCell，ResourceEntity = Entity.Null)
RotationSlot(member)
TagWrite(edge)
```

如果 request 声明了 claim 但 mapper 没产出任何 candidate：

```text
BehaviorClaimCandidateSystem
-> BehaviorRequestTerminal(ResultClassId = Rejected, ReasonId = ClaimFailed, Detail = NoClaimCandidate)
-> request-result lifecycle 后续统一产生 BehaviorResult
```

Claim Candidate 不选择 winner，不读或写 `BehaviorPlanConflictKey`，不做 motion / consequence resolve，不写权威事实，不创建 BehaviorResult，不恢复 runtime。

### Claim Arbitration v0

```text
BehaviorClaimCandidateGenerated(Tick = current tick)
-> BehaviorClaimArbitrationSystem
-> 按 ResourceKind + ResourceEntity + ResourceCell 聚合同一资源的 exclusive claim
-> priority 高者胜
-> priority 相同按 Actor / Owner / Anchor StableEntityId，缺失时用 candidate StableSortKey
-> StableSortKey 相同按 RequestId.RuntimeId.Value / LocalSequence tuple
-> winner 获得 BehaviorAcceptedClaimIntent buffer
-> loser 标记 BehaviorRequestTerminal(ResultClassId = Rejected, ReasonId = ArbitrationFailed, Detail = ResourceKey...)
```

仲裁只处理同 tick 已生成 candidate、未 terminal、未 arbitrated 的 request。不同资源 key 不互斥，可以并行通过。一个 request 如果任意资源 claim 输掉，会整体 rejected；当前不做部分通过、merge、queue、additive 或 motion plan 回溯。排序不依赖 ECS query 顺序或 `Entity.Index / Version` 作为最终 tie-break。

`BehaviorAcceptedClaimIntent` 仍是显式资源锁 winner 记录，不是后续行为后果求解 / Commit 的通用硬前置，不是权威事实。`ArbitrationFailed` 只标记 request terminal，最终 `BehaviorResult` 由 request-result lifecycle 创建。

Claim Arbitration 不读取 plan conflict key。目标格、写 `GridPosition`、MoveTarget 和已求解 effect 冲突由 Consequence Resolve 写 `BehaviorPlanConflictKey`，再由 Plan Arbitration 处理。
同 tick 多来源 movement 的合成不属于 Claim Arbitration。后续应通过 Movement Contribution Reducer 先合成 final GridDisplacement plan，再交给 Plan Arbitration 处理最终写事实冲突。

### Request / Result Lifecycle

```text
BehaviorRequest + BehaviorRequestTerminal
-> BehaviorRequestResultLifecycleSystem
-> BehaviorResult
-> BehaviorResultResolveSystem
-> waiting runtime 恢复或失败
-> BehaviorRequestResultRetirementSystem
-> consumed / closed request-result entity 收尾销毁
```

同 tick 新 request 立刻失败时，lifecycle 会把 ReadyTick 推到下一次可处理的 BehaviorVm tick，避免 request -> result -> resume -> request 的同 tick 递归闭环。

`BehaviorResultRuntimePolicy.Decide` 单点判断 Result / Runtime 关系：`TooEarly` 表示 ReadyTick 未到，`Deliver` 表示 runtime 正在等待同一个 request，`Close(reason)` 表示 RuntimeMissing / RuntimeTerminal / RuntimeNotWaiting / RequestMismatch。`BehaviorResultResolveSystem` 在 BehaviorVm 时机调用该决策表决定消费或关闭 result；`BehaviorRequestResultRetirementSystem` 在 Cleanup 时机调用同一决策表关闭孤儿 result，并继续直接销毁 consumed / closed entity，不接 DeferredDestroy。

## 设计边界

行为运行时、claim candidate 和 claim arbitration 可以写：

```text
BehaviorRuntime state
BehaviorWaitRequest
BehaviorWaitTick
BehaviorRequest
BehaviorRequestDeclaration
BehaviorTagPolicy / BehaviorGrantedTag / BehaviorBlockedByTag / BehaviorInterruptByTag / BehaviorRemovedTag
BehaviorTagPolicyObservedTag
BehaviorResolveResult
BehaviorResolvedBody / BehaviorResolvedMember / BehaviorResolvedEdge
BehaviorClaimCandidate
BehaviorClaimCandidateGenerated
BehaviorAcceptedClaimIntent
BehaviorClaimArbitrated
BehaviorConsequencePlan
BehaviorGridDisplacementEffect
BehaviorPlanConflictKey
BehaviorConsequencePlanGenerated
BehaviorConsequencePlanArbitrated
BehaviorRequestTerminal
BehaviorPresentationNodeView
```

不能直接写：

```text
GridPosition
TreeChild
GraphEdge
BodyMember
BodySourceTag<TScope>
BodyDirtyTag<TScope>
PendingDestroy
DestroyRequest
TransientEventWriter（除已批准的 Presentation bridge 只创建 presentation cue 外）
BehaviorResult
GameplayTag authoritative facts
```

`BehaviorPresentationNodeEmissionSystem` 是 Behavior / Service 到 Presentation 输入契约的发射系统。它只从 `GridPosition + GridPresenceTag + StableEntityId` 和 `EntityLifecycle.CanUse` 读取 public facts，在 source entity 上写 `BehaviorPresentationNodeView`，并在 source 不再符合条件时移除该 view。它不创建 presentation entity，不写 Domain 权威事实，不创建 `BehaviorResult`，也不恢复 runtime。

`BehaviorPresentationBodyMotionBridgeSystem` 是已批准的 Presentation bridge。它读取 commit 后的 `BehaviorCommitApplied + BehaviorGridDisplacementEffect` 和 blocked movement outcome，只创建 `PresentationBodyMotionCue` / member buffer 与 bridge 去重标记；它不改变 `GridPosition`、plan status、request terminal 或 `BehaviorResult`，也不让 Presentation 直接读取 movement reducer / solve / plan / commit 内部组件。

Commit 是当前行为链路中唯一已落地的 `GridPosition` 事实写入口。Runtime、request ready tick gate、declaration、resolver、claim candidate、claim arbitration、consequence resolve、plan arbitration、policy 和 request-result lifecycle 仍不得写 `GridPosition`。
Consequence Resolve 和 Plan Arbitration 只能写 plan / effect / conflict key / terminal 状态，把可提交事实留给 Commit。

GE / Effect 已作为 `Service/Gameplay/Effect` 独立路径落地，仍不属于 GA Runtime、Resolver、Claim 或 Plan Arbitration 的私有事实。Behavior Runtime 当前不写 `ActiveGameplayEffect`、不聚合 modifier、不管理 duration，也不自动从 GE 创建 BehaviorRequest；GE Trigger Adapter 只把 GE state / view 翻译成 `BehaviorStartRequest`，不跳过 VM，也不直接创建 `BehaviorRequest`。

`CurrentGridCell` candidate 只在显式 mapper 声明时读取 member 的现有 `GridPosition.Value` 表达当前 cell 坐标资源锁候选；cell 默认不是 entity，因此 `CurrentGridCell` 使用 `ResourceCell`，`ResourceEntity` 为 `Entity.Null`。它不代表目标格求解；真正目标格、push、rebound、多格移动和 blocker 检查属于后续行为后果求解。该阶段仍属于 Service / Behavior 内部规则求解，不是独立 Motion 层。

## 下一步

```text
1. Trace 后续 UI：当前 Trace v0 已解释 request / claim / consequence / commit / push-created 的成功或失败原因；后续如需完整 timeline，只能做只读 debug view。
2. 完整 GameplayTag / Effect 消费接入：用 `OwnedGameplayTag` / modifier aggregate 或后续权威 tag fact 替换当前 BehaviorTagPolicyObservedTag 测试视图。
3. MovementPermission / PushWeight：把 PushableTag 的最小 v1 语义扩展为完整推动权限和力量规则。
```

如果后续实现需要新增 EventBus、独立 result output entity、绕过 TickPipeline 的事实写入、绕过 EntityLifecycle 的销毁或让 Presentation 直接 resolver，必须先停下来补 OpenSpec。

## 测试清单

```text
BehaviorRuntime_StartsInRunningState
BehaviorResultRuntimePolicyTests
BehaviorStructuredTraceTests
BehaviorRuntime_MatchingResultResumesWaitingRuntime
BehaviorRuntime_DifferentResultIsIgnored
BehaviorRuntime_FailedResultRecordsLastResultAndResumesWaitingRuntime
BehaviorRuntime_RejectedResultRecordsLastResultAndResumesWaitingRuntime
BehaviorRuntime_BlockedResultRecordsLastResultAndResumesWaitingRuntime
BehaviorRuntime_TerminalStateIgnoresStaleResult
BehaviorRuntime_ResultWaitsWithoutBehaviorVmFlag
BehaviorRuntime_NotReadyResultWaitsForNextAuthorizedTick
BehaviorProgramRuntime_StackLivesOnRuntimeEntity
BehaviorProgramRuntime_RequestStepCreatesRequestAndWaits
BehaviorProgramRuntime_StartRequestUsesDefinitionId
BehaviorProgramRuntime_UnknownDefinitionIdDoesNotCreateRuntime
BehaviorProgramRuntime_GeneratedDefinitionBootstrapCreatesRuntimeDefinitions
BehaviorProgramRuntime_GeneratedDefinitionStartsByIdAndEmitsEnvelopeOnly
BehaviorProgramRuntime_GeneratedMoveTransfersRuntimeInputEquivalentToOldMoveEntry
BehaviorProgramRuntime_DoesNotTransferMoveInputToOtherRequestTypes
BehaviorProgramRuntime_GeneratedDefinitionBranchesExactAndAnyReasons
BehaviorProgramRuntime_GeneratedDefinitionCatalogStaysOutOfPipeline
GameplayEffectTriggerAdapter_CreatesStandardBehaviorStartRequest
GameplayEffectTriggerAdapter_DedupesDuplicateActiveEffectsSameTick
BehaviorProgramRuntime_HotPathDoesNotReadSourceConfigOrMovementInternals
BehaviorProgramRuntime_ResultClassIncludesStableInterruptedClass
BehaviorProgramRuntime_ResultResolveRecordsMatchingLastResult
BehaviorProgramRuntime_NonSucceededResultCanReturnToProgramBranch
BehaviorProgramRuntime_SucceededResultBranchesToConfiguredStep
BehaviorProgramRuntime_BlockedResultBranchesToFallbackStep
BehaviorProgramRuntime_RejectedResultBranchesToRecoveryStep
BehaviorProgramRuntime_BranchMatchesExactReasonBeforeAnyReason
BehaviorProgramRuntime_UnmatchedBranchUsesConfiguredDefaultTarget
BehaviorProgramRuntime_MissingLastResultFailsBranchByDefault
BehaviorProgramRuntime_OutOfRangeBranchTargetFailsSafely
BehaviorProgramRuntime_JumpUpdatesOnlyCurrentStackFrameStepIndex
BehaviorProgramRuntime_BranchLoopIsRuntimeBudgetBounded
BehaviorProgramRuntime_JumpLoopIsWorldBudgetBounded
BehaviorProgramRuntime_NonmatchingResultDoesNotPolluteNewRequestWait
BehaviorProgramRuntime_BranchAndJumpDoNotWriteWorldFactsDirectly
BehaviorDefinitionConfigWriter_CreatesRuntimeDefinitionFromGeneratedData
BehaviorDefinitionConfigWriter_ValidationReportsInvalidTargetsWithoutRuntimeWork
BehaviorProgramRuntime_ConfiguredDefinitionEmitsEnvelopeAndDoesNotWriteAuthorityFacts
BehaviorProgramRuntime_PushRequestCreatedBranchDoesNotEmitDuplicatePushRequest
BehaviorServiceModularContract_RuntimeRequestReachesDeclarationResolverClaimAndArbitrationSameTick
BehaviorServiceModularContract_RequestDeclarationAddsResolverAndClaimDeclarations
BehaviorServiceModularContract_TestOnlyResolverAndMapperFlowThroughExistingArbitration
BehaviorServiceModularContract_TestOnlyClaimMapperLoserUsesLifecycle
BehaviorServiceModularContract_PrimaryStageOrderIsPreserved
BehaviorProgramRuntime_InterruptSetsInterrupted
BehaviorRequestLifecycle_TerminalFailureEmitsFinalResult
BehaviorRequestLifecycle_ClaimFailedEmitsFinalResult
BehaviorRequestLifecycle_CleansOnlyAfterResultIsConsumed
BehaviorRequestLifecycle_RetirementClosesTerminalRuntimeResult
BehaviorRequestLifecycle_DoesNotWriteWorldFactsDirectly
BehaviorPropagationResolver_TargetScopedBody_ResolvesRigidBody
BehaviorResolverContractWriter_TargetScopedBodyWritesDeclarationMarkersOnly
BehaviorPropagationResolver_IncidentEdgeScopedBody_UsesSelectedHardEdgeFilter
BehaviorPropagationResolver_MissingStrategyFailsDeterministically
BehaviorPropagationResolver_DoesNotWriteWorldFactsDirectly
BehaviorClaimCandidate_ResolvedBodyDoesNotCreateDefaultActionOrMotionSlots
BehaviorClaimCandidate_ResolvedMemberDoesNotCreateDefaultCurrentGridCellOrRotationSlots
BehaviorClaimCandidate_CurrentGridCellCandidateUsesCurrentCellOnlyNotPlanConflict
BehaviorClaimCandidate_ResolvedEdgeDoesNotCreateDefaultTagWrite
BehaviorClaimCandidate_PreservesExplicitCandidates
BehaviorClaimCandidate_NoExplicitClaimDoesNotMarkClaimFailed
BehaviorClaimCandidate_EmptyExplicitClaimBufferMarksClaimFailed
BehaviorClaimCandidate_DoesNotChooseArbitrationWinner
BehaviorClaimCandidate_DoesNotWriteWorldFactsDirectly
BehaviorClaimCandidate_WaitsWithoutBehaviorVmFlag
BehaviorClaimCandidate_UsesPriorityNotLegacyPayload
BehaviorClaimArbitration_AllowsNonConflictingClaims
BehaviorClaimArbitration_ConflictingActionSlotSelectsWinnerAndRejectsLoser
BehaviorClaimArbitration_ConflictingMotionSlotSelectsWinnerAndRejectsLoser
BehaviorClaimArbitration_PriorityTieBreakPrefersHigherPriority
BehaviorClaimArbitration_StableEntityIdTieBreakPrefersLowerActorId
BehaviorClaimArbitration_RequestIdTieBreakPrefersLowerValue
BehaviorClaimArbitration_LoserEntersRequestResultLifecycle
BehaviorClaimArbitration_DoesNotWriteWorldFactsDirectly
BehaviorConsequencePlan_DataExpressesMultiEffectRequestPlan
BehaviorConsequencePlan_RequestWithoutAcceptedIntentCanGeneratePlan
BehaviorConsequencePlan_RigidBodyDisplacementCreatesEffectPerMember
BehaviorConsequencePlan_OwnOldCellDoesNotBlockRigidDisplacement
BehaviorConsequencePlan_ExternalBlockerMarksBlockedTerminal
BehaviorConsequencePlan_MissingDirectionMarksFailedTerminal
BehaviorConsequencePlan_MissingMemberGridPositionMarksFailedTerminal
BehaviorConsequencePlan_ArbitrationAcceptsNonConflictingPlans
BehaviorConsequencePlan_SameTargetConflictSelectsDeterministicWinner
BehaviorConsequencePlan_SameTargetCellConflictSelectsStableWinner
BehaviorConsequencePlan_MoveTargetConflictSelectsDeterministicWinner
BehaviorConsequencePlan_ArbitrationUsesConflictKeysNotEffectGuessing
BehaviorConsequencePlan_ArbitrationIgnoresRawMovementContributions
BehaviorConsequencePlan_SameRequestMultiplePlansRejectsRequest
BehaviorConsequencePlan_LoserUsesRequestResultLifecycle
BehaviorConsequencePlan_CommitWritesMultiMemberGridPosition
BehaviorConsequencePlan_ResolveAndArbitrationDoNotWriteAuthorityFacts
BehaviorCommit_WritesAcceptedPlanEffectsAtomicallyAndMarksApplied
BehaviorCommit_SuccessUsesLifecycleAndDoesNotResumeRuntimeDirectly
BehaviorCommit_MissingCommitFlagKeepsPlanAndFactsUnchanged
BehaviorCommit_DoesNotRequireBehaviorVmFlag
BehaviorCommit_AcceptedIntentWithoutPlanDoesNotInferFacts
BehaviorCommit_ProposedPlanDoesNotCommit
BehaviorCommit_RejectedPlanDoesNotCommit
BehaviorCommit_AcceptedPlanWithoutPlanArbitrationDoesNotCommit
BehaviorCommit_AcceptedPlanDoesNotRequireAcceptedIntent
BehaviorCommit_TargetPendingDestroyFailsWithoutWritingFacts
BehaviorCommit_MissingGridPositionFailsWithoutWritingFacts
BehaviorCommit_SourceCellMismatchFailsWithoutWritingFacts
BehaviorCommit_PlanTickMismatchFailsWithoutWritingFacts
BehaviorCommit_TerminalRequestIsNotOverwritten
BehaviorCommit_SameRequestMultipleAcceptedPlansFailDeterministically
BehaviorCommit_MultiEffectPlanWritesNoPartialFactOnFailure
BehaviorCommit_DoesNotWriteUnrelatedAuthorityFacts
BehaviorTagPolicy_VocabularyBuffersStaySeparate
BehaviorTagPolicy_DefinitionPolicyCopiesToRuntimeAndRequest
BehaviorTagPolicy_BlockedTagMarksRequestTerminalBeforeResolver
BehaviorTagPolicy_BlockedRequestUsesRequestResultLifecycle
BehaviorTagPolicy_InterruptTagDrivesControlRequest
BehaviorTagPolicy_RemovedTagIsRecordedOnly
BehaviorTagPolicy_GrantedTagDoesNotWriteAuthoritativeFacts
BehaviorTagPolicy_DoesNotWriteWorldFactsDirectly
BehaviorPresentationNodeEmission_CreatesNodeViewFromGridPresenceEntity
BehaviorPresentationNodeEmission_UpdatesNodeViewWhenGridPositionChanges
BehaviorPresentationNodeEmission_SkipsEntityWithoutGridPresenceTag
BehaviorPresentationNodeEmission_SkipsEntityWithoutStableEntityId
BehaviorPresentationNodeEmission_SkipsPendingDestroyEntity
BehaviorPresentationNodeEmission_RemovesViewWhenEntityNoLongerEligible
BehaviorPresentationNodeEmission_WaitsWithoutAuthorizedTickFlag
BehaviorPresentationNodeEmission_DoesNotWriteDomainFacts
PresentationMaterialization_ConsumesEmittedNodeView
PresentationBodyAnimationTests
```

## 手动端到端验证

```text
1. 运行 Unity EditMode 测试 `BehaviorProgramRuntimeFoundationTests`、`BehaviorRuntimeKernelTests` 和 `BehaviorRequestLifecycleTests`。
2. 配置一个 BehaviorDefinition：WaitRequest -> BranchOnLastResult -> Finish / PushRequest / Fail 等分支 step。
3. 给 definition 添加 `BehaviorResultTransition`，至少覆盖 `Succeeded -> Finish`、`Blocked -> Push step`、`Rejected -> Fail`、`Failed -> Fail`；transition 必须显式使用 `ReasonMatchMode = Exact / Any`。
4. 让 runtime 执行 WaitRequest，确认只创建 BehaviorRequest，不写 GridPosition / TreeChild / GraphEdge / BodyMember / PendingDestroy / GameplayTag。
5. 分别创建 matching `BehaviorResult`，设置不同 `ClassId` 和 `ReasonId`，推进 BehaviorVm tick。
6. 确认 `BehaviorResultResolveSystem` 只记录 `BehaviorLastResult`、消费 result，并让 runtime 回到 Running 或 WaitingForTick。
7. 再推进 Program Runtime，确认 `BranchOnLastResult` 按 ResultClassId / ReasonMatchMode / ReasonId 跳到配置 step；Any reason 由显式 match mode 表达，不依赖 `ReasonId = 0`。
8. 配置 `ResultContinuationDelayTicks = 3`，确认 matching result ready 并消费后，runtime 进入 `WaitingForTick`，直到 currentTick + 3 才继续。
9. 配置越界 NextStepIndex，确认 runtime 进入 Failed，且没有写任何权威世界事实。
10. 配置 Branch / Jump 自循环，确认 runtime 级和 world 级 step budget 会截断同 tick 推进。
11. 投递不同 RequestId 的旧 result，确认不会覆盖新 request wait 的 `BehaviorLastResult`。
12. 确认 resolver、claim candidate、claim arbitration、consequence resolve、commit 和 Presentation 都不需要知道 GA 下一步 step。
13. 运行 Unity EditMode 测试 `BehaviorConsequencePlanTests` 和 `BehaviorCommitTests`。
14. 创建已带 `BehaviorConsequencePlan(Status=Accepted)`、`BehaviorConsequencePlanArbitrated` 与 `BehaviorGridDisplacementEffect` 的 request，推进 Commit tick，确认 target `GridPosition` 改变，request 进入 `BehaviorRequestTerminal(Succeeded)`。
15. 推进 BehaviorVm 授权的 request-result lifecycle，确认生成 `BehaviorResult(Succeeded)`，Commit 没有直接恢复 runtime。
16. 创建缺少 `BehaviorConsequencePlanArbitrated` 的 request + accepted plan，推进 Commit tick，确认 target `GridPosition` 不变，request 不被提交。
17. 确认除 Commit v0 的显式计划外，Runtime、resolver、claim candidate、claim arbitration、policy、request-result lifecycle 和 Presentation 都不写 `GridPosition`。
18. 确认 Commit 不写 TreeChild / GraphEdge / BodyMember / PendingDestroy / DestroyRequest / GameplayTag，也不创建 transient event 或 Presentation cue。
19. 创建带 GridPosition + GridPresenceTag + StableEntityId 的 source entity，推进 ActiveGameplay / Commit / Cleanup 授权 tick，确认 BehaviorPresentationNodeEmissionSystem 在 source entity 上写 BehaviorPresentationNodeView。
20. 推进 PresentationMaterializationSystem，确认 Presentation 只消费该 view 和 prefab catalog。
21. 修改 GridPosition 后再次推进授权 tick，确认 view 和 presentation transform 更新。
22. 移除 GridPresenceTag 或让 source PendingDestroy，确认 view 被移除且没有写 GridPosition / TreeChild / GraphEdge / BodyMember / DestroyRequest / BehaviorResult。
```


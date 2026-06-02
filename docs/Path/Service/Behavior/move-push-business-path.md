# Move / Push 业务路径

## 目的

Move / Push v1 是当前 Behavior Service 的第一条可手动端到端验证业务链路。当前手动入口是 Runtime World Editor 和 Debug PlayerControl：Runtime World Editor 放置 `Actor / PushBox / Wall` 并提供按钮 / inspection；Debug PlayerControl 通过 `PlayerControllerBodySource` 收集所有被标记的受控 Actor，用方向键或 WASD 为每个可用 Actor 启动配置行为 `尝试移动`，并可选自动发一个 Full Tick。配置 VM 随后发出标准 `BehaviorRequest(Move)`，Move / Push 下游仍走原有 declaration、resolver、Movement Reducer、Plan Arbitration、Commit 和 Result Lifecycle。

它验证：

```text
MoveRequest / PushRequest 都是标准 BehaviorRequest
真实玩家 / 调试入口只创建 BehaviorStartRequest(尝试移动)，不直接创建 MoveRequest
Request/Core 只保存通用 envelope / gate / stage filter
Modules/Movement/MovePush/Request 保存 Move / Push request type、PushRequest input、dedupe 和 causality
Move / Push declaration 只写 request declaration、direction input 和 resolver contract
Move / Push declaration 通过 BehaviorResolverContractWriter 写 target-scoped rigid body resolver contract
PlayerControllerBodySource 只决定哪些 Actor 响应玩家输入，不创建第二套 movement path
Move / Push consequence producer 只产出 Movement contribution
Move / Push contribution 会标记为可驱动 linked follow，但 Move / Push 本身不决定 relation 连通组件整体平移
Movement Core 聚合并求解 movement outcome
CanMove outcome 生成当前 request 的 GridDisplacement plan 和 source association
BlockedByPushable outcome 由 MovePush handler 创建后续 ready tick PushRequest
Commit 仍是 GridPosition 的唯一权威写入口
Presentation bridge 只把 commit 成功和 blocked outcome 投影为 Body translate / rebound cue
```
该路径不实现同 tick `AtomicPushChain`，不实现 `PushBackfill`，Move / Push 业务系统本身不直接消费 concrete GE spec、正式 tile、MovementPermission 或 push weight，也不新增 EventBus、独立 Motion 层或 Commit 旁路。GE port 可以先通过 Gameplay RigidBody relation adapter 形成标准 `Body<RigidBodyScopeTag>`，之后 Move / Push 只把它当作普通 Body 处理；pushable / translation locked 只通过 MovementCapabilityQuery 读取。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Core/Components/BehaviorRequestComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Core/Systems/BehaviorRequestReadyTickGateSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Components/BehaviorConsequenceReadyComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Systems/BehaviorConsequenceRequestReadySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Systems/BehaviorConsequenceWriters.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/Components/BehaviorTraceComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/BehaviorTraceWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/BehaviorRequestTerminalWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Declaration/BehaviorResolverContractWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Components/BehaviorMovePushRequestComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Systems/BehaviorMovePushRequestDeclarationSystems.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/Components/MovementSemanticCompatibilityComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/MovementCapabilityQuery.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/Tags/MovementGameplayTags.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Components/BehaviorRuleInputComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Components/BehaviorMovementComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Systems/BehaviorMovementContributionReducerSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementSolveSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementPlanBuildSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushMovementContributionSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushBlockedByPushableSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/Components/BehaviorPlanComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/Systems/BehaviorPlanArbitrationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Components/BehaviorMovementGridPlanComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementGridPlanWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorGridPositionCommitSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Components/BehaviorPresentationBodyMotionBridgeComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorPresentationBodyMotionBridgeSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Animation/Components/PresentationBodyAnimationComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Animation/Systems/PresentationBodyAnimationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Components/DebugPlayerInputComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlayerControl.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorMovePushTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorStructuredTraceTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/PresentationBodyAnimationTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlayerControlTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Move / Push 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Move / Push 当前代码路径遵守 AOT 四层目录布局，并把 Pipeline/Request/Core、Modules/Movement/MovePush/Request、Modules/Movement/Semantics、Modules/Movement/Core、Modules/Movement/Grid 和 Presentation debug input 分开。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：ready tick gate、declaration、movement contribution、aggregation、solve、plan build、blocked handler 和 plan arbitration 只在 BehaviorVm 授权下处理；Commit 只在 Commit 授权下写 GridPosition。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Move / Push 通过 EntityLifecycle.CanUse 跳过 PendingDestroy / 不可用 body、member、push subject 和 blocker，不直接创建 DestroyRequest 或 PendingDestroy。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Move / Push ready tick 链路不创建 transient event 或 EventBus；push-created、blocked、failed、neutralized、unresolved 和 causality 使用 request 组件、terminal detail 与 request-owned Trace 表达。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Move / Push 通过 TargetScopedBody + RigidBodyScopeTag 把 actor / push subject 解析为作用 Body 与成员，再进入 Movement contribution / aggregation / plan / commit。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Movement Solve 读取 GridPosition 和 GridSpatialIndex blocker 快照判断空格与 blocker；pushability 只通过 MovementCapabilityQuery 判断，downstream push 到 ready tick 时重新读取当前 GridPosition / GridSpatialIndex。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：真实 Move 入口通过 `BehaviorStartRequest(尝试移动)` 进入 Program Runtime；Program Runtime 只创建标准 BehaviorRequest envelope，MovePush 模块 adapter 负责把 `MoveDirection` 等运行时 typed input 转交给匹配的 Move request，后续复用 request gate、declaration、resolver、可选显式 claim、terminal 和 request-result lifecycle 契约；默认不通过 MotionSlot claim 合成或剔除运动来源。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Move / Push 通过 Movement Contribution Reducer 完成同 tick movement contribution 聚合、blocker solve、CanMove plan build 和 BlockedByPushable outcome handling。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Move / Push 的 CanMove outcome 复用当前 final plan / effect / conflict key 契约；downstream push 位移不写入当前 request plan。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Move / Push 的真实 GridPosition 写入只通过 accepted GridDisplacement plan 进入 Behavior Commit。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Move / Push 只写 Trace 解释 declaration、contribution 和 push-created 关联；downstream PushRequest 仍由 MovePush handler 创建。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Move / Push 当前不消费 GE；后续 MovementPermission / PushWeight 只能读取 GE 派生视图，不建立第二套 movement path。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：Move / Push 通过 MovementCapabilityQuery 间接读取 `Movement.Pushable` 和 `Movement.TranslationLocked`，不直接比较 GE spec id。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：GE port 组合体 E2E 验证依赖 RigidBody relation adapter 先通过 `HardEdgeTag` 落地标准 Rigid Body，Move / Push 后续只读 Body / Grid 事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Move / Push 的表现反馈只通过 BehaviorPresentationBodyMotionBridgeSystem 投影 PresentationBodyMotionCue，不让 Presentation 直接读取 movement reducer / solve / plan / commit 内部状态。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Behavior Structured Trace 依赖 Move / Push 的 request type、push input、dedupe、causality 和 push-created terminal 契约。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-forced-adjacency-constraint-path.md：Forced Adjacency Constraint 依赖 Move / Push producer 写标准 movement contribution；Move / Push 不直接实现强制相邻约束跟随，也不把该 relation 当刚体平移路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 的 `Move selected`、Full Tick 和 request inspection 用于最小手动验证 Move / Push v1；真实入口只启动 `尝试移动` 行为。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\debug-player-control-path.md：Debug PlayerControl 为每个被标记的可用 Actor 启动 `尝试移动` 行为，并携带运行时 `MoveDirection`，Move / Push 结果仍由业务链路产生。

## 当前流程

```text
真实入口
-> Runtime World Editor / Debug PlayerControl
-> BehaviorStartRequest(DefinitionId = 尝试移动)
-> BehaviorRuntimeRequestInputTarget(RequestTypeId = Move, Target = Actor)
-> MoveDirection（运行时输入，不进 Excel 静态配置）
-> Full Tick 的 BehaviorVm 阶段
-> BehaviorMovePushStartInputTransferSystem 把 MoveDirection 复制到 runtime
-> BehaviorProgramRuntimeAdvanceSystem 执行 WaitRequest(移动请求)
-> 标准 BehaviorRequest(Move)
-> BehaviorMovePushRequestInputTransferSystem 把 runtime 上的 MoveDirection 复制到 Move request
```

```text
Move 到空格
-> BehaviorRequest(Move)
-> Modules/Movement/MovePush/Request declaration 添加 direction
-> 通过 BehaviorResolverContractWriter.RequireTargetScopedBody<RigidBodyScopeTag> 添加 resolver contract
-> resolver 输出 rigid body / member
-> BehaviorConsequenceRequestReadySystem 写当前 tick 的 BehaviorConsequenceReady
-> MovePush contribution producer 写 Movement contribution
-> Move contribution 的 `BehaviorMovementContributionLinkMode = DrivesLinkedMovement`
-> Movement Contribution Reducer 聚合当前 Body / tick 的 movement contribution
-> Movement Solve 读取 GridSpatialIndex，目标格无外部 blocker
-> Movement Plan Build 生成当前 request 的 BehaviorConsequencePlan + BehaviorGridDisplacementEffect + BehaviorPlanConflictKey
-> plan arbitration accepted
-> Commit 写 actor / body member 的 GridPosition
-> Presentation bridge 从 applied GridDisplacement effect 按位移方向投影 Translate cue
-> Presentation Body animation root 按 cue 播放同方向成员平移，混合方向会拆成多个 root
```

```text
Move 命中 PushBox
-> Movement Solve 通过 MovementCapabilityQuery 判定 blocker 可推动
-> Core 只写 BehaviorMovementSolveOutcome(BlockedByPushable)
-> MovePush blocked-by-pushable handler 创建标准 BehaviorRequest(Push)
-> 添加 BehaviorRequestReadyTick(当前 tick + 1)
-> 添加 BehaviorPushRequestInput / BehaviorPushRequestDedupeKey / BehaviorPushCausalitySample
-> source request 与 downstream PushRequest 互相追加 related Trace
-> 当前 MoveRequest 通过 BehaviorRequestTerminalWriter.TryMark 终止为 Succeeded / PushRequestCreated
-> 当前 MoveRequest 不写 downstream displacement plan
-> Presentation bridge 从 BlockedByPushable outcome 投影 source Body Rebound cue
-> Rebound 只前探回原点，不改变 source GridPosition
```

```text
Move 命中 Wall / 非 Pushable blocker
-> Movement Solve 写 BlockedByObstacle outcome
-> source request blocked terminal
-> Presentation bridge 投影 source Body Rebound cue
-> Rebound 只写 presentation transform / ownership，不写 GridPosition
```

```text
Push 到 ready tick 后
-> request gate 放行
-> push declaration 写 direction，并通过 BehaviorResolverContractWriter 写 target-scoped rigid body resolver contract
-> BehaviorConsequenceRequestReadySystem 统一标记 ConsequenceReady
-> MovePush contribution producer 写 `BehaviorMovementContributionLinkMode.DrivesLinkedMovement`
-> resolver / movement contribution / aggregation / solve / plan / commit 按当前事实重新处理 push subject
```

GE port 组合体移动：

```text
Gameplay RigidBody relation adapter 生成 HardEdge
-> Rigid Body lifecycle 合并 Body<RigidBodyScopeTag>
-> MoveRequest 通过 TargetScopedBody resolver 命中组合 Body
-> Movement contribution / solve / plan / commit 按 BodyMember 移动所有成员
-> Move / Push 不读取 concrete GE spec id，也不创建第二套 movement path
```

movement tag 语义只通过 MovementCapabilityQuery 进入：

```text
Movement.Pushable 或旧 PushableTag
-> MovementCapabilityQuery.CanBePushed
-> Movement Solve 写 BlockedByPushable outcome
-> MovePush blocked-by-pushable handler 创建 ready tick PushRequest
```

```text
Movement.TranslationLocked
-> MovementCapabilityQuery.CanTranslate(body)
-> Movement Solve 阻止整个 Body 平移
-> 不 revoke BodySource、不删除 HardEdge、不拆 Body
```

Move / Push request 输入归属于 `Modules/Movement/MovePush/Request/Components`，其中 `GridDirection` / `MoveDirection` 只作为本次运行时 typed input。真实入口先把 `MoveDirection` 挂在 `BehaviorStartRequest` carrier 上；`BehaviorStartRequestSystem` 创建 runtime 后不理解该具体类型，只留下 `BehaviorRuntimeInputCarrier`；MovePush input transfer adapter 在 `BehaviorRuntimeStartInputTransferSystemGroup` 和 `BehaviorRuntimeRequestInputTransferSystemGroup` 中把它转交到 runtime 与标准 `BehaviorRequest(Move)`。方向不写入 `BehaviorDefinition` / `BehaviorProgramStep` / Excel 配置表。legacy `PushableTag` 归属于 `Modules/Movement/Semantics/Components`，只作为 MovementCapabilityQuery 迁移期兼容事实；`PlayerControllerBodySource` 归属于 Presentation debug input，只决定 Debug PlayerControl 读哪些 Actor，不进入 Relation Body source。

Move / Push 业务代码不比较 `GameplayEffectSpecId`，也不直接遍历 concrete relation tag catalog。GE 只先通过 Gameplay RigidBody relation adapter 影响标准 Relation facts，或通过 MovementCapabilityQuery 暴露运动语义。

Move / Push 的具体 consequence 系统只挂统一 Consequence 子阶段：

```text
BehaviorConsequenceInputSystemGroup
-> BehaviorConsequenceRequestReadySystem
-> BehaviorMovePushMovementContributionSystem

BehaviorConsequenceReduceSystemGroup
-> BehaviorMovementContributionReducerSystem

BehaviorConsequenceRuleSystemGroup
-> BehaviorMovementSolveSystem

BehaviorConsequencePlanBuildSystemGroup
-> BehaviorMovementPlanBuildSystem

BehaviorConsequenceDownstreamRequestSystemGroup
-> BehaviorMovePushBlockedByPushableSystem
```

`BehaviorMovePushMovementContributionSystem` 必须读取当前 tick 的 `BehaviorConsequenceReady`。Move / Push 不直接把具体系统挂到 `BehaviorConsequenceResolveSystemGroup` 根组，也不自建 request gate / event queue。

`BehaviorMovePushMovementContributionSystem` 负责在通用 contribution 上写入 linked movement 标记：

```text
MoveRequest -> BehaviorMovementContributionLinkMode.DrivesLinkedMovement
PushRequest -> BehaviorMovementContributionLinkMode.DrivesLinkedMovement
```

这个标记只说明 downstream relation material 可以消费该 Body movement 做跟随传播。Forced Adjacency Constraint 只读取 `BehaviorMovementContributionLinkMode`、moving Body 的 `BodyMember` 快照和已经落地的 `ForcedAdjacencyConstraintEdgeTag`，不直接读取 MovePush request type；因此玩家 Move / Push 都可以驱动强制相邻约束 connected component 中任一 Body，让相邻 Body 按旧格传递、侧向携带或 simple cycle fallback 规则追加 movement contribution。普通链和分叉不会由 Move / Push 直接变成组合刚体式整体平移；simple cycle root 朝非相邻旧格方向移动时，是否整体平移由 Forced Adjacency Constraint 的 cycle 规则决定。强制相邻约束 endpoint 同时是 `PushableTag` 或 `Movement.Pushable` 时，Pushable 只负责让外部推动通过标准 MovePush ready tick 链产生 Push contribution；强制相邻约束在 Movement Solve 后、Movement Plan Build 前校验 `CanMove` 触达 edge 的最终距离必须为 1。若 Move / Push 先被 pushable blocker 阻挡，MovePush blocked-by-pushable handler 仍先创建 downstream `PushRequest`，距离校验不能抢先把原始 source request 终止成 `ForcedAdjacencyInvalidCorrection`。非法中段 push、冲突 push 或会破坏最终距离的 movement 不允许部分提交。

DOTS hot path 改造后，Move / Push 仍只负责两个具体业务点：

```text
MovePush declaration / producer -> 写 BehaviorGridDisplacementInput 与 BehaviorMovementContribution
MovePush blocked-by-pushable handler -> 根据 Movement Core 的 BlockedByPushable outcome 创建 ready tick PushRequest
```

Movement contribution 的 reduction、blocker solve、plan draft 由 Movement Core / Grid 的 collect-decide-apply 边界处理。MovePush 不直接访问这些 decider 的内部 snapshot，也不新增 Motion path、EventBus 或 private Commit。

同 Body 同 tick 多 movement source：

```text
同向 contribution -> 合成一个 final movement plan，source terminal 等待 Plan Arbitration / Commit 最终结果
反向 contribution -> neutralized，不生成 plan，所有 source terminal
垂直轴同时存在 -> unresolved，不生成 diagonal 或 query-order winner，所有 source terminal
```

## 与 Request/Core 的关系

`Request/Core` 只保存：

```text
BehaviorRequestId
BehaviorRequestTypeId
BehaviorRequest
BehaviorRequestDeclaration
BehaviorRequestReadyTick
BehaviorRequestWaitingForReadyTick
BehaviorRequestStageFilter
```

`Request/Core` 不保存 MovePush request type、PushRequest input、dedupe、causality，也不放 Move / Push declaration system。

MovePush 是 `Modules/Movement/MovePush` 下的 concrete module adapter，不是 Behavior 主管线。`Request`、`Consequence` 等子目录只描述它挂入共享 stage 的位置；MovePush 不能创建自己的 request gate、Resolver、Commit、ResultLifecycle、TickPipeline 或 EventBus。通用 resolver contract helper 放在 `Pipeline/Resolver`，但 helper 保持业务无关，不能反向引用 MovePush request type 或 typed input。

## 与 Claim 的关系

Claim 仍只处理“能否占用显式独占执行资源”的资源锁。Move / Push v1 默认不需要 `MotionSlot` 或 `CurrentGridCell` claim 才能进入 Movement Contribution Reducer。

目标格最终占用、写 `GridPosition`、MoveTarget 冲突仍由 final plan 的 conflict key 表达，再交给 Plan Arbitration。Movement contribution 的合成 / 抵消 / unresolved 由 Movement Contribution Reducer 处理。

## 与 Result 的关系

每个 request 只产生自己的最终 `BehaviorResult`。

```text
MoveRequest 产生 PushRequest
MoveRequest 的 Result 不等于 PushRequest 的 Result
PushRequest 后续失败，不自动回滚 MoveRequest
```

同 Body 同 tick 多个同向 Move / Push source 合成一个 final movement plan 时，非代表 source 不在 plan build 阶段提前成功；Plan Arbitration rejected 或 Commit success / failed 会通过 `BehaviorConsequencePlanSource` 把最终 terminal 传播给所有 associated source。`BlockedByPushable` 是 MovePush downstream request 路径，仍以 `Succeeded / PushRequestCreated` 终结原 source，并且不等待 downstream PushRequest 成败。

`PushRequestCreated` 是 MovePush-owned `ResultReasonId`，当前由 `BehaviorMovePushResultReasons.PushRequestCreated` 表达，数字值来自 `IdRegistry` 中 `推动请求已创建 = 9`。Pipeline common 的 `BehaviorResultReasons` 不再声明这个业务原因；request-result lifecycle 只透传数字 `BehaviorResultReasonId`，不需要认识 MovePush 的具体 reason 名称。

第一版配置驱动边界保留 MovePush 自动 downstream push ownership。VM 配置可以观察 `PushRequestCreated` result 并跳到后续 step，但不能在同一 ownership 模式下再次发等价 `PushRequest`。如果未来要让 VM 显式 `Push` step 成为 downstream request owner，必须先通过 OpenSpec 明确禁用或改造当前自动 propagation。

如果某个行为程序想等待下游 push 结果，需要显式的 wait-child-request / causality join 语义；这不是第一版默认。

## 当前未实现

```text
AtomicPushChain
PushBackfill
Conveyor / Wind / Rooted 的正式 movement producer
GE 派生 MovementPermission / PushWeight 规则读取
PushWeight / MovementPermission
完整 timeline trace UI
source request 等待 downstream request 成败
movement contribution buffer 长期压缩
```

## 测试清单

```text
MovePushRequestDataUsesStableTypesAndExplicitPushMetadata
BehaviorStructuredTraceTests
MovePushDeclarationSystemsDoNotProduceConsequencesOrAuthorityFacts
MovePushDeclarationUsesSharedResolverContractWriter
MovePushProducerCreatesMovementContributionsWithoutFinalPlan
ForcedAdjacencyConstraint_PushableEndpointPushMovesChainAndKeepsDistanceOne
ForcedAdjacencyConstraint_PushContributionOnMiddleCannotSeparateConnectedBodies
ForcedAdjacencyConstraint_ConflictingPushableEndpointMoveFailsBothRequests
DiagonalMoveDirectionFailsWithoutContribution
MovePushInputTransferAdapterDoesNotProduceConsequencesOrAuthorityFacts
BehaviorProgramRuntime_HotPathDoesNotReferenceMoveDirection
ReadyTickGateRequiresBehaviorVmAndDoesNotReopenTerminalRequest
CommitDoesNotConsumeReadyTickCausalityOrDedupeData
MoveIntoEmptyCellCreatesPlanAndCommitMovesActor
MoveIntoNonPushableBlockerIsBlocked
MoveIntoPushableBlockerCreatesReadyPushWithoutDownstreamPlan
FuturePushWaitsUntilReadyTickAndThenPassesGate
ReadyPushRunsThroughPipelineAndCommitsItsOwnMove
PushIntoNonPushableBlockerIsBlocked
PushIntoPushableBlockerCreatesNextReadyPush
DownstreamPushUsesCurrentReadyTickFacts
DownstreamBlockedDoesNotRollbackUpstreamPushCreatedSuccess
SameTickPushChainDoesNotMoveIntoUncommittedMovingBodyCell
EquivalentDownstreamPushRequestsAreDeduplicatedButOpposingDirectionsAreNotCancelled
SameBodySameTickSameDirectionContributionsCreateOnePlanAndCommitCompletesSources
SameBodyOpposingContributionsNeutralizeWithoutPlan
SameBodyPerpendicularContributionsAreUnresolvedWithoutDiagonalWinner
MovementCorePushableOutcomeDoesNotCreatePushRequestUntilMovePushHandlerRuns
MovementReductionDecider_ReducesSameDirectionAndSelectsRepresentative
MovementSolveDecider_UsesSampledBlockerSemantics
BehaviorMovementPlanDraftBuilder_CreatesEffectsAndSourcesWithoutWritingEcs
PresentationBodyAnimationTests
RequestCoreFolderDoesNotContainMovePushSpecificImplementation
MovementCoreFolderDoesNotContainMovePushSpecificImplementation
ConsequenceResolveGroupOrdersMovementProducerReducerSolveAndHandlers
ModulesDoNotAttachConcreteSystemsDirectlyToConsequenceRoot
MovePushSystemsAttachOnlyToApprovedSharedStages
MovePushProducerRequiresUnifiedConsequenceReadyInput
GateAndConsequenceDoNotWriteAuthorityFacts
MovePushDebugPlaytestTests
ConfiguredMoveWithoutRuntimeDirectionUsesExistingMissingInputLifecycle
RuntimeWorldEditorTests
MovePushDebugPlayerControlTests
GameplayRigidBodyRelationAdapterCompositeMovesTogetherThroughStandardMovePushPipeline
GameplayRigidBodyRelationAdapterCompositeMoveBlockedByWall
MovementPushableTagAndLegacyPushableBothCreatePushableOutcome
MovementTranslationLockedMemberBlocksWholeRigidBodyMovement
```

## 手动端到端验证

```text
1. 运行 `DG Entity/Debug/Setup Move Push Playtest`。
2. Play `BootStrap` 进入 `MovePushDebug`。
3. Runtime World Editor 放 `Actor(0,0)` 和 `PushBox(1,0)`。
4. 选中 Actor 点 `Move Right`，确认只创建 `BehaviorStartRequest(尝试移动)`，不直接创建 MoveRequest，Actor / PushBox 不移动。
5. 点 `Full Tick` 一次，确认 VM 发出标准 MoveRequest，MoveRequest terminal 为 `PushRequestCreated`，出现 PushRequest，Actor 和 PushBox 仍不动。
6. 再点 `Full Tick` 一次，确认 PushBox 到 `(2,0)`，Actor 仍在 `(0,0)`。
7. 把 PushBox 换成 `Wall(1,0)`，确认 MoveRequest blocked。
8. Actor 前方留空，确认 Full Tick 后 Actor 到 `(1,0)`。
9. 用测试或调试入口制造同 tick 同 Body 两个同向 movement source，确认只生成一个 plan，且 plan build 后两个 source 尚未提前 succeeded。
10. 推进 Commit 后确认两个 source 都 succeeded，并由 request-result lifecycle 生成各自 `BehaviorResult`。
11. 制造同 tick 同 Body 反向 movement source，确认没有位移且 request detail 为 `MovementNeutralized`。
12. 给相邻 Actor / PushBox 施加 `BodySource.Rigid` 和互补 `Port.*` GE，Full Tick 后确认 Move / Push 把它们当作一个标准 rigid Body。
13. 给该 Body 任意 member 施加 `Movement.TranslationLocked`，确认 Move Right 不产生平移，且 Relation Body 没有被拆开。
14. 给 blocker 仅施加 `Movement.Pushable` GE，确认 Move 命中时仍创建 ready tick PushRequest；再用旧 `PushableTag` 验证兼容路径。
```

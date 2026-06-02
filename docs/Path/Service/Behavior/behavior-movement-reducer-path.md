# Behavior Movement Contribution Reducer 路径

## 目的

Movement Contribution Reducer 是 Service / Behavior 的 Movement 业务族求解路径，位于 Consequence Resolve 内部。它不新增独立 Motion 层，不新增通用 Channel，也不写权威事实；它也不是 UE / GAS 语义里的 GE、Attribute 或 Tag Aggregator。

它解决：

```text
Move / Push / 后续 Conveyor / Wind / 已批准的 movement 参数或规则来源
-> Movement contribution
-> Movement Contribution Reducer
-> Movement Solve Outcome
-> CanMove: 生成最终 GridDisplacement plan 和 source association
-> BlockedByPushable: MovePush 具体 handler 创建 ready tick PushRequest
-> Plan Arbitration
-> Commit 写 GridPosition
```
v0 只支持 cardinal movement 的最小聚合：

```text
同 Body 同 tick 同向 contribution -> 合成 strength，生成一个最终 movement outcome
同 Body 同 tick 反向 contribution -> 抵消，所有 source request terminal
同 Body 同 tick 垂直轴同时存在 -> unresolved，不猜 diagonal，不按 query 顺序选 winner
```

Movement Core 只认识 movement contribution / reduction / outcome 契约，不认识 MovePush request type、PushRequest、dedupe、causality 或 `PushRequestCreated`。MovePush 的具体实现只放在 `Modules/Movement/MovePush/Request` 和 `Modules/Movement/MovePush`。

`Modules/Movement/Core` 与 `Modules/Movement/Grid` 是 Movement 业务族的 typed module。RopeConstraint 当前已作为 `Modules/Movement/RopeConstraint` concrete module adapter 接入 reducer 前，只输出 rope correction `BehaviorMovementContribution` 或 terminal / Trace；Forced Adjacency Constraint 当前已作为 `Modules/Movement/ForcedAdjacencyConstraint` concrete module adapter 接入 reducer 前，只读取 `GraphEdge + ForcedAdjacencyConstraintEdgeTag` 并输出无向强制相邻约束 connected Body set 的同方向 `BehaviorMovementContribution` 或 terminal / Trace。它们不把 reducer 扩成通用约束求解器，也不写 Graph / Grid 权威事实。后续 Rotate / Pull / Constraint 如果需要 resolver contract、plan effect、typed commit 或 relation constraint，必须新增自己的 module adapter 和 typed contracts，或通过单独 OpenSpec 批准共享抽象。

在 Gameplay Pipeline Contract 中，Movement Reducer 属于 `Rule Producer / Rule Module` 内的 typed movement reducer。它可以消费 approved movement 参数或 contribution input，但不作为独立 Motion 层，也不复用成 GE / Attribute / Tag aggregator。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Components/BehaviorMovementComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Components/BehaviorConsequenceReadyComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Components/BehaviorMovementGridPlanComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementGridPlanWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Systems/BehaviorConsequenceRequestReadySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Systems/BehaviorConsequenceWriters.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/Components/BehaviorTraceComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/BehaviorTraceWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/BehaviorRequestTerminalWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Systems/BehaviorMovementContributionReducerSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementSolveSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/Components/MovementSemanticCompatibilityComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/MovementCapabilityQuery.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/Tags/MovementGameplayTags.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/RopeConstraint/Components/BehaviorRopeConstraintComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/RopeConstraint/Semantics/RopeConstraintCapabilityQuery.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/RopeConstraint/Systems/BehaviorRopeConstraintSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/ForcedAdjacencyConstraint/Components/BehaviorForcedAdjacencyConstraintComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/ForcedAdjacencyConstraint/Systems/BehaviorForcedAdjacencyConstraintSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementPlanBuildSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushMovementContributionSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushBlockedByPushableSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Components/BehaviorMovePushRequestComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Systems/BehaviorMovePushRequestDeclarationSystems.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorMovePushTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorConsequencePlanTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorStructuredTraceTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Movement Contribution Reducer 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Movement Contribution Reducer 当前代码路径遵守 AOT 四层目录布局，并把 Core 契约与 MovePush 具体实现分开。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Movement contribution、reduction、solve、plan build 和 MovePush blocked handler 只在 BehaviorVm 授权 tick 内处理当前 tick 数据。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Movement Core 与 MovePush handler 通过 EntityLifecycle.CanUse 跳过 PendingDestroy / 不可用 request、body、member 和 blocker。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Movement Contribution Reducer 不创建 transient event 或 EventBus；terminal detail 表达最终状态，request-owned Trace 表达 neutralized / unresolved / blocked / failed 的过程诊断。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Movement Contribution Reducer 按 resolver 输出的 Body<RigidBodyScopeTag> 聚合同 tick contribution，并读取 BodyMember 生成 grid displacement effect；Body local reconcile 会尽量复用 old body identity，但 Movement 仍只读取当前 tick resolver 输出，不缓存跨 tick body identity。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Movement Solve 读取 GridPosition 和 GridSpatialIndex blocker 快照，判断 CanMove、BlockedByObstacle、BlockedByPushable 或 Invalid。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Movement Contribution Reducer 复用 BehaviorRequest、ready tick gate、declaration、resolver output、terminal 和 request-result lifecycle 契约；Claim 不是默认 movement 合成入口。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：RopeConstraint 在 reducer 前读取 rope graph snapshot 并输出 rope correction movement contribution，后续 reduction / solve / plan / commit 仍由 Movement 路径处理。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-forced-adjacency-constraint-path.md：Forced Adjacency Constraint 在 reducer 前读取无向强制相邻约束 graph snapshot 并输出同方向 movement contribution，后续 reduction / solve / plan / commit 仍由 Movement 路径处理。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Movement Plan Build 只把 CanMove outcome 转成现有 BehaviorConsequencePlan、BehaviorGridDisplacementEffect、BehaviorPlanConflictKey 和 BehaviorConsequencePlanSource。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Movement Contribution Reducer 只产出最终 GridDisplacement plan，真实 GridPosition 写入仍由 Behavior Commit 完成。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Movement Reducer / Solve / Plan Build 写入 Trace 解释 contribution、reduction、solve outcome 和 source association，不通过 Trace 驱动 movement。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Movement Reducer 作为 Rule Module 受 Gameplay Pipeline Contract 约束，不承担独立 Motion 层或 GE / Attribute / Tag aggregator 职责。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Movement 后续如需 Rooted / PushWeight 等 GE 派生参数，只能读取 GE 派生视图或经过批准的 typed producer，不复用 Movement Reducer 作为 GE aggregator。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：MovementCapabilityQuery 通过 GameplayTagViewQuery 读取 `Movement.TranslationLocked` 与 `Movement.Pushable`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-contract-surface-path.md：Movement capability query 通过 Contract Surface 读取 GE-derived marker，并把 `PushableTag` 保留为兼容入口。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 依赖 Movement Reducer 作为当前 Rule Module / typed movement reducer 落地路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-contract-surface-path.md：Contract Surface 依赖 Movement capability query 说明 `Movement.Pushable` 与 `Movement.TranslationLocked` 的公开语义读取边界。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Behavior Structured Trace 依赖 Movement contribution、reduction、solve outcome 和 source terminal 契约。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：RopeConstraint 依赖 Movement Reducer 处理 rope correction contribution，并依赖 Movement Solve / Plan / Commit 处理最终位移。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-forced-adjacency-constraint-path.md：Forced Adjacency Constraint 依赖 Movement Reducer 处理强制相邻约束 scope contribution，并依赖 Movement Solve / Plan / Commit 处理最终位移。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 通过 Movement Contribution Reducer 完成 contribution 聚合、blocker solve、plan build 和 pushable outcome handling。

## 当前组件

```text
BehaviorMovementContribution
BehaviorMovementContributionGenerated
BehaviorMovementReduction
BehaviorMovementReductionSource
BehaviorMovementReductionGenerated
BehaviorMovementSolveOutcome
BehaviorMovementSolveOutcomeGenerated
BehaviorMovementPlanBuildGenerated
BehaviorMovementReductionInput
BehaviorMovementSolveInput
BehaviorMovementSolveMemberSnapshot
BehaviorMovementSolveBlockerSnapshot
BehaviorMovementSolveDecision
BehaviorMovementPlanDraftInput
BehaviorMovementPlanDraftMemberInput
BehaviorMovementPlanDraftEffect
BehaviorMovementPlanDraftSource
BehaviorMovementPlanDraftResult
BehaviorConsequenceReady
BehaviorConsequencePlanSource
BehaviorConsequencePlanSourceRole
BehaviorMovementContributionSourceKind
BehaviorMovementContributionLinkMode
BehaviorMovementReductionStatus
BehaviorMovementSolveOutcomeStatus
```

`BehaviorMovementContributionSourceKind` 只表达 Core 通用来源分类，例如 `Request`、`RopeConstraint`、`ForcedAdjacencyConstraint` 和 `Test`。MovePush 具体的 Move / Push 差异保留在 `Modules/Movement/MovePush/Request` 的 request type、source kind、dedupe 和 causality 数据里，Core 不反向依赖具体业务。
`BehaviorMovementContributionLinkMode` 只表达该 contribution 是否可被 relation material 消费用于 linked movement。`DrivesLinkedMovement` 允许强制相邻约束等 relation material 在 reducer 前消费当前 Body 的移动，并按各自模块规则产生额外 movement contribution；`None` 表示只参与当前 Body 的普通 movement 聚合。Movement Core 不通过 concrete Move / Push request type 判断 linked movement。
`RopeConstraint` source kind 只用于标识 reducer 前的 rope correction contribution，避免 RopeConstraint 反复读取自己生成的 correction；它不是独立 request type。
`ForcedAdjacencyConstraint` source kind 只用于标识 reducer 前的强制相邻约束 generated contribution，避免 Forced Adjacency Constraint 反复读取自己生成的 contribution；它不是独立 request type。

Contribution / reduction / outcome 都不是权威事实。它们是当前 tick 可重建的求解中间状态，不跨越 Commit 成为世界真相。

## 当前系统

```text
BehaviorConsequenceResolveSystemGroup
-> BehaviorConsequenceInputSystemGroup
   -> BehaviorConsequenceRequestReadySystem
   -> BehaviorMovePushMovementContributionSystem
-> BehaviorConsequenceReduceSystemGroup
   -> BehaviorRopeConstraintSystem
   -> BehaviorForcedAdjacencyConstraintSystem
   -> BehaviorMovementContributionReducerSystem
-> BehaviorConsequenceRuleSystemGroup
   -> BehaviorMovementSolveSystem
-> BehaviorConsequencePlanBuildSystemGroup
   -> BehaviorForcedAdjacencyDistanceValidationSystem
   -> BehaviorMovementPlanBuildSystem
-> BehaviorConsequenceDownstreamRequestSystemGroup
   -> BehaviorMovePushBlockedByPushableSystem
```

Consequence 根组是主管线阶段容器。Movement 具体系统只挂统一子阶段，不直接挂根组；子阶段顺序保证 input / reduce / rule / plan build / downstream request 的先后关系。Core Reducer 不 `UpdateAfter` 具体 MovePush producer，避免 Core 依赖具体实现。

## 当前流程

Move / Push declaration：

```text
BehaviorRequest(Move / Push)
-> Modules/Movement/MovePush/Request declaration 写 BehaviorRequestDeclaration
-> 写 BehaviorGridDisplacementInput
-> 写 TargetScopedBody + RigidBodyScopeTag resolver contract
```

Declaration 只写 request 声明、typed input 和 resolver contract，不生成 contribution、plan、result，也不写权威事实。

Contribution producer：

```text
BehaviorRequest + BehaviorResolveResult(Succeeded) + BehaviorConsequenceReady(当前 tick)
-> MovePush producer 读取 BehaviorGridDisplacementInput
-> 读取 BehaviorResolvedBody 中的 RigidBodyScopeTag body
-> 在 body 上添加 BehaviorMovementContribution
-> 不读取 blocker
-> 不生成 final plan
-> 不创建 downstream PushRequest
```

RopeConstraint：

```text
Collect：从 current tick BehaviorMovementContribution、GraphEdge + RopeEdgeTag、endpoint GridPosition / capability snapshot 采样
Decide：BehaviorRopeConstraintDecider 用 fixed budget 传播不可形变曼哈顿 rope correction
Apply：把可移动 correction 写回 BehaviorMovementContribution(SourceKind = RopeConstraint)，冲突或不可移动通过 BehaviorRequestTerminalWriter + Trace 收口
```

RopeConstraint 不访问 Commit，不写 `GridPosition`，不创建 `BehaviorConsequencePlan`，不创建 `BehaviorResult`，不创建、删除或 retag `GraphEdge` / `RopeEdgeTag`。

Forced Adjacency Constraint：

```text
Collect：从 current tick BehaviorMovementContribution、GraphEdge + ForcedAdjacencyConstraintEdgeTag、endpoint GridPosition / Body / movement capability snapshot 采样
Decide：BehaviorForcedAdjacencyConstraintDecider 把 endpoint 归一到 Body，沿无向强制相邻约束 body graph 收集 connected Body set
Apply：把同方向 component movement 写回 BehaviorMovementContribution(SourceKind = ForcedAdjacencyConstraint)，冲突或不可移动通过 BehaviorRequestTerminalWriter + Trace 收口
Post-solve validation：BehaviorForcedAdjacencyDistanceValidationSystem 在 Movement Solve 后、Movement Plan Build 前读取 GraphEdge + ForcedAdjacencyConstraintEdgeTag 和当前 tick CanMove outcome，校验 touched edge proposed final distance = 1
```

Forced Adjacency Constraint 不访问 Commit，不写 `GridPosition`，不创建 `BehaviorConsequencePlan`，不创建 `BehaviorResult`，不创建、删除或 retag `GraphEdge` / `ForcedAdjacencyConstraintEdgeTag`，也不读取 4 向 port 或 Ropeable。若 Move / Push / composite Body movement 在 Solve 后仍是 `CanMove` 且会让触达 edge 最终距离不是 1，post-solve validation 会把相关 request terminal，Movement Plan Build 随后跳过这些已 terminal request，避免原始 movement 在强制相邻约束失败后继续提交。若目标格是 pushable blocker，Solve 先产出 `BlockedByPushable`，距离校验不会抢先 terminal，MovePush downstream request 仍能创建。

Reducer：

```text
Collect：从 BehaviorMovementContribution buffer 采样当前 tick 且 source request 未 terminal 的 contribution，形成 BehaviorMovementReductionInput[]
Decide：BehaviorMovementReductionJob 通过 BehaviorMovementReductionDecider 只读 input snapshot，合成 direction / strength / representative request / source association
Apply：写 BehaviorMovementReduction、BehaviorMovementReductionSource、terminal 与 Trace
```

Decide 语义仍是：同向 cardinal contribution 合成 strength；反向 contribution 抵消；垂直轴同时存在时 unresolved；每个 body 每 tick 最多产出一个 v0 reduction；neutralized / unresolved 会让所有 source request terminal。`BehaviorMovementReductionJob` 是 `[BurstCompile] IJob`，同帧 schedule + complete；`BehaviorMovementReductionDecider` 不访问 `EntityManager`、DynamicBuffer、managed system、GE view 或 Presentation state。

Reducer apply 阶段会清空当前 body 的旧 `BehaviorMovementReduction` / `BehaviorMovementReductionSource` buffer，只保留当前 tick reduction 和 current source records；当前 tick reduction 写完后移除 `BehaviorMovementContribution` buffer。若某个 contribution 的 `SourceRequestEntity` 已经带有 `BehaviorRequestTerminal`，Reducer collect 会跳过它，让蛇腱 / rope / solve 等前置模块的失败判定不会被旧 movement input 覆盖。若某个 body 只有旧 tick contribution、当前 tick 没有输入，Reducer 会移除旧 contribution buffer，让该 body 退出后续 tick 的 contribution 热查询。这个清理只处理 movement transient 中间态，不清除 request、Graph、Body、Grid 或 Presentation authority fact。

Reducer 与 Solve 的 source request terminal 写入只在 apply 阶段通过 `BehaviorRequestTerminalWriter.TrySet` 进行，trace stage 分别保留为 `MovementReducer` 与 `MovementSolve`，trace kind 由失败语义决定（`Neutralized` / `Unresolved` / `Blocked` / `Failed`）。

Solve：

```text
Collect：读取 reduction、BodyMember、GridPosition、GridSpatialIndex 和 MovementCapabilityQuery，采样 member / blocker / movement semantic snapshot
Decide：BehaviorMovementSolveSystem 在运行时直接调用 BehaviorMovementSolveDecider 读取 BehaviorMovementSolveInput、member snapshot、blocker snapshot，输出 CanMove / BlockedByObstacle / BlockedByPushable / Neutralized / Unresolved / Invalid
Apply：写 BehaviorMovementSolveOutcome、BehaviorMovementSolveBlocker、terminal 与 Trace
```

Solve decide 阶段不读取 `OwnedGameplayTag`、`PushableTag`、`GridSpatialIndexBuildSystem` 或 `EntityManager`。`BehaviorMovementSolveDecider` 只消费 collect 阶段的 unmanaged snapshot，并输出 solve outcome / pushable blocker records；测试仍保留 `[BurstCompile] IJob` 包装验证 decider 可 job 化，但 `BehaviorMovementSolveSystem` 当前不为每个 body 单独 schedule tiny job，避免少量 tile 场景在 Editor tick 中被调度开销放大。`PushableTag` / `Movement.Pushable` / `Movement.TranslationLocked` 只在 collect 阶段通过 `MovementCapabilityQuery` 采样成 `CanBePushed` / `CanTranslate` 语义。Solve collect 先按当前 `GridSpatialIndex` 找外部 blocker；如果 blocker body 在同 tick 已有同 request 的 resolved movement reduction，且它会离开当前目标格、自己的目标格也会被同批 co-moving body 腾出或为空，则该 blocker 被视为当前聚合批次的一部分，而不是静态障碍。这个判断允许强制相邻约束 scope 内同方向共同移动时互相腾格，但仍只读当前 tick reduction，不写 `GridPosition`，不改变 Plan Arbitration / Commit 的最终 authority 边界。Commit 成功写入 `GridPosition` 后只标记 GridSpatialIndex dirty，新 blocker 快照由下一次授权的 GridSpatialIndexBuildSystem 发布。传递 push 仍必须通过 `BlockedByPushable -> ready tick PushRequest` 链逐 tick 重新读取当前事实，避免未提交位移造成同格重叠。

Solve 若发现 body 只有旧 tick reduction、当前 tick 没有可解 reduction，会移除旧 `BehaviorMovementReduction` 和 `BehaviorMovementReductionSource` buffer，让该 body 退出后续 tick 的 solve 热查询。这个清理解决长时间运行时历史 movement body 持续参与 `BehaviorMovementSolveSystem` 扫描的问题，避免连续 Push / 跟随传播后放大旧中间态成本。

Plan build：

```text
Collect：读取 CanMove outcome、代表 request、BodyMember、GridPosition 和 reduction sources，形成 plan draft input / member input / source list
Decide：BehaviorMovementPlanDraftJob 生成 moved member effect draft，不写 ECS
Apply：通过 BehaviorMovementGridPlanWriter 写 BehaviorConsequencePlan、BehaviorGridDisplacementEffect、BehaviorPlanConflictKey、BehaviorConsequencePlanSource 和 Trace
```

`BehaviorMovementPlanDraftJob` 是 `[BurstCompile] IJob`，只消费 outcome、member snapshot、source count 和 request id snapshot；真实 plan / effect / source buffer 仍由 apply 阶段通过 `BehaviorMovementGridPlanWriter` 写入。Plan build 不提前把非代表 source request 标记 Succeeded；source request 的最终 terminal 由 Plan Arbitration rejected 或 Commit success / failed 传播。draft builder 会先完整校验 member grid snapshot，再生成 effects，避免半成品 draft。当前 plan build 以 body 上的 `BehaviorMovementPlanBuildGenerated` 做本 tick 幂等；当 RopeConstraint 或 Forced Adjacency Constraint 让同一个 request 对多个 movement body 产生 CanMove outcome 时，后续 body 的 displacement effect 会追加到该 request 当前 tick 已有的 GridDisplacement proposed plan，而不是创建 private plan 或第二条 commit path。若同一 request 在当前 tick 已经有任一 body 产出 `BlockedByPushable` outcome，plan build 会跳过该 request 下其它 `CanMove` outcome，交给 MovePush blocked-by-pushable handler 创建 downstream PushRequest，避免原 request 同时拥有半截 GridDisplacement plan。若多个 effect 在同一 plan 内声明同一 `OccupyGridCell`，Plan Arbitration 会按 conflict key 自冲突拒绝该 plan，防止同格重叠进入 Commit。

Blocked-by-pushable handler：

```text
BlockedByPushable outcome
-> Modules/Movement/MovePush/Consequence 创建 ready tick PushRequest
-> 添加 BehaviorPushRequestInput / BehaviorPushRequestDedupeKey / BehaviorPushCausalitySample
-> 同 reduction 所有 MovePush source request 标记 Succeeded / PushRequestCreated
-> 不生成 final GridDisplacement plan
-> 不等待 downstream PushRequest 成败
-> 不写 GridPosition
```

`refactor-ecs-hot-path-query-hygiene` 后，Movement reducer / solve / plan build / MovePush blocked handler 在系统内缓存 `TickPipelineEvent`、`SimulationTick` 和主输入 `EntityQuery`。MovePush blocked handler 会在当前 update 开始时收集一次现有 `BehaviorRequest + BehaviorPushRequestDedupeKey` 候选，并在新建 PushRequest 后同步追加到本地候选列表，让同一 update 后续 source / blocker 能看到新请求。该候选列表只在当前 update 内存在，不成为跨 tick authority cache；ready tick、dedupe key、causality sample、trace 和 source terminal 语义保持不变。

蛇腱和 rope 这类同 request 连锁移动会让 Solve 在同一 tick 反复判断“目标格里的 blocker 是否会被同批移动腾出”。当前 `BehaviorMovementSolveSystem` 会在 update 开始时采样一次 current tick `BehaviorMovementReduction` 快照，供 co-moving blocker 检查复用；并在同一 update 内缓存 `(body, request, direction)` 的 destination-clear 判断结果。这个缓存只服务当前 solve update，不跨 tick 存储，不成为新的 authority fact，也不改变 `GridPosition` 仍由 Commit 写入的边界。Solve 还会先用 `GridSpatialIndex.HasAnyBlocker` 跳过空目标格的 blocker 枚举，避免蛇腱 10 段这类场景把空间查询放大成重复扫描。`move-solve` / `move-push` verbose 诊断日志保留在代码中，但默认不输出到 Unity Console；需要诊断边界条件时再显式打开对应开关。

## 设计边界

Movement Core 可以写：

```text
BehaviorMovementContribution
BehaviorMovementReduction
BehaviorMovementReductionSource
BehaviorMovementSolveOutcome
BehaviorMovementPlanBuildGenerated
BehaviorConsequenceReady
BehaviorConsequencePlan
BehaviorGridDisplacementEffect
BehaviorPlanConflictKey
BehaviorConsequencePlanSource
BehaviorRequestTerminal
```

Movement Core 可以读：

```text
SimulationTick
TickPipelineEvent
BehaviorMovementContribution
BehaviorMovementReduction
BehaviorConsequenceReady
GraphEdge + RopeEdgeTag（只通过 RopeConstraint 模块读取）
GraphEdge + ForcedAdjacencyConstraintEdgeTag（只通过 Forced Adjacency Constraint 模块读取）
BehaviorResolvedBody
BodyMember
GridPosition
GridSpatialIndex
PushableTag（只经 MovementCapabilityQuery 读取的 legacy compatibility fact）
OwnedGameplayTag，通过 MovementCapabilityQuery 读取 Movement.Pushable / Movement.TranslationLocked
PendingDestroy / EntityLifecycle.CanUse
```

Movement Core 不能写：

```text
GridPosition
TreeChild
GraphEdge
BodyMember
BodySourceTag<TScope>
BodyDirtyTag<TScope>
PendingDestroy
DestroyRequest
BehaviorRequest(Push)
BehaviorPushRequestInput
BehaviorPushRequestDedupeKey
BehaviorPushCausalitySample
BehaviorResult
TransientEventTag / transient event entity
Presentation view / cue
```

Movement Core 不能引用：

```text
BehaviorMovePushRequestTypes
BehaviorMovePushSourceKind
BehaviorMovePushMovementContributionSystem
BehaviorMovePushBlockedByPushableSystem
PushRequestCreated
```

Forced Adjacency Constraint 同样不能为了区分 Move / Push 直接引用 `BehaviorMovePushRequestTypes`；它只读取 `BehaviorMovementContributionLinkMode`、moving Body 的 `BodyMember` 快照和已落地的 `GraphEdge + ForcedAdjacencyConstraintEdgeTag`。MovePush producer 当前把 Move / Push contribution 都标记为 `DrivesLinkedMovement`，表示该 Body movement 可驱动 linked movement relation。普通 PushBox 没有强制相邻约束 relation 时只按普通 movement 处理；Push / Move 命中强制相邻约束 connected component 中任一 Body 时，Forced Adjacency Constraint 为同 component 的其他 Body 追加同 request / 同方向 contribution。若该 movement 会破坏任一触达强制相邻约束 edge 最终距离 1，Forced Adjacency Constraint 会 terminal 相关 request，Reducer 不再消费这些 terminal source contribution。

Movement 语义查询边界：

```text
MovementCapabilityQuery.CanTranslate(body)
-> body 缺失或没有 BodyMember 时返回 true
-> 扫描 BodyMember
-> 任意 member 拥有 Movement.TranslationLocked 时返回 false
-> 不移除 BodySourceTag、不拆 Body、不写 GridPosition
```

```text
MovementCapabilityQuery.CanBePushed(entity, body)
-> 先检查 entity 是否有旧 PushableTag 或 OwnedGameplayTag(Movement.Pushable)
-> 如果 entity 自身不可推动，再扫描 body members
-> 任意 member 拥有旧 PushableTag 或 Movement.Pushable 时返回 true
-> 兼容旧 PushableTag 的读取只保留在 query 内
```

`PushableTag` 当前定义在 `Modules/Movement/Semantics/Components/MovementSemanticCompatibilityComponents.cs`，不是 Ability 公共事实，也不是长期 push 参数模型。`BehaviorMovementSolveSystem` 只通过 `MovementCapabilityQuery` 判断 `BlockedByObstacle` / `BlockedByPushable` 与 whole-body translation lock。MovePush producer、reducer、plan build、blocked handler 都不直接比较 concrete GE spec id，也不把 `OwnedGameplayTag` 当作新的 authority fact。

## 当前问题

```text
v0 只支持 cardinal movement，不做 diagonal 求解。
v0 不实现 Conveyor / Wind / Rooted 或 GE 派生 movement 参数的正式 producer。
GE v0 已提供 `OwnedGameplayTag` 和 `GameplayModifierAggregate` 派生视图；当前 reducer 仍不读取这些视图，也不能被当作通用 GE / Attribute / Tag Aggregator 复用。
Movement Solve 当前通过 MovementCapabilityQuery 读取 `Movement.Pushable` 和 `Movement.TranslationLocked`，但查询只返回运动语义结果，不成为 GE aggregator。
当前 contribution / reduction / source buffer 是 current tick transient，中间态在 Reducer / Solve 阶段清理；若后续需要跨 tick 回放，应从 Trace 或专门诊断存储读取，而不是依赖这些 buffer 长期存在。
neutralized / unresolved 已追加 request-owned Trace；terminal detail 仍保留最终状态短文本。
BlockedByPushable 仍采用分 tick PushRequest 链，不实现 AtomicPushChain 或 PushBackfill。
同 tick co-moving body 让位只适用于已被 Movement Reducer 聚合成同 request、resolved reduction 的 body，且该 body 会离开被检查的格子、后续目标链路可清。它用于 RopeConstraint 同方向联动，也用于强制相邻约束 connected component 的同方向平移；不同 request、未 resolved、停留在目标格或目标链路不可清的 blocker 仍按 blocker / pushable / obstacle 语义处理。
```

## 下一步

```text
1. 如需 Rooted / Conveyor / Wind，分别新增具体 producer，只产出 Movement contribution，不新增 plan / commit 旁路。
2. 如需 GE 派生 movement modifier，先通过独立 change 设计从 `OwnedGameplayTag` / `GameplayModifierAggregate` 到 movement 参数或 contribution 来源的读取边界。
3. 如需 AtomicPushChain / PushBackfill，单独 OpenSpec 定义 request result 和 plan / commit 语义。
4. Trace v0 已记录 contribution 来源、reduction 结果、solve outcome 和 plan / push request 创建原因；后续只扩展只读 timeline。
5. 如需长时保留 movement 中间态用于调试，单独补只读 trace / profiler 采样，不把 transient buffer 当作跨 tick 历史存储。
```

## 测试清单

```text
MovePushDeclarationSystemsDoNotProduceConsequencesOrAuthorityFacts
BehaviorStructuredTraceTests
MovePushProducerCreatesMovementContributionsWithoutFinalPlan
DiagonalMoveDirectionFailsWithoutContribution
SameBodySameTickSameDirectionContributionsCreateOnePlanAndCommitCompletesSources
SameBodyOpposingContributionsNeutralizeWithoutPlan
SameBodyPerpendicularContributionsAreUnresolvedWithoutDiagonalWinner
MovementCorePushableOutcomeDoesNotCreatePushRequestUntilMovePushHandlerRuns
SameTickPushChainDoesNotMoveIntoUncommittedMovingBodyCell
RequestCoreFolderDoesNotContainMovePushSpecificImplementation
MovementCoreFolderDoesNotContainMovePushSpecificImplementation
ConsequenceResolveGroupOrdersMovementProducerReducerSolveAndHandlers
ModulesDoNotAttachConcreteSystemsDirectlyToConsequenceRoot
MovePushProducerRequiresUnifiedConsequenceReadyInput
BehaviorConsequencePlan_RequestWithoutAcceptedIntentCanGeneratePlan
MovePushDeclarationUsesSharedResolverContractWriter
MovePushSystemsAttachOnlyToApprovedSharedStages
BehaviorConsequencePlan_RigidBodyDisplacementCreatesEffectPerMember
BehaviorConsequencePlan_OwnOldCellDoesNotBlockRigidDisplacement
BehaviorConsequencePlan_ExternalBlockerMarksBlockedTerminal
BehaviorConsequencePlan_MissingDirectionMarksFailedTerminal
BehaviorConsequencePlan_MissingMemberGridPositionMarksFailedTerminal
BehaviorCommit_WritesAcceptedPlanEffectsAtomicallyAndMarksApplied
MovementCapabilityQuery_PushableTagAndMovementPushableAreBothPushable
MovementCapabilityQuery_TranslationLockedMemberBlocksWholeRigidBody
MovementSolve_TranslationLockedBodyDoesNotCreateDisplacementPlan
MovementReductionDecider_ReducesSameDirectionAndSelectsRepresentative
MovementReductionDecider_NeutralizesOpposingAndRejectsPerpendicular
MovementReductionDecider_ClearsReusedSourceOutput
MovementReducerSystem_ClearsContributionBufferAfterCurrentTickReduction
MovementReducerSystem_RemovesStaleContributionBufferWhenBodyHasNoCurrentTickInput
MovementSolveDecider_UsesSampledBlockerSemantics
MovementSolveDecider_ReportsTranslationLockMissingGridAndObstacle
MovementSolveDecider_ClearsReusedPushableOutput
MovementSolveSystem_RemovesStaleReductionBuffersWhenBodyHasNoCurrentTickReduction
BehaviorMovementPlanDraftBuilder_CreatesEffectsAndSourcesWithoutWritingEcs
BehaviorMovementPlanDraftBuilder_MissingMemberGridPositionFailsWithoutEffects
BehaviorConsequencePlan_ArbitrationDeciderRejectsSamePlanDuplicateTargetCell
BehaviorConsequencePlan_SamePlanDuplicateTargetCellRejectsRequest
BehaviorForcedAdjacencyConstraintTests
MovementAndDerivedIndexHotPathSystemsCacheStableEntityQueries
MovePushDownstreamReusesCurrentUpdateDedupeCandidates
TargetHotPathSystemsDoNotCreateEntityQueryInsideUpdateHelpers
```

## 手动端到端验证

```text
1. 运行 `DG Entity/Debug/Setup Move Push Playtest`。
2. Play `BootStrap` 进入 `MovePushDebug`。
3. Runtime World Editor 放 `Actor(0,0)`。
4. Actor 前方为空，输入或点击 Move Right，Full Tick 后确认 Actor 到 `(1,0)`。
5. 放 `Wall(1,0)`，Move Right 后确认 request blocked，Actor 不动。
6. 放 `PushBox(1,0)`，Move Right 第一次 Full Tick 后确认只出现 downstream PushRequest，Actor / PushBox 不动。
7. 再 Full Tick 一次，确认 PushBox 按 ready tick PushRequest 移动到 `(2,0)`。
8. 在测试或调试入口制造同 tick 同 Body 两个同向 movement source，确认只生成一个 GridDisplacement plan，并记录两个 `BehaviorConsequencePlanSource`。
9. 在 plan build 后、Commit 前确认两个 source request 都还没有 `BehaviorRequestTerminal(Succeeded)`。
10. 推进 Commit 后确认两个 source request 都进入 `Succeeded`，再推进 request-result lifecycle 确认两个 `BehaviorResult` 都由 lifecycle 产生。
11. 制造同 tick 同 Body 反向 movement source，确认没有 GridDisplacement plan，两个 source terminal detail 为 `MovementNeutralized`。
12. 制造同 tick 同 Body 垂直 movement source，确认没有 diagonal 位移，两个 source terminal detail 为 `MovementUnresolved`。
13. 给 rigid body 任意 member 施加 `Movement.TranslationLocked`，确认 Full Tick 后整个 body 不发生平移，且 body membership 不被拆掉。
14. 给 blocker 施加 `Movement.Pushable` GE 或保留旧 `PushableTag`，确认 Move 命中时都走 `BlockedByPushable`，且判断点集中在 MovementCapabilityQuery。
```

# Behavior Movement Snake Tendon Follow 路径

## 目的

Snake Tendon Follow 是 Service / Behavior 的 Movement 业务族模块，位于 current tick movement contribution producer 之后、Movement Contribution Reducer 之前。它读取 `GraphEdge + SnakeTendonEdgeTag` 有向关系，让 follower 进入 leader 的上一格；当外力或 debug move 打在线性无环蛇腱组件的中段、尾段或已经分离的组件上时，它为整个连通组件追加同方向 movement contribution，用普通 relation edge 组合出蛇身跟随和内聚移动，而不是硬编码 Snake entity。

它不使用 4 向 port，不读取 Ropeable，不决定最终玩家 UI / 道具 / tile 形态。当前 RWE 入口只是 Editor / Development Build 调试工具，用于验证两个 tile 可以通过点击建立单向跟随关系。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Components/GraphComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Components/RelationCrud.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Components/BehaviorMovementComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/SnakeTendonFollow/Components/BehaviorSnakeTendonFollowComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/SnakeTendonFollow/Systems/BehaviorSnakeTendonFollowSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorSnakeTendonFollowTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Snake Tendon Follow 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Snake Tendon Follow 只在 BehaviorVm 授权 tick 内处理当前 tick movement contribution。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Snake Tendon Follow 通过 EntityLifecycle.CanUse 跳过不可用 request、edge、endpoint 和 body。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：Snake Tendon Follow 只读已有 `GraphEdge + SnakeTendonEdgeTag`，其中 `GraphEdge.A` 是 leader，`GraphEdge.B` 是 follower。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Snake Tendon Follow 依赖 Relation Protocol 把外部 snake tendon 创建 / 删除收口到 Graph request，求解系统只读落地后的 edge。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Snake Tendon Follow 只读 endpoint `GridPosition`；最终 grid 写入仍由 Commit 完成。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Snake Tendon Follow 输出 `BehaviorMovementContribution` 后，仍交给 Movement Reducer / Solve / Plan Build / Arbitration / Commit。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Snake Tendon Follow 通过 request-owned Trace 记录 correction / blocked / unresolved，不让 Trace 参与求解。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Reducer 文档依赖本路径说明 snake tendon correction 在 reducer 前产生，且 reducer 不成为通用蛇身求解器。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 依赖本路径说明蛇腱点击链接只服务于 debug 验证，不是最终玩家 UI。

## 当前组件

```text
SnakeTendonEdgeTag
BehaviorSnakeTendonFollowGenerated
BehaviorSnakeTendonFollowContributionInput
BehaviorSnakeTendonFollowEndpointSnapshot
BehaviorSnakeTendonFollowEdgeSnapshot
BehaviorSnakeTendonFollowCorrectionOutput
BehaviorSnakeTendonFollowTerminalOutput
BehaviorSnakeTendonFollowTerminalDetail
BehaviorMovementContributionSourceKind.SnakeTendonFollow
```

`SnakeTendonEdgeTag` 是 Graph edge 上的有向语义 tag。当前方向固定为：

```text
GraphEdge.A = leader
GraphEdge.B = follower
```

edge 不保存 leader previous cell、follower target cell、当前距离、blocker、winner、correction、unresolved 状态或 presentation state。

## 当前系统

```text
BehaviorConsequenceResolveSystemGroup
-> BehaviorConsequenceInputSystemGroup
   -> movement contribution producer
-> BehaviorConsequenceReduceSystemGroup
   -> BehaviorRopeConstraintSystem
   -> BehaviorSnakeTendonFollowSystem
   -> BehaviorMovementContributionReducerSystem
-> BehaviorConsequenceRuleSystemGroup
   -> BehaviorMovementSolveSystem
-> BehaviorConsequencePlanBuildSystemGroup
   -> BehaviorMovementPlanBuildSystem
-> BehaviorPlanArbitrationSystemGroup
-> BehaviorCommitSystemGroup
```

Snake Tendon Follow 挂在 `BehaviorConsequenceReduceSystemGroup`，并 `UpdateAfter(BehaviorRopeConstraintSystem)`、`UpdateBefore(BehaviorMovementContributionReducerSystem)`。它不是新的 primary stage。

## 当前流程

```text
MovePush / approved movement producer
-> BehaviorMovementContribution
-> Snake Tendon Follow collect current tick contribution + SnakeTendonEdgeTag graph snapshot
-> BehaviorSnakeTendonFollowDecider bounded propagation
-> follower correction 或 cohesive component correction BehaviorMovementContribution(SourceKind = SnakeTendonFollow)
-> Movement Contribution Reducer
-> Movement Solve
-> Movement Plan Build
-> Plan Arbitration
-> Commit
```

跟随语义：

```text
leader current cell = L0
leader proposed cell = L1
follower current cell = F0
follower target cell = L0
follower correction = L0 - F0
```

当前只接受 follower correction 是 cardinal 单步。follower 已在 leader 旧格时不生成 correction。非单步、斜向、冲突、cycle 或预算耗尽会通过 `BehaviorRequestTerminalWriter` 标记 failed / unresolved，并清空已生成 correction，避免半成品提交。

链式蛇身通过 bounded propagation 组合：

```text
A 原始 movement
-> B 跟随 A 旧格
-> C 跟随 B 旧格
```

cohesive external movement 语义：

```text
外力 / debug move / 已分离后的输入打在线性无环蛇腱组件任意节点
-> 收集该节点所在 SnakeTendonEdgeTag 连通组件
-> 对组件内其它可移动 body 追加同 request、同方向 BehaviorMovementContribution
-> 已有同方向 contribution 的 body 不重复追加
-> 已有冲突方向 contribution 时 terminal / unresolved，不生成部分 correction
-> 后续是否整体通过由 Movement Reducer / Solve / Plan / Arbitration / Commit 决定
```

这个 cohesive 分支只用于 v1 已批准的线性无环组件：每个 endpoint 最多一个 incoming、最多一个 outgoing，edge 数等于 endpoint 数减一。分叉、多 follower、肌腱束、多个 relation material 组合优先级和配置驱动 material catalog 都不是本路径的隐式能力，必须另走 OpenSpec 定义 module adapter / 配置边界。

## 设计边界

Snake Tendon Follow 可以读：

```text
SimulationTick
TickPipelineEvent
BehaviorMovementContribution
GraphEdge + SnakeTendonEdgeTag
GridPosition
BodyMember / BodyMemberOwner<RigidBodyScopeTag>
MovementCapabilityQuery.CanTranslate
PendingDestroy / EntityLifecycle.CanUse
```

Snake Tendon Follow 可以写：

```text
BehaviorMovementContribution(SourceKind = SnakeTendonFollow)
BehaviorSnakeTendonFollowGenerated
BehaviorRequestTerminal
request-owned BehaviorTraceRecord
```

Snake Tendon Follow 不能写：

```text
GridPosition
GraphEdge
SnakeTendonEdgeTag
BodyMember
BehaviorConsequencePlan
BehaviorResult
ActiveGameplayEffect
OwnedGameplayTag
TransientEventTag / transient event entity
Presentation view / cue
```

## 当前问题

```text
当前只支持每个 leader 一个 outgoing 蛇腱的 RWE debug 创建入口；Graph 本身不阻止手工构造多个 outgoing edge。
当前没有玩家道具 / 背包 / 生物材料采集表达。
当前不支持斜向追赶、路径搜索式多格追赶、可变长度、分叉蛇腱或连续物理；已分离线性无环组件的再次移动只按 cohesive same-direction movement 处理，不做历史距离追赶。
当前 cycle / 复杂链以 fixed budget unresolved 收口。
verbose 诊断日志保留在代码中，但默认不输出到 Unity Console，避免每 tick / 每 body 刷屏影响 profiler；需要诊断边界条件时再打开对应日志开关。
```

## 下一步

```text
1. 如果要把蛇腱做成玩家可获得材料，单独定义道具 / tile 组件 / 装配输入与持久化。
2. 如果要允许多 follower 或分叉，单独定义优先级、冲突和表现规则。
3. 如果要支持非相邻追赶，单独定义路径选择、预算和 blocker 语义。
4. 如果要保存 layout 中的蛇腱关系，补 layout schema 变更和兼容测试。
```

## 测试清单

```text
BehaviorSnakeTendonFollowTests
SnakeTendonFollow_LeaderMoveCreatesFollowerCorrectionToLeaderOldCell
SnakeTendonFollow_ChainCreatesFollowerCorrections
SnakeTendonFollow_FollowerAlreadyAtLeaderOldCellCreatesNoCorrection
SnakeTendonFollow_SeparatedHeadMoveShiftsWholeComponentWithoutInvalidCorrection
SnakeTendonFollow_CycleConflictMarksRequestFailed
SnakeTendonFollow_BudgetExceededMarksRequestFailed
SnakeTendonFollow_CorrectionEntersMovementReducer
SnakeTendonFollow_ExternalMoveOnMiddleShiftsWholeComponent
SnakeTendonFollow_CohesiveMoveDoesNotDuplicateExistingSameDirectionInputs
SnakeTendonFollow_SeparatedComponentMovesCohesivelyWithoutInvalidCorrection
SnakeTendonFollow_ExternalMoveCommitShiftsWholeComponentTogether
SnakeTendonFollow_ExternalMoveBlockedPreventsPartialCommit
SnakeTendonFollow_DoesNotWriteGridGraphPlanResultOrPresentationFacts
SnakeTendonFollow_CommitMovesChainTogether
SnakeTendonFollow_CommitAllowsFollowerToTurnIntoLeaderOldCell
SnakeTendonFollow_BlockedLeaderPreventsFollowerPartialCommit
```

## 手动端到端验证

```text
1. 打开 MovePushDebug 或等价 debug scene。
2. 用 Runtime World Editor 放置 A、B、C 三个可移动 debug fixture，位置建议 A(0,0)、B(-1,0)、C(-2,0)。
3. 切换 SnakeTendon 工具，点击 A 再点击 B，确认 overlay 显示 A->B。
4. 点击 B 再点击 C，确认 overlay 显示 B->C。
5. 控制 A 向右移动一格并 Full Tick，确认 A 到 (1,0)、B 到 (0,0)、C 到 (-1,0)。
6. 对 B 施加 debug move / 外力向右移动并 Full Tick，确认 A / B / C 整个线性组件同向移动。
7. 把 B 或 C 手动挪到与前后段分离的位置，再对任一段施加移动，确认不再因为历史距离过大 terminal，而是整组同向尝试移动。
8. 在 cohesive movement 任一段目标格放 Wall，确认整组不部分提交。
9. 点击已有 outgoing 蛇腱的 leader，确认链接删除且 overlay 消失。
10. 全程确认不需要 port GE / 4 向 port，也没有绕过 Movement Reducer / Commit。
```

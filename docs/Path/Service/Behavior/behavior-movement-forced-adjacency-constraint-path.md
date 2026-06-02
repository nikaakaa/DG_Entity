# Behavior Movement Forced Adjacency Constraint 路径

## 目的

Forced Adjacency Constraint 是 Service / Behavior 的 Movement 业务族模块，中文称“强制相邻约束”。它读取已经落地的 `GraphEdge + ForcedAdjacencyConstraintEdgeTag`，把 `GraphEdge.A` / `GraphEdge.B` 当作无向 endpoint，并在 endpoint 被本 tick movement 触达时维持最终 Manhattan distance = 1。

它位于 current tick movement contribution producer 之后、Movement Contribution Reducer 之前。系统读取 current tick `BehaviorMovementContribution(LinkMode = DrivesLinkedMovement)` 与强制相邻约束 graph snapshot，把 endpoint 归一到所属 `Body`，沿无向 constraint body graph 从 root Body 向外传播本 tick movement direction：能明确填入父 Body 旧格的相邻 Body 使用 `parentCell - childCell` 方向，侧向分支或歧义分支继承父 Body 方向。最终位移仍由 Movement Reducer / Solve / Plan / Arbitration / Commit 决定。

传播时会记录本次 component 内已分配 Body 的 proposed final endpoint cell。旧格传递候选如果会进入已预定 final cell，先回退为继承父 Body direction；若回退后仍会与已预定目标格重叠，则本次 request terminal / invalid。这个检查只影响本次强制相邻约束 movement contribution 生成，不写 GridPosition，也不绕过后续 Plan Arbitration。

强制相邻约束不是长期 RigidBody，也不写 Body authority。它只在本 tick 的 movement 求解里形成传播 scope。scope 内 Body 相互占用目标格时，由现有 Movement Solve 的 co-moving 逻辑判断共同移动和腾格；scope 外 Pushable blocker 仍走 `BlockedByPushable -> PushRequestCreated` 路径；墙或不可推动 blocker 阻止整个相关 movement，不允许部分提交。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Components/GraphComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Components/RelationCrud.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Components/BehaviorMovementComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/ForcedAdjacencyConstraint/Components/BehaviorForcedAdjacencyConstraintComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/ForcedAdjacencyConstraint/Systems/BehaviorForcedAdjacencyConstraintSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorForcedAdjacencyConstraintTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Forced Adjacency Constraint 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Forced Adjacency Constraint 只在 BehaviorVm 授权 tick 内处理当前 tick movement contribution。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Forced Adjacency Constraint 通过 EntityLifecycle.CanUse 跳过不可用 request、edge、endpoint 和 body。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：Forced Adjacency Constraint 只读已落地的 `GraphEdge + ForcedAdjacencyConstraintEdgeTag`，并把 A/B 当作无向 endpoint。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Forced Adjacency Constraint 依赖 Relation Protocol 把外部强制相邻约束创建 / 删除入口收口到 Graph request，求解系统只读落地后的 edge。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Forced Adjacency Constraint 只读 endpoint `GridPosition`；最终 grid 写入仍由 Commit 完成。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Forced Adjacency Constraint 把 endpoint 归一到 `RigidBodyScopeTag` Body；单 tile 作为自己的 Body。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Forced Adjacency Constraint 输出 `BehaviorMovementContribution` 后，仍交给 Movement Reducer / Solve / Plan Build / Arbitration / Commit。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push producer 写标准 movement contribution；Forced Adjacency Constraint 只消费 contribution，不读取 actor / subject / target 业务身份，也不读取 concrete Move / Push request type。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Forced Adjacency Constraint 通过 request-owned Trace 记录 contribution / blocked / unresolved，不让 Trace 参与求解。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Reducer 文档依赖本路径说明强制相邻约束 contribution 在 reducer 前产生，且 reducer 不成为通用关系约束求解器。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 依赖本路径说明强制相邻约束点击链接只服务 debug 验证，不是最终玩家 UI。

## 当前组件

```text
ForcedAdjacencyConstraintEdgeTag
BehaviorForcedAdjacencyConstraintGenerated
BehaviorForcedAdjacencyConstraintContributionInput
BehaviorForcedAdjacencyConstraintBodyMemberSnapshot
BehaviorForcedAdjacencyConstraintEndpointSnapshot
BehaviorForcedAdjacencyConstraintEdgeSnapshot
BehaviorForcedAdjacencyConstraintCorrectionOutput
BehaviorForcedAdjacencyConstraintTerminalOutput
BehaviorForcedAdjacencyConstraintTerminalDetail
BehaviorMovementContributionSourceKind.ForcedAdjacencyConstraint
```

`ForcedAdjacencyConstraintEdgeTag` 是 Graph edge 上的强制相邻约束 tag：

```text
GraphEdge.A = endpoint A
GraphEdge.B = endpoint B
```

edge 不保存方向、上一格、目标格、connected component、blocker、winner、correction、request id、unresolved 状态或 presentation state。

## 当前系统

```text
BehaviorConsequenceResolveSystemGroup
-> BehaviorConsequenceInputSystemGroup
   -> movement contribution producer
-> BehaviorConsequenceReduceSystemGroup
   -> BehaviorRopeConstraintSystem
   -> BehaviorForcedAdjacencyConstraintSystem
   -> BehaviorMovementContributionReducerSystem
-> BehaviorConsequenceRuleSystemGroup
   -> BehaviorMovementSolveSystem
-> BehaviorConsequencePlanBuildSystemGroup
   -> BehaviorForcedAdjacencyDistanceValidationSystem
   -> BehaviorMovementPlanBuildSystem
-> BehaviorPlanArbitrationSystemGroup
-> BehaviorCommitSystemGroup
```

`BehaviorForcedAdjacencyConstraintSystem` 挂在 `BehaviorConsequenceReduceSystemGroup`，并 `UpdateAfter(BehaviorRopeConstraintSystem)`、`UpdateBefore(BehaviorMovementContributionReducerSystem)`。`BehaviorForcedAdjacencyDistanceValidationSystem` 挂在 `BehaviorConsequencePlanBuildSystemGroup`，并 `UpdateBefore(BehaviorMovementPlanBuildSystem)`。它们不是新的 primary stage，也不绕过 Movement pipeline。

## 当前流程

```text
MovePush / approved movement producer
-> BehaviorMovementContribution(LinkMode = DrivesLinkedMovement)
-> Forced Adjacency Constraint collect current tick contribution + moving BodyMember snapshot + ForcedAdjacencyConstraintEdgeTag graph snapshot
-> endpoint -> Body 归一
-> 按 tick 构建无向 Body adjacency 与 input-by-Body 索引
-> 无 cycle component 从 root Body 做 BFS / DFS 构建传播树
-> simple cycle component 先提取 cycle core
-> root 指向 cycle 相邻旧格时生成 cyclic shift reservation
-> root 不指向 cycle 相邻旧格时整个 connected component 按 root direction 平移
-> 直接外枝 root 推动相邻 cycle Body 进入环内旧格时生成 cyclic shift reservation
-> cycle core final cells 先写入 reservedCells
-> 从 cycle core Body 向非 cycle 外枝继续传播
-> 可进入父节点旧格的相邻 Body 走旧格传递
-> 如果只有一个旧格候选，则即使 parent 还有正面占位让位邻居，也选择该旧格候选
-> 若旧格目标已被本 component 已分配 Body 预定，则回退为侧向携带
-> 若回退后仍目标格冲突，则 terminal / invalid
-> 侧向分支或歧义分支继承父节点 direction
-> 对同 request / 同方向重复输入去重
-> 对不同 request 或不同方向 root terminal / conflict
-> 追加 BehaviorMovementContribution(SourceKind = ForcedAdjacencyConstraint)
-> Movement Contribution Reducer
-> Movement Solve
-> Forced Adjacency Constraint post-solve final distance = 1 validation for CanMove outcomes
-> Movement Plan Build
-> Plan Arbitration
-> Commit
```

无向移动语义：

```text
root Body 收到 direction D
root Body 属于某个强制相邻约束 body component
传播树中可明确填入父 Body 旧格的相邻 Body 使用 parentCell - childCell
侧向 / 歧义分支继承父 Body direction
```

同 Body 内强制相邻约束 edge 在 movement scope 中忽略。RigidBody 内部整体移动仍由 Body / HardEdge / RigidBody 路径负责。

当前支持多连接和分叉：

```text
A--B
B--C
B--D
```

推或移动 B 时，A / B / C / D 同属 movement scope。能形成旧格传递的边按旧格规则移动，侧向分支按父节点 direction 携带移动。

当前支持最小 simple cycle core：

```text
A--B
|  |
D--C
```

当 root 位于 cycle core 上，且 root direction 指向 cycle core 上相邻 Body 的旧格时，cycle core 先生成 cyclic shift reservations。环本体占位完成后，外枝再按现有 old-cell / carry 规则从 cycle core 向外传播；外枝 old-cell target 若已被 cycle core reserved，则回退为 carry parent direction。

当 root 位于 cycle core 上，但 root direction 不指向 cycle core 相邻 Body 的旧格时，系统不做顺序位移，而是把整个 connected component 按 root direction 平移。系统为 component 内每个 Body 预定 `old cell + root direction`，并为除 root 外的 Body 追加同方向 `BehaviorMovementContribution`。

当 root 不在 cycle core 上，但它是直接连接 cycle core 的外枝，且相邻 cycle Body 能按 root direction 进入环内相邻 Body 的旧格时，系统保留 root 原始 movement，并以该相邻 cycle Body 作为 entry 生成 cyclic shift reservations。

当 root 通过唯一非 cycle 外枝链触达 simple cycle core 时，该 cycle core 作为牵引环加入同一 movement scope。系统先为牵引路径按现有 old-cell / carry 规则生成 reservation 和 contribution，再以路径末端连接的 cycle Body 作为 entry：entry 能按牵引路径末端 anchor motion direction 进入环内相邻旧格时生成 cyclic shift；entry 不能进入环内相邻旧格但整个已触达牵引路径与 cycle core 可稳定同方向携带时，未分配的 cycle core 与挂在 cycle core 上的被动外枝按 anchor motion direction 平移。牵引路径本身存在分叉、多入口、带 chord、多 cycle 或需要全局搜索的 component deterministic terminal / invalid；挂在 cycle core 上但不在牵引路径上的被动外枝不构成牵引路径分叉。

已确认但当前实现仍需补齐的复杂牵引环样例：simple cycle core 同时带右上外枝链 `A/B/C` 和左下外枝链 `S0/S1/S2`。当右上外枝链 root `A` 向下推动时，右上外枝链压入环，环按顺时针 cyclic shift 让位，左下外枝链随挂点移动；当 `A` 向右推动时，确认后态为 `A` 向右、`B` 位于 `A` 左侧、`C` 位于 `B` 下方，环与左下外枝链到达样例二图示位置。样例二不能解释为无环旧格补位、刚体平移或“除 root 外整体平移”的泛化规则；它是带 simple cycle core 的牵引环传播结果。两种结果都必须保持所有强制相邻 edge 的最终 Manhattan distance = 1。

```text
样例一：A 向下

前：
.   .   .   .   A
.   .   .   .   B
.   R6  R7  R0  C
.   R5  .   R1  .
S0  R4  R3  R2  .
S1  .   .   .   .
S2  .   .   .   .

后：
.   .   .   .   .
.   .   .   .   A
.   R5  R6  R7  B
S0  R4  .   R0  C
S1  R3  R2  R1  .
S2  .   .   .   .
.   .   .   .   .
```

```text
样例二：A 向右

前：
.   .   .   .   A   .
.   .   .   .   B   .
.   R6  R7  R0  C   .
.   R5  .   R1  .   .
S0  R4  R3  R2  .   .
S1  .   .   .   .   .
S2  .   .   .   .   .

后：
.   .   .   .   B   A
.   R6  R7  R0  C   .
.   R5  .   R1  .   .
S0  R4  R3  R2  .   .
S1  .   .   .   .   .
S2  .   .   .   .   .
.   .   .   .   .   .
```

当前 decider 会在本 tick 内先把 `ConstraintBodyEdge` 转成 `NativeParallelMultiHashMap<Entity, ConstraintBodyNeighbor>` adjacency，并把 root movement contribution 建成 `inputIndicesByBody`。每个 connected component 通过 BFS / DFS 遍历一次后记录为 processed；同 component 内的 root input 在第一次遍历中统一做 conflict / duplicate 判定。这样 v1 的强制相邻约束 scope 收集保持在 `O(V + E + R)` 量级，其中 `R` 是当前 tick 的 root contribution 数，不为每个 Body 反复扫描全量 edge。

`BehaviorMovementContributionLinkMode.DrivesLinkedMovement` 表示该 Body movement 可被 relation material 消费，用于扩展本次 movement scope。`None` 表示只参与当前 Body 的普通 movement 聚合。Forced Adjacency Constraint 只识别 movement 行为，不读取 concrete Move / Push request type，也不区分 actor / subject / target 的业务身份。

`PushableTag` 或 `Movement.Pushable` 不改变强制相邻约束语义。它们只影响 MovePush 是否能为外部推动创建 ready tick PushRequest；PushRequest 一旦进入标准 movement contribution，Forced Adjacency Constraint 仍按同一套几何传播规则处理。scope 外 Pushable blocker 场景下，距离校验不会在 MovePush blocked-by-pushable handler 之前把原始 source request 标成 `ForcedAdjacencyInvalidCorrection`，否则 downstream `PushRequest` 会被吞掉。即使被 pushable blocker 阻挡的是同一 request 传播链末端的依赖 Body，而 root / 上游 Body 自身在 Solve 中是 `CanMove`，Movement Plan Build 也会因为同 request 已存在当前 tick `BlockedByPushable` outcome 而跳过这些 `CanMove` plan，避免原 request 产生半截位移提交。

## 设计边界

Forced Adjacency Constraint 可以读：

```text
SimulationTick
TickPipelineEvent
BehaviorMovementContribution
GraphEdge + ForcedAdjacencyConstraintEdgeTag
GridPosition
BodyMember / BodyMemberOwner<RigidBodyScopeTag>
MovementCapabilityQuery.CanTranslate
PendingDestroy / EntityLifecycle.CanUse
```

Forced Adjacency Constraint 可以写：

```text
BehaviorMovementContribution(SourceKind = ForcedAdjacencyConstraint)
BehaviorForcedAdjacencyConstraintGenerated
BehaviorRequestTerminal
request-owned BehaviorTraceRecord
```

Forced Adjacency Constraint 不能写：

```text
GridPosition
GraphEdge
ForcedAdjacencyConstraintEdgeTag
BodyMember
BehaviorConsequencePlan
BehaviorResult
ActiveGameplayEffect
OwnedGameplayTag
TransientEventTag / transient event entity
Presentation view / cue
```

旧 `SnakeTendonRelations`、`LeaderOffset*`、`FollowerOffset*` 只保留在 Runtime World Editor layout 读取兼容路径中。正式求解、正式 edge tag、source kind、新 layout 字段、Path 和测试不再把固定一格相邻约束描述为 snake / tendon / leader / follower。

## 当前问题

```text
当前只做 simple cycle core 顺序位移、simple cycle connected component 平移 fallback、直接外枝 cycle push 和唯一外枝链牵引环；不做复杂占位图搜索、多入口牵引、分叉牵引、多环、带弦环、质量 / joint / force / velocity 模型。
当前实现会把“simple cycle core + 两条外枝链”的确认样例判成 `unsupported-cycle` / `ForcedAdjacencyInvalidCorrection`，尚未支持右上外枝链压入环时的顺时针 cyclic shift，也尚未支持右推时的样例二后态。样例二后态不能通过新增一条脱离环传播的普通整体平移路径绕过当前系统，后续实现需要在现有 Forced Adjacency Constraint 求解内补齐。
同一 component 的不同 request 或不同方向 root movement 先 terminal / conflict；后续若要合并同方向不同 request，需要独立定义优先级和测试。
verbose 诊断日志保留在代码中；`[DEBUG-forced-adjacency]` 会输出到 Unity Console，包含 root、endpoint、body edge、component、same-body ignore、conflict、distance validation 和 terminal reason。
```

## 下一步

```text
1. 如果要支持多环、带弦环、多入口牵引、分叉牵引或全局占位搜索，单独定义分叉优先级、环方向、Pushable defer 和多 root 合并规则。
2. 为“simple cycle core + 两条外枝链”的确认样例补 OpenSpec 任务、EditMode 测试和实现，先覆盖 A 向下与 A 向右两个方向。
3. 如果要把强制相邻约束能力完全 GE 化并在 RWE 中由 GE 管理保存，需要通过 GameplayEffect / Relation adapter 的独立 change 定义。
```

## 测试清单

```text
BehaviorForcedAdjacencyConstraintTests
ForcedAdjacencyConstraint_ChainMoveAddsOldCellContributions
ForcedAdjacencyConstraint_ChainTurnCommitsOldCellPropagation
ForcedAdjacencyConstraint_MiddleSidePushMovesChainAsOneBar
ForcedAdjacencyConstraint_EndPushUsesOldCellPropagation
ForcedAdjacencyConstraint_BranchMovesOneOldCellPathAndCarriesSideBranch
ForcedAdjacencyConstraint_BranchWithSingleOldCellCandidateStillFollows
ForcedAdjacencyConstraint_BentOldCellPropagationFallsBackToCarryWhenTargetCellReserved
ForcedAdjacencyConstraint_CycleRootEnteringNeighborOldCellCyclicShifts
ForcedAdjacencyConstraint_CycleRootEnteringOppositeNeighborOldCellCyclicShiftsReverse
ForcedAdjacencyConstraint_CycleRootDirectionOutsideNeighborOldCellsTranslatesComponent
ForcedAdjacencyConstraint_CycleTranslationMovesBranchWithComponent
ForcedAdjacencyConstraint_CycleBranchFallsBackToCarryWhenOldCellReservedByCore
ForcedAdjacencyConstraint_CycleDirectBranchPushRotatesCore
ForcedAdjacencyConstraint_UniqueTractionBranchCyclicShiftsCycle
ForcedAdjacencyConstraint_UniqueTractionBranchTranslatesWhenEntryCannotShift
ForcedAdjacencyConstraint_BranchingTractionPathFails
ForcedAdjacencyConstraint_MultiEntryTractionPathFails
ForcedAdjacencyConstraint_RigidBodyEndpointMovesWholeBodyAndLinkedBody
ForcedAdjacencyConstraint_SameBodyEdgeIgnored
ForcedAdjacencyConstraint_MultipleRootsDifferentDirectionsConflict
ForcedAdjacencyConstraint_SameRequestSameDirectionDoesNotDuplicateContribution
ForcedAdjacencyConstraint_SeparatedEdgeTouchedByMoveFails
ForcedAdjacencyConstraint_WallBlockerPreventsPartialCommit
ForcedAdjacencyConstraint_PushableBlockerCreatesPushRequestWithoutPartialCommit
ForcedAdjacencyConstraint_DependentPushableBlockerCreatesPushRequestWithoutDistanceTerminal
ForcedAdjacencyConstraint_DoesNotWriteGridGraphPlanResultOrPresentationFacts
```

## 手动端到端验证

```text
1. 打开 MovePushDebug 或等价 debug scene。
2. 用 Runtime World Editor 放置 A、B、C、D，位置建议 A(-1,0)、B(0,0)、C(0,1)、D(1,0)。
3. 切换 ForcedAdjacency 工具，点击 A 再点击 B，点击 B 再点击 C，点击 B 再点击 D。
4. 推或移动链条端点并转弯，确认后续节点进入前一节点旧格。
5. 侧向推中段身体，确认链条按同方向携带移动且不分离。
6. 创建四节点 simple cycle，从环上节点朝相邻旧格移动，确认环本体按 cyclic shift 位移。
7. 在 simple cycle 某个节点挂外枝，重复 6，确认外枝不能抢环本体 reserved cell，必要时回退为 carry parent direction。
8. 让 simple cycle 环上节点朝非相邻旧格方向移动，确认整个 connected component 按 root direction 平移。
8.1 给 simple cycle 挂外枝后重复 8，确认外枝同方向平移且不分离。
9. 让直接挂在 simple cycle 上的外枝 root 推动相邻 cycle Body 进入环内旧格，确认 cycle core 顺序位移且 root 原始 movement 保留。
9.1 用唯一非 cycle 外枝链触达 simple cycle，确认 cycle core 作为牵引环参与 movement scope。
9.2 调整方向让牵引路径触发 cyclic shift，确认环本体按顺序位移。
9.3 调整方向让牵引路径触发同方向平移 fallback，确认牵引路径和环本体不分离。
9.4 给牵引路径增加分叉或第二入口，确认 request terminal / invalid，不做全局搜索。
9.5 创建 `R0-R7` simple cycle core，并挂右上外枝链 `A/B/C` 与左下外枝链 `S0/S1/S2`；从 `A` 向下推，确认右上外枝链压入环、环顺时针 cyclic shift、左下外枝链随挂点移动。
9.6 在同一布局中从 `A` 向右推，确认后态与样例二一致：`A` 向右，`B` 位于 `A` 左侧，`C` 位于 `B` 下方，环与左下外枝链到达图示位置，所有强制相邻 edge 仍保持距离 1。
10. 创建 RigidBody endpoint，再通过强制相邻约束连接外部 tile，确认移动作用到整个 Body。
11. 制造 scope 外 Pushable blocker，确认先走 downstream PushRequest，不出现半成品提交。
12. 制造 wall blocker，确认整个相关 movement failed / blocked，不部分提交。
13. 保存并重新放置包含多个 `ForcedAdjacencyRelations` 的 layout，确认关系通过 GraphCreateRequest 重建。
14. 放置旧 `SnakeTendonRelations` layout，确认兼容读取后重建为强制相邻约束。
15. 在 Unity Console 查看 `[DEBUG-forced-adjacency]`，确认日志能说明 root、component、edge、cycle、reserved cell、blocked、terminal / distance reason。
```

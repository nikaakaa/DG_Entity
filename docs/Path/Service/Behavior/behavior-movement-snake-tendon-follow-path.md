# Behavior Movement Snake Tendon Follow 路径

## 目的

Snake Tendon Follow 是 Service / Behavior 的 Movement 业务族模块，当前业务语义按无向 `SnakeLink` 理解。代码落地名仍沿用 `SnakeTendonEdgeTag`，但 `GraphEdge.A` / `GraphEdge.B` 在 movement 求解中是 unordered endpoint，不再表示 leader / follower。

它位于 current tick movement contribution producer 之后、Movement Contribution Reducer 之前。系统读取 current tick `BehaviorMovementContribution(LinkMode = DrivesLinkedMovement)` 与已落地的 `GraphEdge + SnakeTendonEdgeTag`，把 endpoint 归一到所属 `Body`，沿无向 SnakeLink body graph 从 root Body 向外传播本 tick movement direction：能明确填入父 Body 旧格的相邻 Body 使用 `parentCell - childCell` 方向，侧向分支或歧义分支继承父 Body 方向。最终位移仍由 Movement Reducer / Solve / Plan / Arbitration / Commit 决定。

传播时会记录本次 component 内已分配 Body 的 proposed final endpoint cell。旧格蛇行候选如果会进入已预定 final cell，先回退为继承父 Body direction；若回退后仍会与已预定目标格重叠，则本次 request terminal / invalid。这个检查只影响本次 SnakeLink movement contribution 生成，不写 GridPosition，也不绕过后续 Plan Arbitration。

SnakeLink 不是长期 RigidBody，也不写 Body authority。它只在本 tick 的 movement 求解里形成传播 scope。scope 内 Body 相互占用目标格时，由现有 Movement Solve 的 co-moving 逻辑判断共同移动和腾格；scope 外 Pushable blocker 仍走 `BlockedByPushable -> PushRequestCreated` 路径；墙或不可推动 blocker 阻止整个相关 movement，不允许部分提交。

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
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：Snake Tendon Follow 只读已落地的 `GraphEdge + SnakeTendonEdgeTag`，并把 A/B 当作无向 endpoint。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Snake Tendon Follow 依赖 Relation Protocol 把外部 SnakeLink 创建 / 删除入口收口到 Graph request，求解系统只读落地后的 edge。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Snake Tendon Follow 只读 endpoint `GridPosition`；最终 grid 写入仍由 Commit 完成。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Snake Tendon Follow 把 endpoint 归一到 `RigidBodyScopeTag` Body；单 tile 作为自己的 Body。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Snake Tendon Follow 输出 `BehaviorMovementContribution` 后，仍交给 Movement Reducer / Solve / Plan Build / Arbitration / Commit。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push producer 写标准 movement contribution；Snake Tendon Follow 只消费 contribution，不读取 actor / subject / target 业务身份，也不读取 concrete Move / Push request type。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Snake Tendon Follow 通过 request-owned Trace 记录 contribution / blocked / unresolved，不让 Trace 参与求解。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Reducer 文档依赖本路径说明 SnakeLink contribution 在 reducer 前产生，且 reducer 不成为通用蛇身求解器。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 依赖本路径说明 SnakeLink 点击链接只服务 debug 验证，不是最终玩家 UI。

## 当前组件

```text
SnakeTendonEdgeTag
BehaviorSnakeTendonFollowGenerated
BehaviorSnakeTendonFollowContributionInput
BehaviorSnakeTendonFollowBodyMemberSnapshot
BehaviorSnakeTendonFollowEndpointSnapshot
BehaviorSnakeTendonFollowEdgeSnapshot
BehaviorSnakeTendonFollowCorrectionOutput
BehaviorSnakeTendonFollowTerminalOutput
BehaviorSnakeTendonFollowTerminalDetail
BehaviorMovementContributionSourceKind.SnakeTendonFollow
```

`SnakeTendonEdgeTag` 是 Graph edge 上的 SnakeLink tag：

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
   -> BehaviorSnakeTendonFollowSystem
   -> BehaviorMovementContributionReducerSystem
-> BehaviorConsequenceRuleSystemGroup
   -> BehaviorMovementSolveSystem
-> BehaviorConsequencePlanBuildSystemGroup
   -> BehaviorSnakeTendonDistanceValidationSystem
   -> BehaviorMovementPlanBuildSystem
-> BehaviorPlanArbitrationSystemGroup
-> BehaviorCommitSystemGroup
```

`BehaviorSnakeTendonFollowSystem` 挂在 `BehaviorConsequenceReduceSystemGroup`，并 `UpdateAfter(BehaviorRopeConstraintSystem)`、`UpdateBefore(BehaviorMovementContributionReducerSystem)`。`BehaviorSnakeTendonDistanceValidationSystem` 挂在 `BehaviorConsequencePlanBuildSystemGroup`，并 `UpdateBefore(BehaviorMovementPlanBuildSystem)`。它们不是新的 primary stage，也不绕过 Movement pipeline。

## 当前流程

```text
MovePush / approved movement producer
-> BehaviorMovementContribution(LinkMode = DrivesLinkedMovement)
-> Snake Tendon Follow collect current tick contribution + moving BodyMember snapshot + SnakeTendonEdgeTag graph snapshot
-> endpoint -> Body 归一
-> 按 tick 构建无向 Body adjacency 与 input-by-Body 索引
-> 从 root Body 做 BFS / DFS 构建传播树
-> 可进入父节点旧格的相邻 Body 走旧格蛇行
-> 若旧格目标已被本 component 已分配 Body 预定，则回退为侧向携带
-> 若回退后仍目标格冲突，则 terminal / invalid
-> 侧向分支或歧义分支继承父节点 direction
-> 对同 request / 同方向重复输入去重
-> 对不同 request 或不同方向 root terminal / conflict
-> 追加 BehaviorMovementContribution(SourceKind = SnakeTendonFollow)
-> Movement Contribution Reducer
-> Movement Solve
-> Snake Tendon post-solve final distance = 1 validation for CanMove outcomes
-> Movement Plan Build
-> Plan Arbitration
-> Commit
```

无向移动语义：

```text
root Body 收到 direction D
root Body 属于某个 SnakeLink body component
传播树中可明确填入父 Body 旧格的相邻 Body 使用 parentCell - childCell
侧向 / 歧义分支继承父 Body direction
```

同 Body 内 SnakeLink 在 movement scope 中忽略。RigidBody 内部整体移动仍由 Body / HardEdge / RigidBody 路径负责。

当前支持多连接和分叉：

```text
A--B
B--C
B--D
```

推或移动 B 时，A / B / C / D 同属 movement scope。能形成旧格传递的边按蛇行移动，侧向分支按父节点 direction 携带移动。环通过 visited / edge count 稳定识别；当前不做自然轮转、占位传播、环方向选择、无限转圈或刚体平移伪装，触达环时 terminal / invalid。

当前 decider 会在本 tick 内先把 `SnakeBodyEdge` 转成 `NativeParallelMultiHashMap<Entity, SnakeBodyNeighbor>` adjacency，并把 root movement contribution 建成 `inputIndicesByBody`。每个 connected component 通过 BFS / DFS 遍历一次后记录为 processed；同 component 内的 root input 在第一次遍历中统一做 conflict / duplicate 判定。这样 v1 的 SnakeLink scope 收集保持在 `O(V + E + R)` 量级，其中 `R` 是当前 tick 的 root contribution 数，不为每个 Body 反复扫描全量 edge。

`BehaviorMovementContributionLinkMode.DrivesLinkedMovement` 表示该 Body movement 可被 SnakeLink material 消费，用于扩展本次 movement scope。`None` 表示只参与当前 Body 的普通 movement 聚合。Snake Tendon Follow 只识别 movement 行为，不读取 concrete Move / Push request type，也不区分 actor / subject / target 的业务身份。

`PushableTag` 或 `Movement.Pushable` 不改变 SnakeLink 语义。它们只影响 MovePush 是否能为外部推动创建 ready tick PushRequest；PushRequest 一旦进入标准 movement contribution，Snake Tendon Follow 仍按同一套几何传播规则处理。scope 外 Pushable blocker 场景下，距离校验不会在 MovePush blocked-by-pushable handler 之前把原始 source request 标成 `SnakeTendonInvalidCorrection`，否则 downstream `PushRequest` 会被吞掉。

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
代码落地名仍是 SnakeTendonEdgeTag / SnakeTendonFollow；业务语义已按 SnakeLink 无向连接解释。
当前不做环旋转、复杂占位图搜索、自然转圈、质量 / joint / force / velocity 模型。
同一 component 的不同 request 或不同方向 root movement 先 terminal / conflict；后续若要合并同方向不同 request，需要独立定义优先级和测试。
verbose 诊断日志保留在代码中；`[DEBUG-snake-tendon]` 会输出到 Unity Console，包含 root、endpoint、body edge、component、same-body ignore、conflict、distance validation 和 terminal reason。
```

## 下一步

```text
1. 如果要把代码命名从 SnakeTendon* 正式重命名为 SnakeLink*，单独列出组件、系统、测试、RWE、layout 兼容和 Path 更新。
2. 如果要支持自然轮转 / 占位传播，单独定义分叉优先级、环方向、Pushable defer 和多 root 合并规则。
3. 如果要把蛇键能力完全 GE 化并在 RWE 中由 GE 管理保存，需要通过 GameplayEffect / Relation adapter 的独立 change 定义。
```

## 测试清单

```text
BehaviorSnakeTendonFollowTests
SnakeLink_ChainMoveAddsTrailContributions
SnakeLink_ChainTurnCommitsTrailFollow
SnakeLink_MiddleSidePushMovesChainAsOneBar
SnakeLink_EndPushUsesTrailFollow
SnakeLink_BranchMovesOneTrailPathAndCarriesSideBranch
SnakeLink_BentTrailFallsBackToCarryWhenTargetCellReserved
SnakeLink_CycleFailsInsteadOfRigidTranslation
SnakeLink_RigidBodyEndpointMovesWholeBodyAndLinkedBody
SnakeLink_SameBodyEdgeIgnored
SnakeLink_MultipleRootsDifferentDirectionsConflict
SnakeLink_SameRequestSameDirectionDoesNotDuplicateContribution
SnakeLink_SeparatedEdgeTouchedByMoveFails
SnakeLink_WallBlockerPreventsPartialCommit
SnakeLink_PushableBlockerCreatesPushRequestWithoutPartialCommit
SnakeLink_DoesNotWriteGridGraphPlanResultOrPresentationFacts
```

## 手动端到端验证

```text
1. 打开 MovePushDebug 或等价 debug scene。
2. 用 Runtime World Editor 放置 A、B、C、D，位置建议 A(-1,0)、B(0,0)、C(0,1)、D(1,0)。
3. 切换 SnakeTendon 工具，点击 A 再点击 B，点击 B 再点击 C，点击 B 再点击 D。
4. 推或移动链条端点并转弯，确认后续节点进入前一节点旧格。
5. 侧向推中段身体，确认链条按同方向携带移动且不分离。
6. 创建四节点环，推其中任意节点，确认 request terminal / invalid，不刚体平移也不自然轮转。
7. 创建 RigidBody endpoint，再通过 SnakeLink 连接外部 tile，确认移动作用到整个 Body。
8. 制造 scope 外 Pushable blocker，确认先走 downstream PushRequest，不出现半成品提交。
9. 制造 wall blocker，确认整个相关 movement failed / blocked，不部分提交。
10. 保存并重新放置包含多个 SnakeLink 的 layout，确认关系通过 GraphCreateRequest 重建。
11. 在 Unity Console 查看 `[DEBUG-snake-tendon]`，确认日志能说明 root、component、edge、blocked、terminal / distance reason。
```

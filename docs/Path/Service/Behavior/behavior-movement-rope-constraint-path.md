# Behavior Movement Rope Constraint 路径

## 目的

Movement RopeConstraint 是 Service / Behavior 的 Movement 业务族模块，位于 movement contribution producer 之后、Movement Contribution Reducer 之前。它读取当前 tick 的 movement contribution、已有 `GraphEdge + RopeEdgeTag`、endpoint grid / lifecycle / movement capability snapshot，输出非权威 rope correction `BehaviorMovementContribution` 或 request terminal / Trace。

当前表达不可形变、整数格曼哈顿绳约束。无 edge definition ref 时使用默认定义：

```text
RestLengthCells = 1
MaxLengthCells = 1
SolverBudget = 16
RequiredEndpointTag = Ropeable
```

带 `RopeEdgeDefinitionRef` 的 edge 可引用静态 `BehaviorRopeDefinition`，例如 `LengthTwoId` 的 `MaxLengthCells = 2`。`RestLengthCells` 当前只用于状态 / 可视化语义，不产生弹性拉回；`Breakable` 当前只是静态占位，不触发 Graph lifecycle。

RopeConstraint 不新增 `RopeRequest`，不写 `GridPosition`，不创建 final plan，不写 `GraphEdge` / `RopeEdgeTag`，不创建 `BehaviorResult`，也不新增 private TickPipeline / EventBus / hidden queue / private commit / private result lifecycle。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/RopeConstraint/Components/BehaviorRopeConstraintComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/RopeConstraint/Semantics/RopeConstraintCapabilityQuery.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/RopeConstraint/Systems/BehaviorRopeConstraintSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/RopeConstraint/Systems/BehaviorRopePresentationBridgeSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Components/BehaviorMovementComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementSolveSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementPlanBuildSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/Systems/BehaviorConsequenceWriters.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorRopeConstraintTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：RopeConstraint 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：RopeConstraint 只在 BehaviorVm 授权 tick 内处理当前 tick movement contribution。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：RopeConstraint 通过 EntityLifecycle.CanUse 跳过不可用 request、edge、endpoint 和 body。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：RopeConstraint 只读已有 `GraphEdge + RopeEdgeTag`，不创建、删除或 retag graph edge。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：RopeConstraint 只读 endpoint `GridPosition`；最终 grid 写入仍由 Commit 完成。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：RopeConstraint 输出 `BehaviorMovementContribution` 后，仍交给 Movement Reducer / Solve / Plan Build / Arbitration / Commit。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：RopeConstraint 不创建 private plan；现有 GridDisplacement plan writer 支持同 request 的 rope correction 追加到当前 tick 同一 proposed plan。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：RopeConstraint 通过 request-owned Trace 记录 correction / blocked / unresolved，不让 Trace 参与求解。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：RopeConstraint 可通过只读 capability query 读取 GE 派生 tag view 表达 ropeable / movement lock，但 GE 不执行 rope 求解。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-contract-surface-path.md：Rope capability query 通过 Contract Surface 读取 `Ropeable` marker，并把 `RopeableTag` 保留为兼容入口。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Reducer 文档依赖本路径说明 rope correction 在 reducer 前产生，且 reducer 不成为通用 rope solver。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-contract-surface-path.md：Contract Surface 依赖本路径说明 RopeConstraint capability query 的公开语义读取边界。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Consequence Plan 文档依赖本路径说明 rope correction 不创建 private plan，而是追加到现有 GridDisplacement plan。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Presentation rope bridge 依赖本路径说明 rope relation facts 与 RopeDefinition 的只读投影边界。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 依赖本路径说明 Ropeable / rope edge debug 入口只服务于 rope constraint 验证，不参与 rope 求解。

## 当前组件

```text
RopeableTag
RopeConstraintGameplayTags.Ropeable
BehaviorRopeConstraintGenerated
BehaviorRopeConstraintContributionInput
BehaviorRopeConstraintEndpointSnapshot
BehaviorRopeConstraintEdgeSnapshot
BehaviorRopeConstraintCorrectionOutput
BehaviorRopeConstraintTerminalOutput
BehaviorRopeConstraintTerminalDetail
BehaviorRopeDefinition
BehaviorRopeDefinitionRegistry
RopeDefinitionId
RopeVisualStyleId
RopeEdgeDefinitionRef
BehaviorMovementContributionSourceKind.RopeConstraint
BehaviorMovementPlanBuildGenerated
```

`RopeableTag` 是 v0 兼容 tag；正式配置来源是 GE 表源中的 `GameplayEffectDefinition(可被绳子拉动)` + `GameplayEffectGrantedTag(Ropeable)`，运行时由 `OwnedGameplayTag(Ropeable)` 表达。RopeConstraint 只通过 `RopeConstraintCapabilityQuery` 读取 ropeable 和 movement translation lock，不直接比较 active effect 或 concrete spec id。

## 当前系统

```text
BehaviorConsequenceResolveSystemGroup
-> BehaviorConsequenceInputSystemGroup
   -> movement contribution producer
-> BehaviorConsequenceReduceSystemGroup
   -> BehaviorRopeConstraintSystem
   -> BehaviorMovementContributionReducerSystem
-> BehaviorConsequenceRuleSystemGroup
   -> BehaviorMovementSolveSystem
-> BehaviorConsequencePlanBuildSystemGroup
   -> BehaviorMovementPlanBuildSystem
-> BehaviorPlanArbitrationSystemGroup
-> BehaviorCommitSystemGroup
```

RopeConstraint 挂在 `BehaviorConsequenceReduceSystemGroup`，并 `UpdateBefore(BehaviorMovementContributionReducerSystem)`。它不是新的 primary stage。

## 当前流程

```text
MovePush / approved movement producer
-> BehaviorMovementContribution
-> RopeConstraint collect current tick contribution + RopeEdgeTag graph snapshot
-> BehaviorRopeConstraintDecider bounded propagation
-> rope correction BehaviorMovementContribution(SourceKind = RopeConstraint)
-> Movement Contribution Reducer
-> Movement Solve
-> Movement Plan Build
-> Plan Arbitration
-> Commit
```

active / passive endpoint 只是 propagation round 内角色：

```text
当前轮已有 proposed movement 的 endpoint = active
通过 RopeEdgeTag 被影响的另一端 = passive
passive correction 可在后续 bounded round 中成为新的 active movement
```

当前按 edge 的 `MaxLengthCells` 判断违反：

```text
abs(dx) + abs(dy) <= MaxLengthCells
```

若 proposed movement 后仍满足最大长度，不输出 correction。若超过最大长度且 passive endpoint ropeable / can translate / available，则输出同方向 cardinal correction。若任一 endpoint 不可用、不可 ropeable、不可 translate，或同 endpoint correction 冲突、两端主动 movement 不兼容、预算内不稳定，则通过 `BehaviorRequestTerminalWriter` 标记 blocked / failed / unresolved，并写 request-owned Trace。

## 与 Movement Solve / Plan Build 的关系

RopeConstraint 本身不提交 plan。为了让同一 request 的 rope correction 进入同一最终 movement plan，`BehaviorMovementPlanBuildSystem` 当前按 subject body 使用 `BehaviorMovementPlanBuildGenerated` 做生成幂等，而不再用 request 上的 `BehaviorConsequencePlanGenerated` 阻止同 request 的后续 body plan effect 追加。

当 rope chain 同方向移动时，Movement Solve 在检查外部 blocker 时会把“同 tick 已有同方向 movement reduction 的 blocker body”视为正在离开的旧格子，避免 B 要进入 C 旧格子时被 C 阻挡。这个判断只读 current tick reduction，不写 GridPosition，也不改变 Plan Arbitration / Commit 的最终 authority 边界。

## 设计边界

RopeConstraint 可以读：

```text
SimulationTick
TickPipelineEvent
BehaviorMovementContribution
GraphEdge + RopeEdgeTag
GridPosition
BodyMember / BodyMemberOwner<RigidBodyScopeTag>
OwnedGameplayTag(Ropeable / TranslationLocked) through query
RopeableTag
PendingDestroy / EntityLifecycle.CanUse
```

RopeConstraint 可以写：

```text
BehaviorMovementContribution(SourceKind = RopeConstraint)
BehaviorRopeConstraintGenerated
BehaviorRequestTerminal
request-owned BehaviorTraceRecord
```

RopeConstraint 不能写：

```text
GridPosition
GraphEdge
RopeEdgeTag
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
当前静态 registry 已支持默认长度 1 与长度 2 测试定义，尚未接入正式 Luban RopeDefinition 表源。
当前只支持 cardinal correction，不支持 diagonal、弹性、摆动、旋转、断绳或力学 *2 模型。
当前使用 definition SolverBudget；复杂环和冲突以 unresolved / terminal 收口。
Ropeable 已有 GE generated provider 配置源；`RopeableTag` 仍为测试 / 迁移兼容入口。
```

## 下一步

```text
1. 如需可变 ropeLength，新增 edge data authority 或静态 metadata proposal。
2. 如需 attach / detach / throw rope，新增 Relation Protocol / Graph lifecycle 边界 proposal。
3. 如需 UI 调试入口，在 Runtime World Editor 只创建 approved graph request 或只读 inspection，不让 Presentation 写 domain facts。
4. 如需更强求解，单独定义多绳节点拓扑、预算、冲突 detail 和 plan atomicity。
5. 如需移除 `RopeableTag` 兼容入口，先确认所有测试和调试入口已通过 GE apply / OwnedGameplayTag 表达 Ropeable。
```

## 测试清单

```text
BehaviorRopeConstraintTests
RopeConstraint_NoContributionProducesNoCorrection
RopeConstraint_NoRopeEdgeProducesNoCorrection
RopeConstraint_SlackMovementProducesNoCorrection
RopeDefinition_InvalidLengthCombinationIsRejected
RopeDefinition_MissingReferenceResolvesDefaultDefinition
RopeConstraint_ViolatedRopeCreatesPassiveCorrection
RopeConstraint_ImmovableEndpointBlocksRelatedMovement
RopeConstraint_ReadsOwnedGameplayTagWithoutConcreteRopeableTag
RopeConstraint_SameEndpointSameDirectionCorrectionsMerge
RopeConstraint_OpposingCorrectionsBecomeUnresolved
RopeConstraint_PerpendicularCorrectionsBecomeUnresolvedWithoutDiagonal
RopeConstraint_ChainPropagationCreatesFollowupCorrections
RopeConstraint_CycleBudgetDoesNotHangAndMarksUnresolved
RopeConstraint_CorrectionEntersMovementReducer
RopeConstraint_DoesNotCreateDeleteOrRetagGraphEdge
RopeConstraint_DoesNotWriteGridPlanResultOrTransientEvent
RopeConstraint_CorrectionsCanShareOneMovementPlanAndCommitTogether
RopeConstraint_WallBlocksRequiredCorrectionAndPreventsPartialCommit
RopeConstraint_ChainWallBlockPreventsPartialCommit
RopeConstraint_ArbitrationConflictRejectsRelatedSetWithoutPartialCommit
RopeConstraint_LengthTwoDefinitionAllowsSlackMovement
RopeConstraint_LengthTwoDefinitionCreatesCorrectionAfterMaxLengthViolation
GeneratedRopeableGameplayEffectApply_GrantsOwnedTag
```

## 手动端到端验证

```text
1. 创建 A / B / C 三个 grid entity，均带 GridPosition、GridPresenceTag、GridBlockerTag、StableEntityId、RopeableTag，并分别组成 RigidBody。
2. 创建已有 `GraphEdge + RopeEdgeTag` 连接 A-B、B-C。
3. 给 A 所属 body 产生一次向左 movement contribution。
4. 推进 BehaviorVm，确认 RopeConstraint 在 reducer 前给 B / C 所属 body 追加同方向 correction contribution。
5. 推进 reducer / solve / plan build / arbitration，再推进 Commit，确认 A / B / C 同 tick 分别移动到左侧相邻格。
6. 移除 B 的 RopeableTag 或施加 `Movement.TranslationLocked`，重复步骤 3，确认 request blocked / failed，且没有绕过不可移动端点生成 correction。
7. 制造 rope cycle 并降低测试预算或构造冲突，确认不会卡死，且进入 unresolved / terminal。
8. 全程确认没有创建、删除或 retag `GraphEdge` / `RopeEdgeTag`，没有在 RopeConstraint 阶段写 `GridPosition`。
```

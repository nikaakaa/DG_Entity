# Behavior Consequence Plan 路径

## 目的

Behavior Consequence Plan 是 Service / Behavior 链路中位于 claim arbitration 和 commit 之间的通用后果计划层。

它解决：

```text
BehaviorAcceptedClaimIntent
-> Consequence Resolve
-> BehaviorConsequencePlan + BehaviorGridDisplacementEffect + BehaviorPlanConflictKey
-> Plan Arbitration
-> accepted plan
-> Commit
```

Plan 层不是 Motion 层，不是新的请求入口，也不是权威事实来源。它只把已通过 claim arbitration 的 request，按当前 Domain facts 和派生视图求解成非权威 plan / effect，或在已批准的业务范围内创建后续标准 request；最终 `GridPosition` 仍只由 Commit 写入。

当前实现支持 `GridDisplacement`，并在 rigid body grid displacement rule 中扩展 Move / Push v1 的 ready tick request 连锁。rebound、rope、rotate、damage、tag write、relation change、merge / queue / additive plan 都不在本路径实现。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Components/BehaviorConsequencePlanComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Systems/BehaviorRigidBodyGridDisplacementResolveSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Systems/BehaviorPlanArbitrationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Systems/BehaviorServiceSystemGroups.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorConsequencePlanTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorMovePushTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Consequence Plan 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Consequence Plan 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Consequence Resolve / Plan Arbitration 只在 TickPipelineEvent.Flags 包含 BehaviorVm 时处理 proposed plan；Commit 仍通过 Commit flag 写事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Consequence Resolve 通过 EntityLifecycle.CanUse 跳过 PendingDestroy / 不可用 body、member 和 blocker，不直接创建 DestroyRequest 或 PendingDestroy。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Consequence Resolve 和 Plan Arbitration 不创建 transient event；loser / blocked / failed detail 写入 BehaviorRequestTerminal，后续 Trace 另开 change。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Rigid body grid displacement rule 只读取 resolver 输出的 Body<RigidBodyScopeTag> 与 BehaviorResolvedMember，不写 BodyMember、BodyDirtyTag 或 BodySourceTag。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Rigid body grid displacement rule 读取 GridPosition 和 GridSpatialIndex 的 blocker 快照判断目标 cell；自身旧格不作为 blocker。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Consequence Plan 消费 BehaviorRequest、BehaviorAcceptedClaimIntent、BehaviorResolvedBody / BehaviorResolvedMember 和 request-result lifecycle 的 terminal 契约。
## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Runtime / Request / Resolver / Claim 链路把 accepted request 交给 Consequence Plan；Plan 只写 plan / effect / terminal，不写权威事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit 依赖 accepted consequence plan 和 grid displacement effects 作为唯一 GridPosition 提交输入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push consequence resolve 依赖当前 plan / terminal / conflict key 契约，并保证 downstream push 位移不写入当前 request plan。

## 当前组件

```text
BehaviorConsequencePlanId
BehaviorConsequencePlanKind
BehaviorConsequencePlanStatus
BehaviorConsequencePlan
BehaviorGridDisplacementEffect
BehaviorGridDisplacementInput
BehaviorConsequencePlanGenerated
BehaviorConsequencePlanArbitrated
BehaviorPlanConflictKind
BehaviorPlanConflictKeyKind
BehaviorPlanConflictKey
BehaviorPlanArbitrationLoserDetail
BehaviorPushRequestInput
BehaviorPushRequestDedupeKey
BehaviorPushCausalitySample
```

`BehaviorConsequencePlanKind` v0 只定义 `GridDisplacement`。不预留未实现的 Move / Push / Rebound / Rotate enum 值，避免未批准语义提前进入长期接口。

`BehaviorGridDisplacementInput` 是 request 上的显式方向输入。rigid body grid displacement v0 不再从 legacy `BehaviorRequest.Payload` 推导方向；缺少 `BehaviorGridDisplacementInput` 或方向为零时，request 进入 `BehaviorRequestTerminal(Failed, ConsequenceFailed, MissingDirection)`。

`Payload` 只保留为 legacy / Param0 占位，不是 direction、target 或技能参数系统。完整 params / 配置表解释仍需独立 change。

## 当前系统

```text
BehaviorConsequenceResolveSystemGroup
-> BehaviorRigidBodyGridDisplacementResolveSystem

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

## 当前流程

Rigid body grid displacement：

```text
BehaviorRequest + BehaviorAcceptedClaimIntent
-> 读取 BehaviorResolvedBody / BehaviorResolvedMember
-> 只接受 Body<RigidBodyScopeTag>
-> 读取方向输入
-> 读取每个 member 的 GridPosition
-> 读取 GridSpatialIndex blocker 快照
-> 忽略同一 resolved body 成员旧格 blocker
-> 外部 blocker 命中时写 BehaviorRequestTerminal(Blocked, ConsequenceBlocked)
-> 目标 cell 可用时写一个 BehaviorConsequencePlan(Proposed)
-> 为每个 member 写一个 BehaviorGridDisplacementEffect
-> 为每个 effect 写 WriteGridPosition / OccupyGridCell / MoveTarget conflict key
```

Move / Push v1 扩展分支：

```text
外部 blocker 带 PushableTag
-> 不生成当前 request 的 downstream displacement plan
-> 创建标准 BehaviorRequest(Push)
-> 添加 BehaviorRequestReadyTick(current tick + 1)
-> 添加 BehaviorPushRequestInput / BehaviorPushRequestDedupeKey / BehaviorPushCausalitySample
-> 当前 request 写 BehaviorRequestTerminal(Succeeded, PushRequestCreated)
```

后续 PushRequest 到 ready tick 后重新经过 resolver / claim / consequence / plan / commit，并按 ready tick 的当前 GridPosition / GridSpatialIndex 重新判定。

目标格、写入 `GridPosition` 和 MoveTarget 冲突的入口是 `BehaviorPlanConflictKey`。Claim 阶段的 `CurrentGridCell` v0 只表示 member 当前 cell 的资源锁候选，不能替代目标格或写事实冲突模型。

失败路径：

```text
缺少方向输入
缺少 resolved body
缺少 accepted intent
member 缺少 GridPosition
缺少可读取 GridSpatialIndex
-> BehaviorRequestTerminal(Failed, ConsequenceFailed)
```

Blocked / Failed 都只标记 request terminal，不直接创建 `BehaviorResult`。最终 result 仍由 `BehaviorRequestResultLifecycleSystem` 创建。

Plan Arbitration v0：

```text
同 tick BehaviorConsequencePlan(Proposed)
-> 同一 request 多 plan：整体 rejected
-> 同一 WriteGridPosition key 多 plan：priority / stable sort / request id / plan id 选 winner
-> 同一 OccupyGridCell key 多 plan：priority / stable sort / request id / plan id 选 winner
-> 同一 MoveTarget key 多 plan：priority / stable sort / request id / plan id 选 winner
-> 任一 conflict key 冲突导致整个 loser plan rejected
-> loser request 写 BehaviorRequestTerminal(Rejected, PlanRejected)
-> 非冲突 plan 可并行 accepted
```

Plan Arbitration 只读取 `BehaviorPlanConflictKey`、priority、stable sort、request id 和 plan id；不读取 claim candidate 来推断目标格冲突，也不从行为类型、effect 或 ECS query 顺序临时推断 winner。它不写 `GridPosition`，不创建 `BehaviorResult`，不恢复 runtime，不写 Tree / Graph / Body / Destroy / GameplayTag 权威事实。

## 与 Commit 的关系

Commit 只消费：

```text
BehaviorConsequencePlan(Status = Accepted, PlanKind = GridDisplacement)
BehaviorGridDisplacementEffect
BehaviorAcceptedClaimIntent
```

Commit 会重新校验：

```text
request id 匹配
plan tick == 当前 SimulationTick
target 可用
target 当前 GridPosition == effect.FromCell
effect count > 0
同 request 只有一个 accepted plan
```

任一 effect 校验失败时，Commit 不写任何 partial `GridPosition`，只写 `BehaviorRequestTerminal(Failed, CommitFailed)`。

## 设计边界

Consequence Plan 可以写：

```text
BehaviorConsequencePlan
BehaviorGridDisplacementEffect
BehaviorPlanConflictKey
BehaviorConsequencePlanGenerated
BehaviorConsequencePlanArbitrated
BehaviorRequestTerminal
标准 BehaviorRequest(Push)
BehaviorRequestReadyTick
BehaviorPushRequestInput
BehaviorPushRequestDedupeKey
BehaviorPushCausalitySample
```

Consequence Plan 可以读：

```text
SimulationTick
TickPipelineEvent
BehaviorRequest
BehaviorAcceptedClaimIntent
BehaviorResolvedBody
BehaviorResolvedMember
BodyTag<RigidBodyScopeTag>
GridPosition
GridSpatialIndex
PushableTag
PendingDestroy / EntityLifecycle.CanUse
```

Consequence Plan 不能写：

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
Payload 只是 legacy / Param0 占位，不再作为方向输入，也不是长期 params 契约。
GridSpatialIndex 仍是 tick 快照；同一个 resolve 不尝试读取 Commit 后的新位置，后续 PushRequest 到 ready tick 后重新读取当前快照。
Move / Push v1 只实现 ready tick request 连锁，不实现 AtomicPushChain 或 PushBackfill。
Trace 还未结构化，v0 loser / failure detail 只是 terminal detail 文本。
```

## 下一步

```text
1. 独立 change 接入真实 request params / 配置表方向输入。
2. 独立 change 扩展 AtomicPushChain 或 PushBackfill。
3. 独立 change 扩展 rebound / rope / rotate。
4. 独立 change 设计结构化 Trace。
5. 如需 damage / tag / relation / destroy effect，按 effect 类型单独扩展 Plan / Commit 边界。
```

## 测试清单

```text
BehaviorConsequencePlan_DataExpressesMultiEffectRequestPlan
BehaviorConsequencePlan_UnacceptedRequestDoesNotGeneratePlan
BehaviorConsequencePlan_RigidBodyDisplacementCreatesEffectPerMember
BehaviorConsequencePlan_OwnOldCellDoesNotBlockRigidDisplacement
BehaviorConsequencePlan_ExternalBlockerMarksBlockedTerminal
BehaviorConsequencePlan_MissingDirectionMarksFailedTerminal
BehaviorConsequencePlan_LegacyPayloadDoesNotProvideDirection
BehaviorConsequencePlan_MissingMemberGridPositionMarksFailedTerminal
BehaviorConsequencePlan_ArbitrationAcceptsNonConflictingPlans
BehaviorConsequencePlan_SameTargetConflictSelectsDeterministicWinner
BehaviorConsequencePlan_SameTargetCellConflictSelectsStableWinner
BehaviorConsequencePlan_MoveTargetConflictSelectsDeterministicWinner
BehaviorConsequencePlan_ArbitrationUsesConflictKeysNotEffectGuessing
BehaviorConsequencePlan_SameRequestMultiplePlansRejectsRequest
BehaviorConsequencePlan_LoserUsesRequestResultLifecycle
BehaviorConsequencePlan_CommitWritesMultiMemberGridPosition
BehaviorConsequencePlan_ResolveAndArbitrationDoNotWriteAuthorityFacts
MoveIntoPushableBlockerCreatesReadyPushWithoutDownstreamPlan
PushIntoPushableBlockerCreatesNextReadyPush
EquivalentDownstreamPushRequestsAreDeduplicatedButOpposingDirectionsAreNotCancelled
```

## 手动端到端验证

```text
1. 创建两个 rigid body source entity，并通过 HardEdgeTag 组成同一个 Body<RigidBodyScopeTag>。
2. 给两个 member 添加 GridPosition + GridPresenceTag + GridBlockerTag + StableEntityId。
3. 创建 BehaviorRequest，让 resolver 输出该 rigid body 与两个 members。
4. 让 request 通过 claim arbitration，获得 BehaviorAcceptedClaimIntent。
5. 给 request 添加 BehaviorGridDisplacementInput(Direction = +X)。
6. 推进包含 BehaviorVm 的 tick，并确保 GridSpatialIndex 已在授权 tick 中构建过。
7. 确认生成一个 BehaviorConsequencePlan(Proposed)、两个 BehaviorGridDisplacementEffect 和对应 WriteGridPosition / OccupyGridCell / MoveTarget conflict keys。
8. 推进 Plan Arbitration，确认 plan 变为 Accepted。
9. 推进 Commit tick，确认两个 member 的 GridPosition 同 tick 原子更新。
10. 再放置一个外部 blocker 到目标 cell，重走流程，确认 request 进入 Blocked，且两个 member 都不移动。
11. 推进 request-result lifecycle，确认 Succeeded / Blocked 最终 BehaviorResult 由 lifecycle 产生，而不是 Plan 或 Commit 直接创建。
12. 再创建一个只有 Payload = 1、没有 BehaviorGridDisplacementInput 的 request，确认不会生成 plan / effect / conflict key，并以 MissingDirection 终止。
```

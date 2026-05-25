# Move / Push 业务路径

## 目的

Move / Push v1 是当前 Behavior Service 的第一条可手动端到端验证业务链路。

它验证：

```text
MoveRequest / PushRequest 都是标准 BehaviorRequest
Move / Push 命中空格时只生成当前 request 的 GridDisplacement plan
Move / Push 命中不可推动 blocker 时只让当前 request blocked
Move / Push 命中 PushableTag blocker 时创建后续 ready tick PushRequest
后续 PushRequest 重新经过 request gate、declaration、resolver、claim、consequence、plan arbitration、commit 和 result lifecycle
source request 不等待 downstream request 成败
Commit 仍是 GridPosition 的唯一权威写入口
```

该路径不实现同 tick `AtomicPushChain`，不实现 `PushBackfill`，不实现传送带、风场、自动球、push vector 合成 / 抵消，也不新增 EventBus、独立 Motion 层或 Commit 旁路。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Ability/Components/AbilityComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/Core/Components/BehaviorRequestComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/Core/Systems/BehaviorRequestReadyTickGateSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/Core/Systems/BehaviorMovePushRequestDeclarationSystems.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Components/BehaviorConsequencePlanComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Systems/BehaviorRigidBodyGridDisplacementResolveSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Systems/BehaviorPlanArbitrationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Commit/Systems/BehaviorGridPositionCommitSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugScenario.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlaytestConsole.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorMovePushTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Move / Push 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Move / Push 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：ready tick gate、declaration、consequence resolve 和 plan arbitration 只在 BehaviorVm 授权下处理；Commit 只在 Commit 授权下写 GridPosition。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Move / Push 通过 EntityLifecycle.CanUse 跳过 PendingDestroy / 不可用 body、member 和 blocker，不直接创建 DestroyRequest 或 PendingDestroy。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Move / Push 不创建 transient event；push-created、blocked 和 failed 只写 BehaviorRequestTerminal，后续 Trace 单独设计。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Move / Push 通过 TargetScopedBody + RigidBodyScopeTag 解析 push subject / actor body，并读取 BehaviorResolvedBody / BehaviorResolvedMember。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Move / Push consequence resolve 读取 GridPosition 和 GridSpatialIndex blocker 快照，按 ready tick 的当前事实重新判定。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Move / Push 复用标准 BehaviorRequest、request gate、declaration、resolver、claim、terminal 和 request-result lifecycle 契约。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Move / Push 在 Consequence Resolve 中生成当前 request 的 plan / terminal，或创建后续 ready tick PushRequest；downstream 位移不写入当前 plan。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Move / Push 的真实 GridPosition 写入只来自已 accepted 的 GridDisplacement plan。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：MovePushDebug playtest 通过标准 Move / Push 业务链路验证 request、ready tick、push 和 commit。

## 当前组件

```text
BehaviorMovePushRequestTypes
BehaviorMovePushSourceKind
BehaviorRequestReadyTick
BehaviorRequestWaitingForReadyTick
BehaviorPushRequestInput
BehaviorPushRequestDedupeKey
BehaviorPushCausalitySample
BehaviorGridDisplacementInput
PushableTag
MoveDirection
GridDirection
```

`BehaviorRequestReadyTick` 是标准 request 上的 gate 数据，不是独立队列。未到 ready tick 时，gate 只添加或更新 `BehaviorRequestWaitingForReadyTick`，后续 declaration / resolver / claim / consequence / plan / commit 都通过 `BehaviorRequestStageFilter.IsReadyForStage` 跳过该 request。

`BehaviorPushRequestInput` 保存 direction、source request id、source entity 和 causality 样本。它不是权威事实，Commit 不读取它。

`BehaviorPushRequestDedupeKey` 保存 ready tick、request type、push subject、direction、source kind 和 stable sort key。v1 只做完全等价去重，不做 vector 合成、抵消或距离增益。

## 当前系统

```text
BehaviorRequestGateSystemGroup
-> BehaviorRequestReadyTickGateSystem
-> BehaviorRequestTagGateSystem

BehaviorRuntimeRequestDeclarationSystemGroup
-> BehaviorMoveRequestDeclarationSystem
-> BehaviorPushRequestDeclarationSystem

BehaviorConsequenceResolveSystemGroup
-> BehaviorRigidBodyGridDisplacementResolveSystem

BehaviorPlanArbitrationSystemGroup
-> BehaviorPlanArbitrationSystem

BehaviorCommitSystemGroup
-> BehaviorGridPositionCommitSystem
```

Move declaration 从 `MoveDirection` 转成显式 `BehaviorGridDisplacementInput`，并添加 `BehaviorResolveWithTargetScopedBody` 与 `BehaviorResolveScope<RigidBodyScopeTag>`。Push declaration 从 `BehaviorPushRequestInput.Direction` 转成 `BehaviorGridDisplacementInput`，同样声明 target scoped rigid body resolver。

Declaration 不解析目标、不生成 claim、不写 plan、不写事实。

## 当前流程

Move 到空格：

```text
BehaviorRequest(Move)
-> ready gate 通过
-> declaration 添加 direction / resolver scope
-> resolver 输出 rigid body / member
-> claim arbitration accepted
-> consequence resolve 读取 GridSpatialIndex，目标格无外部 blocker
-> 生成当前 request 的 BehaviorConsequencePlan + BehaviorGridDisplacementEffect + BehaviorPlanConflictKey
-> plan arbitration accepted
-> Commit 写 actor / body member 的 GridPosition
-> request-result lifecycle 产生当前 MoveRequest 的 BehaviorResult
```

Move 命中不可推动 blocker：

```text
BehaviorRequest(Move)
-> consequence resolve 发现目标格有外部 blocker 且无 PushableTag
-> 当前 request 写 BehaviorRequestTerminal(Blocked, ConsequenceBlocked)
-> 不创建 PushRequest
-> 不生成当前 request 的 displacement plan
```

Move 命中可推动 blocker：

```text
BehaviorRequest(Move)
-> consequence resolve 发现目标格有 PushableTag blocker
-> 创建标准 BehaviorRequest(Push)
-> 添加 BehaviorRequestReadyTick(当前 tick + 1)
-> 添加 BehaviorPushRequestInput / BehaviorPushRequestDedupeKey / BehaviorPushCausalitySample
-> 当前 MoveRequest 写 BehaviorRequestTerminal(Succeeded, PushRequestCreated)
-> 当前 MoveRequest 不等待 downstream push result
-> 当前 MoveRequest 不写 downstream displacement plan
```

Push 到 ready tick 后：

```text
BehaviorRequest(Push)
-> ready gate 移除 BehaviorRequestWaitingForReadyTick
-> push declaration 写 direction / resolver scope
-> resolver / claim / consequence / plan / commit 重新按当前事实处理
```

Push 命中空格时移动 push subject。Push 命中不可推动 blocker 时 blocked。Push 命中 PushableTag blocker 时创建下一跳 ready tick PushRequest，并让当前 PushRequest 以 `PushRequestCreated` succeeded terminal 结束。

## 去重规则

创建后续 PushRequest 前，consequence resolve 查询现有未 terminal 的 `BehaviorRequest + BehaviorPushRequestDedupeKey`。

等价 key：

```text
ReadyTick
RequestTypeId
PushSubject
Direction
SourceKind
```

命中等价 request 时，不创建第二份 PushRequest，只在代表 request 的 `BehaviorPushCausalitySample` buffer 中追加来源样本。相反方向不是等价 key，因此不会被抵消成零向量。

## 设计边界

Move / Push 可以写：

```text
BehaviorRequestDeclaration
BehaviorGridDisplacementInput
BehaviorRequestWaitingForReadyTick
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

Move / Push 可以读：

```text
SimulationTick
TickPipelineEvent
BehaviorRequest
MoveDirection
BehaviorPushRequestInput
BehaviorAcceptedClaimIntent
BehaviorResolvedBody
BehaviorResolvedMember
BodyTag<RigidBodyScopeTag>
GridPosition
GridSpatialIndex
PushableTag
StableEntityId
PendingDestroy / EntityLifecycle.CanUse
```

Move / Push 不能写：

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

真实位移只能由 `BehaviorGridPositionCommitSystem` 根据 accepted plan 写入。ready tick、source、causality 和 dedupe 数据只用于 request gate、declaration、调试和去重，不进入 Commit 判定。

`MovePushDebugScenario` 只作为 playtest fixture 创建 actor / box / blocker 的最小 Grid、Pushable 和 RigidBody 测试事实。它的 `Move Right` 只创建标准 `BehaviorRequest(Move)` 和 `MoveDirection`，`Full Tick` 只创建 `TickDriverRequest`；actor / box / blocker 的实际移动仍必须由本路径中的 resolver、plan arbitration 和 commit 完成。

## 当前问题

```text
PushableTag 当前是 Domain/Ability 的最小事实，尚未有完整 MovementPermission / PushPower / PushWeight 规则。
PushRequest ready cost 固定为 current tick + 1，未配置化。
source request succeeded + PushRequestCreated 只表示后续 request 已创建，不表示 blocker 已移动。
没有 PushBackfill，因此经典推箱子式尾端成功回传不在 v1。
没有结构化 Trace，当前通过 terminal reason/detail 和 causality buffer 调试。
```

## 下一步

```text
1. 独立 change 设计 MovementPermission / PushPower / PushWeight。
2. 独立 change 设计 PushBackfill 或 AtomicPushChain。
3. 独立 change 设计传送带 / 风场 / PushOnEnter。
4. 独立 change 设计结构化 Trace。
```

## 测试清单

```text
MovePushRequestDataUsesStableTypesAndExplicitPushMetadata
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
EquivalentDownstreamPushRequestsAreDeduplicatedButOpposingDirectionsAreNotCancelled
GateAndConsequenceDoNotWriteAuthorityFacts
MovePushDebugPlaytest_MoveRight_CreatesStandardMoveRequestWithoutMovingActor
MovePushDebugPlaytest_FullTick_CreatesTickDriverRequestOnly
```

## 手动端到端验证

```text
1. 创建 actor，actor 前方为空，输入 move，确认 actor 在 Commit tick 后移动一格。
2. 创建 actor，actor 前方是不可推动 blocker，输入 move，确认 actor 不动且 request blocked。
3. 创建 actor，actor 前方是带 PushableTag 的 box，输入 move，确认当前 tick 创建带 ready tick 的标准 PushRequest，actor 不直接递归推动整条链。
4. 推进到 ready tick，确认 box 的 PushRequest 重新进入 request gate / declaration / resolver / claim / consequence / plan / commit。
5. box 前方为空时，确认 box 在自己的 Commit tick 后移动。
6. 在 ready tick 前移动 box 或改变 blocker，确认后续 PushRequest 按新 GridPosition / GridSpatialIndex 重新判定。
7. 创建两个连续 pushable，确认每个 request 只创建下一跳或提交自己的一步，不在一个 request 中一次性提交整条链。
8. 让 downstream push blocked，确认 upstream 的 PushRequestCreated succeeded 结果不回滚。
9. 确认 Inspector / Entity Debugger 中可以看到标准 BehaviorRequest(Push)、BehaviorRequestReadyTick、BehaviorPushRequestInput 和 source / causality 数据。
10. 确认整个流程没有绕过 TickPipeline、Plan Arbitration、Commit 或 EntityLifecycle。
11. 在 MovePushDebug 中点击 `Setup Push Box`、`Move Right`、`Full Tick`，确认 downstream `BehaviorRequest(Push)` 出现但 actor 不在当前 request 中直接递归推动 box。
12. 再点击 `Full Tick`，确认 box 通过自己的 ready tick PushRequest 进入本路径并由 Commit 移动。
```

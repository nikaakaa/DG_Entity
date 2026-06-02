# Behavior Structured Trace 路径

## 目的

Behavior Structured Trace 是 Behavior Pipeline 的只读诊断记录。它解释 request 在 Runtime / Gate / Resolver / Claim / Movement / Plan / Commit / Lifecycle 中经历了什么，但不成为 EventBus、调度路径、权威事实、Presentation cue 或 ResultLifecycle 的替代品。

第一版 Trace 使用 request-owned dynamic buffer：

```text
BehaviorRequest
-> BehaviorTraceRecord buffer
-> Runtime World Editor 只读展示
```

Trace 记录可以跨 tick 保留在 request 上，便于调试 Move / Push 派生、plan source、claim winner / loser、neutralized / unresolved、commit success / failure 和最终 result emitted。超过 `BehaviorTraceCapacity.MaxRecords` 时，writer deterministic 删除最旧记录并保留最近记录。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/Components/BehaviorTraceComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/BehaviorTraceWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/BehaviorRequestTerminalWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/BehaviorPlanSourcePropagator.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/Systems/BehaviorProgramRuntimeAdvanceSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Core/Systems/BehaviorRequestReadyTickGateSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Policy/Systems/BehaviorRequestTagGateSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Output/BehaviorResolverOutput.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Claim/Systems/BehaviorClaimCandidateSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Claim/Systems/BehaviorClaimArbitrationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Systems/BehaviorMovementContributionReducerSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementSolveSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementPlanBuildSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/Systems/BehaviorMovePushRequestDeclarationSystems.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushMovementContributionSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushBlockedByPushableSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/Systems/BehaviorPlanArbitrationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorGridPositionCommitSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/Systems/BehaviorRequestResultLifecycleSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorStructuredTraceTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Trace 记录 request 创建、ready tick gate、tag gate、resolver、claim 和 result lifecycle 的阶段，但不替代 request / terminal / result 契约。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Trace 记录 plan proposed、source association、accepted / rejected loser 和 plan reason，不参与 Plan Arbitration。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Trace 记录 contribution、reduction、neutralized、unresolved、solve outcome 和 movement failure，不创建 movement 旁路。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Trace 记录 commit applied / failed，但 GridPosition 仍只由 Commit 写入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Trace 记录 Move / Push declaration 和 push-created source / downstream 关联，不替代 downstream PushRequest。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Trace 第一版不是 transient event，不调用 TransientEventWriter，不新增 EventBus / Channel。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 只读展示最近 Move / Push request trace，不把 trace 当权威状态。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Runtime / Request / Resolver / Claim / Lifecycle 写入 Trace 来解释阶段原因。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Consequence Plan / Plan Arbitration 写入 Trace 来解释 plan、source 和 loser。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Reducer / Solve / Plan Build 写入 Trace 来解释 movement 合成和失败。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：RopeConstraint 写 request-owned Trace 记录 correction / blocked / unresolved，但 Trace 不参与 rope 求解和调度。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-forced-adjacency-constraint-path.md：Forced Adjacency Constraint 写 request-owned Trace 记录 correction / blocked / unresolved，但 Trace 不参与强制相邻约束求解和调度。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit 写入 Trace 来解释 commit success / CommitFailed。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 写入 Trace 来解释 declaration、contribution 和 push-created 关联。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Transient Event 文档依赖该边界说明 Trace 不是 event center。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 读取 Trace buffer 做 debug inspection。

## 当前组件

```text
BehaviorTraceStage
BehaviorTraceKind
BehaviorTraceRecord
BehaviorTraceSettings
BehaviorTraceStageId
BehaviorTraceKindId
BehaviorTraceCapacity
BehaviorTraceWriter
RuntimeWorldEditorTraceSnapshot
```

`BehaviorTraceRecord` 的结构化字段：

```text
Tick
Stage
Kind
ModuleId
StageId
KindId
RequestId
RequestEntity
RelatedRequestId
RelatedRequestEntity
PlanId
TargetEntity
Cell
Reason
Detail
Label
```

`Detail` 是短 `FixedString64Bytes` 调试文本，不是可扩展 gameplay payload。Trace 不保存 callback、delegate、system type、query filter 或通用参数字典。

## 当前流程

```text
Request 创建 / gate / resolver / claim / movement / plan / commit / lifecycle
-> 在原 BehaviorRequest entity 上追加 BehaviorTraceRecord
-> 如果没有 buffer，由 BehaviorTraceWriter 添加 buffer
-> 如果超过 MaxRecords，删除最旧记录
-> Runtime World Editor 读取最新 trace snapshot
```

`BehaviorTraceSettings` 是可选 singleton。没有该 singleton 时 Trace 默认开启；存在且 `Enabled = 0` 时，`BehaviorTraceWriter.Append` 直接 no-op，不创建 `BehaviorTraceRecord` buffer。调用方不需要散落自己的 trace 开关判断，Trace 关闭后 request terminal、BehaviorResult、Plan Arbitration、Commit 和 Presentation cue 结果必须保持等价。

terminal 写入与 Trace 之间的耦合由 `BehaviorRequestTerminalWriter.TrySet` 强制：每次写 `BehaviorRequestTerminal` 都同步 `BehaviorTraceWriter.Append` 一条对应阶段的 trace record。`TryMark` 用于已经独立 append 过完整 trace 的场景（PlanArb representative request、Commit 成功路径），其余 12 个 terminal 写入点统一通过 `TrySet`。Plan source 扇出通过 `BehaviorPlanSourcePropagator.Propagate` 调 helper，意味着 source request 与 representative request 共享同一 stage / kind / reason / detail，且 PlanArb 拒绝传播现在也带 `PlanId`。

Move / Push 派生 PushRequest 时：

```text
source MoveRequest
-> Trace(Module / ModuleDiagnostic, module-owned PushRequestCreatedTraceKind, RelatedRequestEntity = downstream PushRequest)
downstream PushRequest
-> Trace(Module / ModuleDiagnostic, module-owned PushRequestCreatedTraceKind, RelatedRequestEntity = source MoveRequest)
```

Movement reduction 和 plan source：

```text
同 tick source request contribution
-> Trace(MovementReducer / ContributionAdded)
-> reduction 后代表 request Trace(MovementReducer / Reduced)
-> neutralized / unresolved source request Trace(MovementReducer / Neutralized 或 Unresolved)
-> CanMove plan build Trace(PlanBuild / PlanProposed)
-> 每个 BehaviorConsequencePlanSource 对 source request Trace(PlanBuild / SourceAssociated)
```

Commit 和 lifecycle：

```text
Commit success
-> Commit 写 GridPosition / BehaviorCommitApplied / terminal
-> Trace(Commit / Applied)
-> request-result lifecycle 创建 BehaviorResult
-> Trace(RequestLifecycle / ResultEmitted)
```

## 设计边界

Trace 可以写：

```text
BehaviorTraceRecord buffer
```

Trace 可以读：

```text
BehaviorRequest
BehaviorRequestId
BehaviorConsequencePlanId
BehaviorResultClassId
BehaviorResultReasonId
```

Trace 不能写：

```text
GridPosition
TreeChild
GraphEdge
BodyMember
PendingDestroy
DestroyRequest
BehaviorResult
BehaviorRuntime state
TransientEventTag / transient event entity
BehaviorPresentationNodeView
PresentationDisplacementCue
PresentationDestroyingCue
PresentationDestroyedCue
GameplayTag authoritative facts
```

Trace 不能做：

```text
resolver 选择
claim winner / loser 决策
movement solve 决策
plan arbitration
commit 校验或提交
runtime 恢复
presentation materialization
event dispatch / subscription
```

## 当前问题

```text
Trace 第一版只显示最新 request 的最新 trace，不提供完整 timeline UI。
Trace 第一版只保留 request-owned buffer，不做全局搜索索引。
Trace Detail 仍是短文本；长期 ReasonId / DebugCode 体系可独立设计。
```

## 下一步

```text
1. 如需要完整 timeline，先设计只读 debug query / view，不新增事件中心。
2. 如需要跨 request 搜索，先设计 request-owned buffer 的 debug index，不让 index 参与执行。
3. 如需要更稳定 reason code，单独整理 terminal detail / ReasonId / Trace detail 的长期模型。
```

## 测试清单

```text
BehaviorStructuredTraceTests
BehaviorRequestLifecycleTests
BehaviorPropagationResolverTests
BehaviorClaimArbitrationTests
BehaviorConsequencePlanTests
BehaviorCommitTests
BehaviorMovePushTests
RuntimeWorldEditorTests
```

## 手动端到端验证

```text
1. 运行 `DG Entity/Debug/Setup Move Push Playtest`。
2. Play `BootStrap` 进入 `MovePushDebug`。
3. 放置 `Actor(0,0)`，前方为空，执行 Move Right + Full Tick，确认 Actor 移动，Debug UI 显示 request created / resolved / plan accepted / commit applied / result emitted trace。
4. 放置 `Wall(1,0)`，执行 Move Right + Full Tick，确认 Actor 不动，Debug UI 显示 blocked trace。
5. 放置 `PushBox(1,0)`，执行 Move Right + Full Tick，确认 source MoveRequest 显示 push-created trace，downstream PushRequest 显示 related source trace。
6. 再 Full Tick 一次，确认 PushRequest 的 plan / commit trace 完整，PushBox 位移仍由 Commit 产生。
7. 确认没有新增 EventBus、没有 transient BehaviorResult、没有 Presentation cue 由 Trace 触发。
```

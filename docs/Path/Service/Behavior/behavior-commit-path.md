# Behavior Commit 路径

## 目的

Behavior Commit 是 Service / Behavior 链路中把已仲裁、已接受的后果计划提交成权威事实的边界。

当前 Commit v0 已迁移为：

```text
只消费 accepted BehaviorConsequencePlan
只提交 BehaviorGridDisplacementEffect
只写 GridPosition
同一 plan 的多个 effect 原子提交
把 accepted plan 的 source association 同步传播为最终 terminal
只通过 BehaviorRequestTerminal 接入 request-result lifecycle
不把 BehaviorAcceptedClaimIntent 直接当作事实
不读取 claim candidate 或 plan conflict key 来重新仲裁
不执行 move / push / rebound / blocker 求解
不决定 GA Program 下一步
```

Commit 不是 GE。GameplayEffect 是一种会产生 modifier、tag operation 或 active effect operation 的业务系统；Commit 是所有已批准计划写入权威事实的阶段。后续 Attribute、GameplayTag、ActiveGameplayEffect、Destroy 或 Relation 变更都应先形成 typed plan，经 Plan Arbitration 后由对应 Commit 写事实。

旧 `BehaviorGridPositionCommitPlan` 不再保留为长期入口。

在 Gameplay Pipeline Contract 中，Commit 是唯一能写入对应权威事实的阶段。当前本路径只落地 `GridPosition` authority；GE、Attribute、Relation 或 Destroy 的 future commit 必须通过各自 OpenSpec 明确 owner path，不能由 adapter、resolver、plan 或 Presentation 旁路写入。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Commit/Components/BehaviorCommitComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Components/BehaviorMovementGridPlanComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorGridPositionCommitSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/Components/BehaviorTraceComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/BehaviorTraceWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/BehaviorRequestTerminalWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/BehaviorPlanSourcePropagator.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Systems/BehaviorServiceSystemGroups.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorCommitTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorStructuredTraceTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Behavior Commit 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Behavior Commit 读取 SimulationTick，并只在 TickPipelineEvent.Flags 包含 Commit 时写权威事实；系统挂在 TickServiceSystemGroup 内的 BehaviorCommitSystemGroup，顺序位于 Plan Arbitration 之后、request-result lifecycle 之前。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Behavior Commit 通过 EntityLifecycle.CanUse 判断 effect target 是否仍可用，target PendingDestroy 时只让 request 进入 CommitFailed，不直接创建 DestroyRequest 或写 PendingDestroy。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Behavior Commit v0 不创建 transient event；Behavior Trace 第一版是 request-owned buffer，不新增 EventBus。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Behavior Commit v0 写入目标实体的 GridPosition，GridSpatialIndex 在后续 TickEnd 授权阶段从权威 GridPosition 重建快照。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Commit 消费 BehaviorRequest、Plan Arbitration accepted 标记和 request-result lifecycle 契约，成功或失败只标记 terminal，不直接创建 BehaviorResult 或恢复 runtime；不再要求 BehaviorAcceptedClaimIntent。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Behavior Commit 只消费 Plan 模块中 Plan Arbitration 接受的 grid displacement plan / effect；Plan Arbitration 的冲突来源是 BehaviorPlanConflictKey，不再接受旧单 target commit plan。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Behavior Commit 只追加 commit success / failed Trace，不让 Trace 替代 Commit 校验或 GridPosition 写入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Behavior Commit 作为当前 Commit 阶段落地路径，受 authority ownership 与 adapter 禁止旁路写入约束。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 依赖 Behavior Commit 作为当前 GridPosition authority commit 落地路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Behavior Structured Trace 依赖 Commit 的 accepted plan 校验、BehaviorCommitApplied 和 terminal 传播契约。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Contribution Reducer 只产出最终 GridDisplacement plan，真实 GridPosition 写入仍由 Behavior Commit 完成。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 的真实 GridPosition 写入只通过 accepted GridDisplacement plan 进入 Behavior Commit，不读取 ready tick / causality / dedupe 数据。

## 数据契约

### BehaviorConsequencePlan

Commit 只处理：

```text
PlanKindId = Movement/Grid GridDisplacementPlan
Status = Accepted
CreatedTick = 当前 SimulationTick
```

同一个 request 在同 tick 内只能有一个 accepted plan 可提交。多个 accepted plan 会 deterministic fail，不按 query 顺序选择；Commit 会先把本 tick 的 accepted plan id 拍成临时快照，再写 terminal / trace / source propagation，避免结构变更后继续读取旧 DynamicBuffer handle。

如果 request 带有 `BehaviorConsequencePlanSource`，这些 source association 只用于把最终 Commit success / CommitFailed 传播到同一 final plan 的 source request。它们不是权威事实，不参与 GridPosition 写入，也不创建 `BehaviorResult`。

### BehaviorGridDisplacementEffect

每个 effect 表示一个非权威待提交位移：

```text
PlanId
RequestId
Target
FromCell
ToCell
```

一个 plan 可以包含多个 effect。Commit 会先校验同一 plan 的所有 effect，再统一写入目标 `GridPosition`。

### BehaviorCommitApplied

提交成功后在 request 上记录：

```text
BehaviorCommitApplied(PlanId, Tick, EffectCount)
BehaviorRequestTerminal(ResultClassId = Succeeded, ReasonId = None, ResultEmitted = 0)
```

同一 accepted plan 的所有非 terminal source request 同步写入 `BehaviorRequestTerminal(Succeeded)`。

成功路径与失败路径都通过 `BehaviorRequestTerminalWriter` 写本 request 的 terminal，并通过 `BehaviorPlanSourcePropagator.Propagate` 把同 final plan 的 source request 一并 terminal。Commit 不再保留本地 `PropagateTerminalToPlanSources` / `TerminalRequest` / `AddUnique` 实现；source request 与 representative request 共享同一 trace stage、kind、reason、detail，并由 helper 自带的 `EntityLifecycle.CanUse` + `HasComponent<BehaviorRequestTerminal>` 双守卫保证不覆盖既有 terminal。

随后由 `BehaviorRequestResultLifecycleSystem` 统一创建 `BehaviorResult(Succeeded)`。

### CommitFailed

提交失败时不写部分事实，只在原 request 上写：

```text
BehaviorRequestTerminal(ResultClassId = Failed, ReasonId = CommitFailed, ResultEmitted = 0)
```

如果失败发生在某个 accepted plan 的提交校验中，同一 accepted plan 的所有非 terminal source request 同步写入 `BehaviorRequestTerminal(Failed, CommitFailed)`。

失败原因细节当前写入 terminal detail；它不是权威领域事实。

## 运行阶段

当前顺序：

```text
TickPipelineEvent.Flags contains Commit
-> TickServiceSystemGroup
-> BehaviorPlanArbitrationSystemGroup
-> BehaviorCommitSystemGroup
-> BehaviorGridPositionCommitSystem（Movement/Grid commit adapter）
-> BehaviorRequestResultLifecycleSystem
```

无 `Commit` flag 时：

```text
accepted plan 保留
不写 GridPosition
不写 BehaviorRequestTerminal
不创建 BehaviorResult
不恢复 runtime
```

`BehaviorVm` flag 不是 Commit 写事实的必要条件。`BehaviorVm` 授权 runtime / request / resolver / claim / plan / lifecycle 等行为服务阶段；Commit 写事实使用 `Commit` flag。

## 当前流程

成功流程：

```text
BehaviorRequest
-> Consequence Resolve 产出 BehaviorConsequencePlan + BehaviorGridDisplacementEffect + BehaviorPlanConflictKey
-> Plan Arbitration 把 plan 标记为 Accepted
-> TickPipelineEvent.Commit
-> 校验 request 未 terminal 且未 BehaviorCommitApplied
-> 校验同 request 只有一个 accepted GridDisplacement plan
-> 校验 request id 与 plan request id 一致
-> 校验 CreatedTick == 当前 SimulationTick
-> 校验 request 带有当前 tick 的 BehaviorConsequencePlanArbitrated
-> 校验每个 effect target 可用
-> 校验每个 effect target 有 GridPosition
-> 校验每个 effect 当前 GridPosition == FromCell
-> 写所有 effect target 的 GridPosition = ToCell
-> plan.Status = Applied
-> 写 BehaviorCommitApplied
-> 追加 Trace(Commit / Applied)
-> 写 BehaviorRequestTerminal(Succeeded)
-> 写 associated source request 的 BehaviorRequestTerminal(Succeeded)
-> 后续 BehaviorRequestResultLifecycleSystem 创建 BehaviorResult(Succeeded)
```

失败流程：

```text
accepted plan 不合法或任一 effect target 不可用
-> 不写任何 GridPosition
-> 不写 BehaviorCommitApplied
-> 追加 Trace(Commit / Failed)
-> 写 BehaviorRequestTerminal(Failed, CommitFailed)
-> 如存在 accepted plan source association，写 associated source request 的 BehaviorRequestTerminal(Failed, CommitFailed)
-> 后续 BehaviorRequestResultLifecycleSystem 创建 BehaviorResult(Failed, CommitFailed)
```

已 terminal request 不会被 Commit 覆盖。缺少 accepted plan、缺少当前 tick Plan Arbitration accepted 标记、target PendingDestroy、target 缺少 GridPosition、CreatedTick 不匹配、当前 cell 与 FromCell 不一致、同一 request 多个 accepted plan，第一版都 deterministic failure。accepted plan 不再要求 `BehaviorAcceptedClaimIntent`。

## 与 GridSpatialIndex 的关系

Commit 写的是权威 `GridPosition`。`GridSpatialIndex` 是派生快照，不是写入入口。

边界如下：

```text
旧 GridSpatialIndex
-> Consequence Resolve 只读 blocker 快照
-> Plan Arbitration 接受 plan
-> Commit 写 GridPosition
-> TickEnd GridSpatialIndexBuildSystem 在 ActiveGameplay / Commit / Cleanup 授权下重建快照
-> 新查询反映提交后的 GridPosition
```

第一版不要求同 tick 同时读新旧两份索引；如果后续需要 rollback、预测或同 tick 新旧快照并存，应单独 OpenSpec 设计 read/write/swap 边界。

## 与 request-result lifecycle 的关系

Commit 不直接创建 `BehaviorResult`，也不恢复 runtime。

它只把原 request 推入 terminal：

```text
Commit success -> BehaviorRequestTerminal(Succeeded)
Commit failure -> BehaviorRequestTerminal(Failed, CommitFailed)
```

最终回链统一由 request-result lifecycle 处理：

```text
BehaviorRequestTerminal
-> BehaviorRequestResultLifecycleSystem
-> BehaviorResult
-> BehaviorResultResolveSystem
-> BehaviorRuntime 恢复、失败或按后续 result branch 配置跳转
```

GA result branch 属于 Program Runtime，不属于 Commit。Commit 不能根据结果选择下一步 behavior step。

## 设计边界

Behavior Commit v0 可以写：

```text
GridPosition
BehaviorCommitApplied
BehaviorRequestTerminal
BehaviorConsequencePlan.Status = Applied
```

Behavior Commit v0 可以读：

```text
SimulationTick
TickPipelineEvent
BehaviorRequest
BehaviorRequestTerminal
BehaviorConsequencePlanArbitrated
BehaviorConsequencePlan
BehaviorGridDisplacementEffect
BehaviorConsequencePlanSource
GridPosition
PendingDestroy / EntityLifecycle.CanUse
```

Behavior Commit v0 不能写：

```text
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
Presentation cue / view
```

Behavior Commit v0 不能做：

```text
目标解析
claim candidate 生成
claim arbitration
move / push / rebound / rope / blocker 求解
Plan Arbitration winner 选择
GA result branch
Trace 事件化
entity lifecycle 销毁
```

## 当前问题

```text
Commit 目前只支持 GridDisplacement effect。
Trace v0 已记录 Commit Applied / Failed；tick delta / rollback 不在 v0 范围内。
GameplayEffect / Attribute / Tag commit 尚未实现；GE 不能绕过 Plan / Commit 直接写权威事实。
```

## 下一步

```text
1. 独立 change 为 Attribute / GameplayTag / ActiveGameplayEffect / structure / destroy effect 扩展 typed plan 与 commit 类型。
2. 如需 rollback delta，仍需单独 OpenSpec。
3. 后续 rollback delta 仍需单独 OpenSpec。
```

## 测试清单

```text
BehaviorCommit_WritesAcceptedPlanEffectsAtomicallyAndMarksApplied
BehaviorStructuredTraceTests
BehaviorCommit_SuccessUsesLifecycleAndDoesNotResumeRuntimeDirectly
BehaviorCommit_MissingCommitFlagKeepsPlanAndFactsUnchanged
BehaviorCommit_DoesNotRequireBehaviorVmFlag
BehaviorCommit_AcceptedIntentWithoutPlanDoesNotInferFacts
BehaviorCommit_ProposedPlanDoesNotCommit
BehaviorCommit_RejectedPlanDoesNotCommit
BehaviorCommit_AcceptedPlanWithoutPlanArbitrationDoesNotCommit
BehaviorCommit_AcceptedPlanDoesNotRequireAcceptedIntent
BehaviorCommit_SuccessCompletesAssociatedSourcesThroughLifecycle
BehaviorCommit_FailureFailsAssociatedSources
BehaviorCommit_SourcePropagationDoesNotOverwriteTerminalSource
BehaviorCommit_TargetPendingDestroyFailsWithoutWritingFacts
BehaviorCommit_MissingGridPositionFailsWithoutWritingFacts
BehaviorCommit_SourceCellMismatchFailsWithoutWritingFacts
BehaviorCommit_PlanTickMismatchFailsWithoutWritingFacts
BehaviorCommit_TerminalRequestIsNotOverwritten
BehaviorCommit_SameRequestMultipleAcceptedPlansFailDeterministically
BehaviorCommit_MultipleAcceptedPlansFailurePropagatesToAllSources
BehaviorCommit_MultiEffectPlanWritesNoPartialFactOnFailure
BehaviorCommit_DoesNotWriteUnrelatedAuthorityFacts
```

## 手动端到端验证

```text
1. 在测试 world 中创建 runtime、BehaviorRequest 和两个 target。
2. 给两个 target 添加 GridPosition(A/B)。
3. 构造一个 BehaviorConsequencePlan(Status = Accepted, CreatedTick = current tick)。
4. 给 request 添加当前 tick 的 BehaviorConsequencePlanArbitrated。
5. 给该 plan 添加两个 BehaviorGridDisplacementEffect，分别从 A/B 指向 A'/B'。
6. 推进包含 Commit flag 的 tick 管线。
7. 确认两个 target GridPosition 原子变为 A'/B'。
8. 确认 request 只进入 BehaviorRequestTerminal(Succeeded)，Commit system 没有直接创建 BehaviorResult。
9. 推进 BehaviorVm 授权的 request-result lifecycle，确认生成 BehaviorResult(Succeeded)。
10. 再构造一个多 effect plan，其中一个 target 当前 GridPosition 不等于 FromCell。
11. 推进 Commit tick，确认所有 target GridPosition 都不变，request 进入 BehaviorRequestTerminal(Failed, CommitFailed)。
12. 再构造一个没有 BehaviorConsequencePlanArbitrated 的 accepted plan，确认 Commit 不提交也不写失败 terminal。
13. 确认没有写 TreeChild / GraphEdge / BodyMember / PendingDestroy / DestroyRequest / GameplayTag，也没有创建 transient event 或 Presentation cue。
```


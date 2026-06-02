# Simulation Tick 路径

## 目的

Simulation Tick 是当前 World 的玩法事实推进坐标；Tick Pipeline 是每次系统管线被打开时携带的阶段上下文。

它解决：

```text
玩法事实不跟随 Unity frame 偷偷变化
tick pipeline 每次 World update 都会打开
系统可以在暂停玩法时继续跑 cleanup / 被动阶段
测试可以手动打开一次 tick 管线
基础设施系统可以按当前 World tick 延迟提交
未来 AuthorityTick 可以和本地 SimulationTick 分离
```

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Tick/Components/TickComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Core/Components/CoreIdentityComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Event/Systems/TransientEventWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Tick/Systems/SimulationTickSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeDebugImGuiConsole.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/InfrastructureSystemTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：SimulationTick 组件、推进系统和 EditMode 测试需要通过 ECS asmdef 编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：SimulationTickSystem 通过 TransientEventWriter 创建 TickPipelineEvent，并由 EventCleanupSystem 清理。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：TreeLifecycleSystem 只在 TickPipelineEvent 包含 ActiveGameplay 时消费结构请求。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：Graph 生命周期和 incident index 应按 TickPipelineEvent 阶段消费，避免无输入帧偷偷改关系事实或索引。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：GridSpatialIndexBuildSystem 按 TickPipelineEvent 授权在 TickServiceSystemGroup / GameplayRelationUpdateSystemGroup 检查输入 fingerprint / dirty gate，只在空间查询输入变化时重建派生快照。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Deferred Destroy 使用当前 World 的 SimulationTick 决定标记 tick 和真实销毁 tick，并只在 Cleanup 阶段消费。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Runtime、Behavior Request / Result Lifecycle 和 Behavior Propagation Resolver 读取 TickPipelineEvent.Flags 中的 BehaviorVm / Cleanup 授权来处理 start/control/result/step/wait tick、terminal result emission、result cleanup 与 resolver request；无 BehaviorVm flag 时 BehaviorRequest 保留且不产生 BehaviorResolveResult / BehaviorResult。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Behavior Consequence Resolve 和 Plan Arbitration 读取 TickPipelineEvent.Flags 中的 BehaviorVm 授权，只处理未 terminal、ready gate 通过且 resolver 成功的 request / proposed plan；显式 claim winner 不是 Move / Push 默认前置条件。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement contribution、reduction、solve、plan build 和 MovePush blocked handler 只在 BehaviorVm 授权 tick 内处理当前 tick 数据。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：Movement RopeConstraint 只在 BehaviorVm 授权 tick 内读取 current tick contribution 和 rope graph snapshot。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-forced-adjacency-constraint-path.md：Forced Adjacency Constraint 只在 BehaviorVm 授权 tick 内读取 current tick movement contribution 和强制相邻约束 graph snapshot。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push ready tick gate、declaration、consequence resolve 和 plan arbitration 读取 BehaviorVm 授权；Commit 仍通过 Commit flag 写 GridPosition。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Rigid / Health Body SourceCommand、SourceDirty 兼容壳、GraphDirty、DirtyFromDestroy、Lifecycle 和 MemberOwnerIndex systems 只在授权 TickPipelineEvent 阶段工作，且 Body lifecycle 需要对应 `BodyDirtyTag<TScope>` 驱动；存在 scoped affected set 时优先通过 `GraphIncidentEdge` 做局部 reconcile，owner index 存在 affected set 时只 patch affected members / bodies，避免无授权帧、无输入变化或单点变化时触发全 scope Body / owner index rebuild。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 的 Body source command systems 只在 TickPipelineEvent.Flags 包含 ActiveGameplay 时消费 declare / revoke request。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：BehaviorPresentationNodeEmissionSystem、PresentationMaterializationSystem、BehaviorPresentationBodyMotionBridgeSystem 和 PresentationBodyAnimationSystem 需要在明确 tick / presentation 更新位置运行；body animation cue 必须在 EventCleanup 前被消费。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit v0 通过 TickPipelineEvent.Flags 中的 Commit 授权写 GridPosition，当前挂在 TickServiceSystemGroup 内的 BehaviorCommitSystemGroup，位于 Plan Arbitration 之后、request-result lifecycle 之前。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 依赖 TickPipeline 作为 request、state update、behavior、commit 和 presentation read 的统一授权边界。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Gameplay Effect Apply / Expire / Remove / View rebuild 通过 TickPipelineEvent.Flags 中的 ActiveGameplay 授权运行，duration 使用 SimulationTick。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Gameplay RigidBody relation adapter 通过 TickPipelineEvent.Flags 中的 ActiveGameplay 授权读取 GE tag view 并提交 source grant / hard edge request。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\health-body-relation-adapter-path.md：Gameplay HealthBody relation adapter 通过 TickPipelineEvent.Flags 中的 ActiveGameplay 授权读取 GE tag view 并提交 health source grant / release request。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：Runtime Debug Utility 只通过 TickDriverRequest 请求 TickPipeline，不直接写 SimulationTick 或 TickPipelineEvent。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 的 Full / Presentation / Cleanup Tick 按钮只创建 TickDriverRequest，不直接写 SimulationTick 或 TickPipelineEvent。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\debug-player-control-path.md：Debug PlayerControl 的自动 Full Tick 只创建 TickDriverRequest，不直接写 SimulationTick 或 TickPipelineEvent。

## 当前组件

```text
SimulationTick
AuthorityTick
TickPipelineFlags
TickDriverRequest
TickPipelineRequest
TickPipelineEvent
```

## 当前系统

```text
SimulationTickDriverSystem
SimulationTickSystem
TickBeginSystemGroup
TickDomainSystemGroup
TickServiceSystemGroup
TickCommitSystemGroup
TickEndSystemGroup
EventCleanupSystem
```

## 当前流程

```text
SimulationTickSystem OnCreate
-> 如果没有 SimulationTick singleton，创建 tick entity
-> 初始化 SimulationTick = 0

TickDriverRequest
-> SimulationTickDriverSystem
-> 每次 update 都生成一个 TickPipelineRequest
-> 没有外部 driver 请求时，默认 Flags = Cleanup, SourceId = 0
-> 有外部 driver 请求时，合并同一 Unity update 内所有请求的 TickPipelineFlags
-> SourceId 取最小值作为本次管线来源标识
-> 如果 Flags 为 None，默认降级为 Cleanup
-> 销毁所有 TickDriverRequest entity
-> 创建内部 TickPipelineRequest(Flags, SourceId)

TickPipelineRequest
-> SimulationTickSystem
-> 如果 Flags 包含 AdvanceSimulation，SimulationTick.Value += 1
-> 销毁所有 TickPipelineRequest entity
-> 通过 TransientEventWriter 发 TickPipelineEvent(Flags, SourceId)
-> TickBegin / TickDomain / TickService / TickCommit / TickEnd 分组获得本次管线执行授权
-> 具体系统再按 TickPipelineEvent.Flags 判断是否消费请求
-> EventCleanupSystem 清理 TickPipelineEvent
```

## 设计边界

```text
SimulationTick 表示当前 World 的玩法事实推进到第几个离散逻辑步
AuthorityTick 是 Core 层的权威确认 tick 数据边界，不由 SimulationTickSystem 推进
TickDriverRequest 是外部唯一管线请求契约，输入 / 固定频率 / 调试工具只能发请求，不直接改 SimulationTick
RuntimeDebugImGuiConsole 的 tick 按钮也只创建 TickDriverRequest
SimulationTickDriverSystem 每次 update 都会创建一个内部 TickPipelineRequest；外部请求只改变本次管线语义
TickPipelineRequest 是内部管线请求，只给 SimulationTickSystem 消费
TickPipelineEvent 是本次管线的瞬时上下文，消费者读取 Flags 决定是否处理请求
TickPipelineEvent 通过 TransientEventWriter 创建，事件创建规则归属 Transient Event 基础设施
FrameTick 暂不进入 ECS
```

`SimulationTick.Value` 是唯一 tick 数字事实。

`TickPipelineEvent` 不携带 tick 数字，避免 transient event 和 singleton fact 分裂。

消费者规则：

```text
需要 tick 数字时读取 SimulationTick.Value
需要判断本次管线允许哪些系统消费时读取 TickPipelineEvent.Flags
需要追踪来源时读取 TickPipelineEvent.SourceId
```

热路径系统可以在 `OnCreate` 缓存 `TickPipelineEvent`、`SimulationTick` 或候选集合的 `EntityQuery`，但这不改变 TickPipeline 授权，也不新增系统阶段、调度器、隐藏队列或 authority writer。缓存的 `EntityQuery` 每次 update 仍反映当前 ECS 状态；由 query 生成的 `NativeArray` / `NativeList` 只能在当前 update 内使用并释放，除非另有 OpenSpec 批准长期派生缓存。

## TickPipelineFlags

```text
Cleanup：允许清理 / 延迟提交类基础设施消费
PassiveSimulation：预留给不需要玩家主动输入的被动模拟
ActiveGameplay：允许 Domain 主动玩法请求消费
BehaviorVm：授权行为运行时处理 BehaviorResult 恢复、BehaviorRequest terminal result emission、BehaviorStartRequest / BehaviorControlRequest 消费、配置 step 推进、wait tick 恢复和 same-tick budget
Commit：授权提交 / delta / trace 管线；当前 Behavior Commit v0 使用它提交已批准的 GridPosition plan
AdvanceSimulation：本次管线会推进 SimulationTick.Value
```

`AdvanceSimulation` 和其他阶段 flag 分离。

因此可以存在：

```text
默认 Cleanup-only 管线：没有 driver 请求时也会打开，清理系统跑，但 SimulationTick.Value 不前进
ActiveGameplay + AdvanceSimulation 管线：玩法事实推进一个离散步
BehaviorVm 管线：当前允许 BehaviorRequestResultLifecycleSystem 产出 terminal result、BehaviorResultResolveSystem 恢复等待中的 runtime、Program Runtime 在确定性预算内推进配置 step
BehaviorVm + AdvanceSimulation 管线：未来行为 VM 推进一个离散步
```

## 当前消费者

```text
TreeLifecycleSystem
-> TickDomainSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 ActiveGameplay 时消费 TreeAttach / Detach / MoveSubtree 请求

GraphLifecycleSystem
-> TickDomainSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 ActiveGameplay 时消费 GraphCreate / Retag / Destroy 请求

RigidBodySourceCommandSystem / HealthBodySourceCommandSystem
-> TickServiceSystemGroup / GameplayRelationUpdateSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 ActiveGameplay 时消费 BodySourceDeclareRequest<TScope> / BodySourceRevokeRequest<TScope>

GraphIncidentIndexBuildSystem
-> TickServiceSystemGroup / GameplayRelationUpdateSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> RequireForUpdate<GraphIncidentIndexDirtyTag>
-> 仅当 Flags 包含 ActiveGameplay 或 Cleanup 且 incident index dirty 时重建 GraphIncidentEdge buffer
-> 重建完成后清除 GraphIncidentIndexDirtyTag

GridSpatialIndexBuildSystem
-> TickServiceSystemGroup / GameplayRelationUpdateSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 ActiveGameplay / Commit / Cleanup 时检查 GridPosition + GridPresenceTag + GridBlockerTag + GridLayer + StableEntityId + availability fingerprint / dirty gate
-> fingerprint 未变化且没有 GridSpatialIndexDirtyTag 时保留旧快照，不增加 GridSpatialIndexState.Version
-> dirty 或 fingerprint 变化时重建 cell / chunk 空间索引快照，更新 GridSpatialIndexInputFingerprint 并清除 GridSpatialIndexDirtyTag

BehaviorPresentationNodeEmissionSystem
-> TickEndSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 晚于 GridSpatialIndexBuildSystem，早于 PresentationMaterializationSystem
-> 仅当 Flags 包含 ActiveGameplay / Commit / Cleanup 时从 GridPosition + GridPresenceTag + StableEntityId 发出 BehaviorPresentationNodeView

RigidBodyDirtyFromDestroySystem / HealthBodyDirtyFromDestroySystem
-> TickCommitSystemGroup
-> UpdateAfter(DeferredDestroySystem)
-> RequireForUpdate<TickPipelineEvent>
-> RequireForUpdate<EntityDestroyingEvent>
-> 仅当 Flags 包含 Cleanup 时，把对应 scope 的 source / edge / endpoint EntityDestroyingEvent 转成 BodyDirtyTag<TScope>
-> 同时写 BodyAffectedSource / BodyAffectedEndpoint / BodyAffectedEdge / BodyAffectedBody 作为本次 cleanup 的局部 reconcile 输入
-> 由于 Body lifecycle 在 TickServiceSystemGroup 中更早运行，destroy dirty 由下一次授权的 relation lifecycle 消化

RigidBodySourceDirtySystem / HealthBodySourceDirtySystem
-> TickServiceSystemGroup / GameplayRelationUpdateSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅保留 ActiveGameplay tick gate 兼容壳
-> 不扫描 BodySourceTag<TScope> 或 BodyMember coverage
-> 不写 BodyDirtyTag<TScope> 或 affected set

RigidBodyGraphDirtySystem / HealthBodyGraphDirtySystem
-> TickServiceSystemGroup / GameplayRelationUpdateSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 ActiveGameplay 时，在 GraphLifecycleSystem 之前读取 GraphCreateRequest / GraphRetagRequest / GraphDestroyRequest
-> 当 request 上的 scope edge tag 集合会改变对应 Body scope 连通性时写 BodyDirtyTag<TScope>
-> 同时记录 request endpoint / edge / old body affected set，供同 tick Body lifecycle 局部 reconcile
-> 稳定 ActiveGameplay 或空 Cleanup 管线不做 Graph / Body 全量一致性审计

RigidBodyLifecycleSystem / HealthBodyLifecycleSystem
-> TickServiceSystemGroup / GameplayRelationUpdateSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 ActiveGameplay 或 Cleanup 且存在 BodyDirtyTag<TScope> 时，从 BodySourceTag<TScope> 和 scope edge facts reconcile Body<TScope> / BodyMember
-> 如果存在 scoped affected set，优先只重算 affected old body / source / endpoint 的候选集合
-> 候选扩展和 connected components 通过 source endpoint 的 GraphIncidentEdge 邻接入口完成
-> 每条 incident edge 都重新验证当前 GraphEdge、scope edge tag、endpoint 可用性和 opposite BodySourceTag<TScope>
-> 如果只有 BodyDirtyTag<TScope> 且没有 affected set，保留全 scope fallback reconcile
-> reconcile 后清理 BodyDirtyTag<TScope> 与 affected set

RigidBodyMemberOwnerIndexSystem / HealthBodyMemberOwnerIndexSystem
-> TickServiceSystemGroup / GameplayRelationUpdateSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> RequireForUpdate<BodyMemberOwnerIndexDirtyTag<TScope>>
-> 仅当 Body lifecycle 实际 reconcile 后才更新 BodyMemberOwner<TScope>
-> 存在 BodyMemberOwnerAffectedBody<TScope> / BodyMemberOwnerAffectedMember<TScope> 时，只 patch affected members / bodies
-> 只有 owner index dirty 但缺少 owner affected set 时才 fallback 清空并重建全 scope BodyMemberOwner<TScope>
-> 完成后清除 BodyMemberOwnerIndexDirtyTag<TScope> 和 owner affected set

PresentationMaterializationSystem
-> TickEndSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 晚于 BehaviorPresentationNodeEmissionSystem
-> 只消费 presentation view / cue 和 prefab catalog；第一版允许测试手动创建 view / cue

BehaviorPresentationBodyMotionBridgeSystem
-> TickEndSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 晚于 PresentationMaterializationSystem
-> Commit flag 下把 BehaviorCommitApplied + BehaviorGridDisplacementEffect 投影为 PresentationBodyMotionCue(Translate)
-> BehaviorVm flag 下把 BlockedByObstacle / BlockedByPushable outcome 投影为 PresentationBodyMotionCue(Rebound)
-> 只写 presentation cue / bridge 去重标记，不写 GridPosition / plan status / BehaviorResult

PresentationBodyAnimationSystem
-> SimulationSystemGroup
-> 不写 RequireForUpdate<TickPipelineEvent>
-> [UpdateAfter(typeof(TickEndSystemGroup))] [UpdateBefore(typeof(EventCleanupSystem))]
-> 每帧运行：tick 帧消费当帧由 BehaviorPresentationBodyMotionBridgeSystem 写入的 PresentationBodyMotionCue，必须在 EventCleanupSystem 销毁 cue 前完成消费；非 tick 帧只 sample 已存在的 animation root
-> 用 SystemAPI.Time.DeltaTime 累计 ElapsedSeconds，把 cue tick window × SecondsPerTick 的 duration 在 render frame 上播放出来
-> 播放期间只写 presentation entity transform / ownership，完成后释放 ownership

BehaviorResultResolveSystem
-> TickServiceSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 BehaviorVm 时处理 BehaviorRuntime + BehaviorWaitRequest 与 BehaviorResult 的 RequestId 匹配恢复
-> 只消费 ReadyTick 已到且未带 BehaviorResultConsumed / BehaviorResultClosed 的 result
-> 不写 Domain 权威事实，不消费 Cleanup-only 管线

BehaviorRequestResultLifecycleSystem / BehaviorRequestResultRetirementSystem
-> TickServiceSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> lifecycle 仅当 Flags 包含 BehaviorVm 时把 terminal request 转为最终 BehaviorResult
-> lifecycle 在同 tick 新 request 的最终 result 上写下一 tick ReadyTick，避免同 tick 递归恢复 runtime
-> retirement 仅当 Flags 包含 Cleanup 时通过 BehaviorResultRuntimePolicy 关闭 orphan / stale ready result，并移除已 consumed / closed 的 request / result
-> 不写 Domain 权威事实，不创建 transient event

BehaviorStartRequestSystem / BehaviorControlRequestSystem / BehaviorProgramRuntimeAdvanceSystem
-> TickServiceSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 BehaviorVm 时创建 runtime、应用 interrupt、推进配置 step、恢复 wait tick、生成最小 BehaviorRequest
-> 不解析 Relation / Body，不仲裁，不提交 Domain 权威事实

BehaviorPropagationResolverSystem
-> TickServiceSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 BehaviorVm 时处理带 resolver marker 的 BehaviorRequest
-> 成功或失败时都只在原 BehaviorRequest 上写 BehaviorResolveResult 和候选 buffer
-> 失败时标记 terminal，不直接创建 BehaviorResult
-> 不写 Domain 权威事实，不消费 Cleanup-only 管线

BehaviorMovePushMovementContributionSystem / BehaviorMovementContributionReducerSystem / BehaviorMovementSolveSystem / BehaviorMovementPlanBuildSystem / BehaviorMovePushBlockedByPushableSystem / BehaviorPlanArbitrationSystem
-> TickServiceSystemGroup / BehaviorConsequenceResolveSystemGroup / BehaviorPlanArbitrationSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 BehaviorVm 时消费 resolver output、movement contribution、movement outcome 和 proposed plan
-> movement producer 只写 BehaviorMovementContribution
-> movement core 只写 reduction / outcome / final GridDisplacement plan 或 BehaviorRequestTerminal
-> MovePush blocked handler 只把 BlockedByPushable outcome 转成 ready tick PushRequest
-> arbitration 只把 proposed plan 标记为 Accepted / Rejected，并让 loser request terminal
-> 不写 GridPosition，不创建 BehaviorResult，不创建 transient event

DeferredDestroySystem
-> TickCommitSystemGroup
-> RequireForUpdate<SimulationTick>
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 Cleanup 时处理 DestroyRequest 和 PendingDestroy
-> RequestedTick / DestroyOnTick / EntityDestroyedEvent.Tick 均读取 SimulationTick.Value

GraphIncidentIndexDirtyFromDestroySystem
-> TickCommitSystemGroup
-> [UpdateAfter(typeof(DeferredDestroySystem))]
-> RequireForUpdate<TickPipelineEvent>
-> RequireForUpdate<EntityDestroyingEvent>
-> 仅当 Flags 包含 Cleanup 时检查 GraphEdge 或 GraphEdge endpoint 的可用性变化
-> 只写 GraphIncidentIndexDirtyTag；由于 GraphIncidentIndexBuildSystem 在同一管线中更早运行，destroy dirty 由下一次授权的 relation rebuild 消化

BehaviorGridPositionCommitSystem
-> TickServiceSystemGroup / BehaviorCommitSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 Commit 时消费 accepted BehaviorConsequencePlan + BehaviorGridDisplacementEffect
-> 成功时只写 GridPosition、BehaviorCommitApplied、plan Applied 状态和 BehaviorRequestTerminal(Succeeded)
-> 成功写 GridPosition 后标记 GridSpatialIndexDirtyTag，等待下一次授权的 GridSpatialIndexBuildSystem 发布新空间快照
-> 失败时只写 BehaviorRequestTerminal(Failed, CommitFailed)
-> 不执行后果求解，不创建 BehaviorResult，不恢复 runtime，不创建 transient event

GameplayEffectApplySystem / GameplayEffectLifecycleSystem / GameplayEffectViewRebuildSystem
-> TickServiceSystemGroup / GameplayEffectSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> Apply / expire / remove / view rebuild 仅当 Flags 包含 ActiveGameplay 时消费请求和刷新派生视图
-> DurationTicks 读取 SimulationTick.Value 计算 StartTick / ExpireTick
-> Expired / Removed active effect 只通过 EntityLifecycle.TryRequestDestroy 创建 DestroyRequest，真实销毁仍等待 Cleanup

GameplayRigidBodyRelationAdapterSystem / GameplayHealthBodyRelationAdapterSystem
-> TickServiceSystemGroup / GameplayRelationUpdateSystemGroup
-> GameplayEffectViewRebuildSystem 之后
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 ActiveGameplay 时读取 OwnedGameplayTag、GridPosition、GridPresenceTag 与现有 HardEdge
-> RigidBody adapter 通过 RelationCrud.GrantBodySource<RigidBodyScopeTag>() 提交 source grant，并通过 RelationCrud.CreateEdge(...).WithEdgeTag<HardEdgeTag>() 提交 GraphCreateRequest
-> HealthBody adapter 通过 RelationCrud.GrantBodySource<HealthBodyScopeTag>() 提交 source grant
-> 不直接写 GraphEdge、BodyMember、GridPosition、BehaviorRequest 或 Presentation state
```

后续表现输入接入：

```text
BehaviorPresentationRelationView / BehaviorPresentationBodyView<TScope> emission
-> TickEndSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 后续单独从 Relation / Body public facts 发出 relation / body debug presentation view

BehaviorPresentationCueBridgeSystem / BehaviorPresentationBodyMotionBridgeSystem
-> TickEndSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 在 EventCleanupSystem 前桥接 transient events 或 behavior result 为 presentation cue
```

没有对应 flag 时，请求保留，不会被每帧偷消费。

## 多请求规则

每次 Unity update 都会生成一个 `TickPipelineRequest`。

合并规则：

```text
没有 TickDriverRequest 时，Flags = Cleanup, SourceId = 0
Flags 使用 OR 合并
SourceId 取较小者
不会因为多个请求而多次推进 SimulationTick
```

如果测试或调试误发了多个内部 `TickPipelineRequest`，`SimulationTickSystem` 也按同样规则合并后只打开一次管线。

默认 Cleanup 管线可以每个 Unity update 打开，用来给延迟清理系统机会运行；Relation Body 和派生索引的重系统不能把“空 Cleanup”解释为全量 Graph / Body / Grid 审计授权。当前 Relation Body 只让 `EntityDestroyingEvent` 驱动 Cleanup dirty，SourceDirty 不再做 coverage 补偿，Graph incident index 只让 create / destroy / destroy-event 标 dirty，GridSpatialIndex 只在 fingerprint 变化或显式 dirty 时重建；Graph request dirty bridge 也不在空 Cleanup 中扫描。

因此 Debug PlayerControl 需要让 ready-tick Move / Push 链路继续推进时，必须在后续 Unity update 继续创建新的 `TickDriverRequest`。同一 Unity update 内连续创建多个 `TickDriverRequest` 只会合并为一次管线，不会把 `PushRequest(ReadyTick = tick + 1)` 在同一帧直接推完。一次 WASD 输入即使为多个被标记 Actor 创建多个 MoveRequest，也只需要一个 Full Tick `TickDriverRequest`；本次管线会统一消费这些 request。

多步追帧 / 回滚重放以后做专门请求，不复用当前 `TickDriverRequest`。

## 当前问题

```text
还没有 InputSteppedTickDriver
还没有 FixedRateTickDriver
还没有 AuthorityTick 确认和回滚逻辑
还没有多步追帧 / 回滚重放请求
还没有 tick overflow 策略
PassiveSimulation 目前仍是预留契约；Commit flag 已作为 Behavior Commit v0 的提交授权边界，后续 delta / trace 仍需单独 OpenSpec 扩展；BehaviorVm 已授权 Behavior Runtime 的 result 恢复、request-result lifecycle emission、start/control request 消费、Program Runtime 主动推进、wait tick 恢复、same-tick budget 和 Behavior Propagation Resolver 对 BehaviorRequest 的解析；Cleanup 已授权 request-result cleanup 关闭 orphan / stale ready result，并移除已 consumed / closed 状态
```

## 下一步

```text
1. 根据玩法输入实现 InputSteppedTickDriver，发 ActiveGameplay + AdvanceSimulation
2. 需要暂停时仍清理对象，增加 Cleanup-only driver
3. 需要实时推进时再实现 FixedRateTickDriver
4. 后续网络切片中接入 AuthorityTick 确认和回滚
5. 后续回滚切片中增加多步追帧 / 重放请求
```

## 测试清单

```text
SimulationTickSystem_CreatesDefaultSimulationTick
AuthorityTick_CanBeStoredSeparatelyFromSimulationTick
SimulationTickSystem_AdvanceFlagIncrementsByOneAndConsumesRequest
TickDriverSystem_NoDriverRequest_CreatesCleanupPipelineRequest
TickDriverSystem_MergesDriverRequestsAndCreatesInternalRequest
SimulationTickSystem_CleanupOnlyRunsPipelineWithoutAdvancingSimulationTick
SimulationTickSystem_MultipleInternalPipelineRequestsAdvanceOnlyOneTick
EventCleanupSystem_DestroysTickPipelineEvent
DeferredDestroySystem_DefaultCleanupPipelineCanMarkPendingDestroy
DeferredDestroySystem_WaitsWithoutCleanupFlag
IncidentIndex_WaitsForActiveGameplayOrCleanupFlag
IncidentIndex_ActiveGameplayWithoutDirtyKeepsExistingBuffers
IncidentIndex_CleanupWithoutDirtyKeepsExistingBuffers
IncidentIndex_DirtyRebuildClearsDirty
IncidentDirtyFromDestroy_GraphEdgeDestroyingEventMarksDirty
IncidentDirtyFromDestroy_EndpointDestroyingEventMarksDirty
GridSpatialIndex_ActiveGameplayWithoutInputChangeDoesNotIncrementVersion
GridSpatialIndex_CommitWithoutInputChangeDoesNotIncrementVersion
GridSpatialIndex_CleanupWithoutInputChangeDoesNotIncrementVersion
GridSpatialIndex_ExplicitDirtyRebuildsAndClearsDirty
GenericBodyScope_WaitsWithoutAuthorizedTick
GenericBodyScope_WaitsWithoutScopedDirty
RigidBodyScope_DirtyOnlyRebuildsRigidScope
HealthBodyScope_DirtyOnlyRebuildsHealthScope
RigidBodyDirtyFromDestroy_MarksOnlyRigidDirtyForHardEdgeAndEndpoint
HealthBodyDirtyFromDestroy_MarksOnlyHealthDirtyForHealthEdge
RigidBodyGraphDirty_EmptyCleanupDoesNotAuditGraphBodyMismatch
RigidBodySourceDirty_EmptyCleanupDoesNotAuditSourceCoverage
RigidBodySourceDirty_StableActiveGameplayDoesNotAuditUncoveredSource
RigidBodySourceDirty_StableActiveGameplayDoesNotAuditInvalidBodyMember
RigidBodyMemberOwnerIndex_WaitsWithoutOwnerIndexDirty
RigidBodyLifecycle_GraphCreateRequestMergesAfterIncidentIndexRebuild
RigidBodyLifecycle_IncidentEdgeWithoutScopeTagIsIgnored
RigidBodyLifecycle_StaleIncidentEdgeIsIgnored
RigidBodyLifecycle_OwnerIndexAffectedPatchDoesNotClearUnrelatedOwner
RigidBodyLifecycle_OwnerIndexPatchRemovesRevokedMemberOwner
RigidBodyLifecycle_OwnerIndexPatchUpdatesSplitMembers
RigidBodyLifecycle_OwnerIndexPatchRemovesRetiredBodyMemberOwner
BehaviorRuntime_ResultWaitsWithoutBehaviorVmFlag
BehaviorRuntime_MatchingResultResumesWaitingRuntime
BehaviorRuntime_NotReadyResultWaitsForNextAuthorizedTick
BehaviorRuntime_OrphanReadyResultIsClosed
BehaviorProgramRuntime_NextTickStepStopsCurrentTick
BehaviorProgramRuntime_WaitTicksUsesSimulationTick
BehaviorProgramRuntime_SameTickStepContinuesWithinBudget
BehaviorProgramRuntime_SameTickLifecycleResultDoesNotRecursiveResume
BehaviorProgramRuntime_TickServiceGroupProcessesCurrentTickRequestButRecoversNextTick
BehaviorRequestLifecycle_CleansOnlyAfterResultIsConsumed
BehaviorRequestLifecycle_CleanupClosesOrphanReadyResult
BehaviorRequestLifecycle_CleanupKeepsResultForMatchingWaitingRuntime
BehaviorRequestLifecycle_CleanupKeepsNotReadyOrphanResult
BehaviorRequestLifecycle_RetirementClosesTerminalRuntimeResult
BehaviorRequestLifecycle_WaitsWithoutBehaviorVmFlag
BehaviorPropagationResolver_WaitsWithoutBehaviorVmFlag
GridSpatialIndex_WaitsWithoutAuthorizedTickPipelineEvent
BehaviorPresentationNodeEmission_WaitsWithoutAuthorizedTickFlag
PresentationBodyAnimationTests
BehaviorCommit_WaitsWithoutCommitFlag
RuntimeDebugTickButton_CreatesTickDriverRequest
MovementAndDerivedIndexHotPathSystemsCacheStableEntityQueries
TargetHotPathSystemsDoNotCreateEntityQueryInsideUpdateHelpers
```


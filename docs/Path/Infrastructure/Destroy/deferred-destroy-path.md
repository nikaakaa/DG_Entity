# Deferred Destroy 路径

## 目的

延迟销毁是 ECS 底层基础设施。

它解决：

```text
系统不直接 DestroyEntity
先把目标标记为待删除
给外部系统一个清引用窗口
再在后续 tick 真正销毁
```

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Destroy/Components/DestroyComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Destroy/Components/DestroyEvents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Event/Components/EventComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Destroy/Systems/EntityLifecycle.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Destroy/Systems/DeferredDestroySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Systems/RuntimeDebugEntityDestroySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Event/Systems/TransientEventWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Tick/Systems/SimulationTickSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Event/Systems/EventCleanupSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/InfrastructureSystemTests.cs
```

## 依赖了谁
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Deferred Destroy 组件和系统需要通过 DG_ECS_Client.ECS asmdef 编译
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Deferred Destroy 使用当前 World 的 SimulationTick 计算 RequestedTick 和 DestroyOnTick，并通过 TickPipelineEvent.Cleanup 获得消费授权
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：DeferredDestroySystem 通过 TransientEventWriter 创建 EntityDestroyingEvent / EntityDestroyedEvent，并依赖 EventCleanupSystem 清理瞬时事件

## 被谁依赖
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：Tree subtree delete 的真实销毁边界应接入 Deferred Destroy
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：GraphDestroyRequest 通过 DestroyRequest 延迟销毁 relation edge，保留清理外部引用窗口
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：GridSpatialIndex 构建需要通过 EntityLifecycle.CanUse 跳过 PendingDestroy / 不可用 entity，避免已逻辑死亡对象继续出现在空间查询中。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Propagation Resolver 当前通过 EntityLifecycle.CanUse 判断 Actor / Target / edge / endpoint / body 可用性，但不调用 TryRequestDestroy；Behavior VM 未来提交删除请求时仍必须走 EntityLifecycle.TryRequestDestroy。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Behavior Consequence Resolve 通过 EntityLifecycle.CanUse 判断 body、member 和 GridSpatialIndex blocker 是否可用；blocked / failed 只写 request terminal，不直接写 PendingDestroy 或 DestroyRequest。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Core 与 MovePush handler 通过 EntityLifecycle.CanUse 跳过 PendingDestroy / 不可用 request、body、member 和 blocker。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：RopeConstraint 通过 EntityLifecycle.CanUse 跳过不可用 request、edge、endpoint 和 body，不直接创建 DestroyRequest 或 PendingDestroy。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-forced-adjacency-constraint-path.md：Forced Adjacency Constraint 通过 EntityLifecycle.CanUse 跳过不可用 request、edge、endpoint 和 body，不直接创建 DestroyRequest 或 PendingDestroy。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 通过 EntityLifecycle.CanUse 判断 body、member、push subject 和 blocker 可用性；blocked / push-created / failed 不写 DestroyRequest 或 PendingDestroy。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：scoped Body 成员、对应 scope 的传播边或 Body 自身进入 PendingDestroy 时，Body lifecycle 通过 EntityLifecycle 判断可用性；废弃 Body entity 通过 DestroyRequest 延迟销毁。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 的 Body source command systems 使用 EntityLifecycle.CanUse 判断 source 可用性，Graph destroy 仍通过 GraphLifecycleSystem 和 Deferred Destroy 落地。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit v0 通过 EntityLifecycle.CanUse 判断 plan target 可用性，target PendingDestroy 时只让 request 进入 CommitFailed，不直接写 PendingDestroy 或 DestroyRequest。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 依赖 EntityLifecycle / DeferredDestroy 作为 target、active effect 和 presentation source 的可用性与销毁边界。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Gameplay Effect 通过 EntityLifecycle.CanUse 判断 target / active effect 可用性，并通过 EntityLifecycle.TryRequestDestroy 清理 expired / removed active effect entity。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：Runtime Debug destroy 只通过 EntityLifecycle.TryRequestDestroy 创建 DestroyRequest，不直接 DestroyEntity 或写 PendingDestroy；RuntimeDebugEntityDestroySystem 必须早于 DeferredDestroySystem 执行。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 的 Delete Request 复用 runtime debug destroy request，后续通过 EntityLifecycle.TryRequestDestroy 和 Deferred Destroy 落地；删除后只请求 Cleanup，由 Presentation 清理 PendingDestroy source 对应的 stale node presentation。

## 当前组件

```text
DestroyRequest
PendingDestroy
DestroyOnTick
EntityDestroyingEvent
EntityDestroyedEvent
TransientEventTag
EntityLifecycle
TransientEventWriter
```

## 当前流程

```text
DestroyRequest
-> TickPipelineEvent.Flags 包含 Cleanup
-> DeferredDestroySystem
-> Target 加 PendingDestroy
-> PendingDestroy.Reason = DestroyRequest.Reason 字符串
-> PendingDestroy.RequestedTick = 当前 SimulationTick
-> Target 加 DestroyOnTick = 当前 SimulationTick + 1
-> 通过 TransientEventWriter 发 EntityDestroyingEvent(Tick = 当前 SimulationTick)
-> 销毁 DestroyRequest entity
-> 到 DestroyOnTick 后通过 TransientEventWriter 发 EntityDestroyedEvent(Tick = 当前 SimulationTick, Reason = PendingDestroy.Reason)
-> DestroyEntity(Target)
-> EventCleanupSystem 清理 TransientEventTag 事件
```

## 设计边界

```text
DestroyRequest 是一次性请求
PendingDestroy 是目标 entity 上的持续状态
PendingDestroy 表示目标仍存在但已经逻辑死亡
普通业务系统必须跳过 PendingDestroy，引用清理系统可以读取 PendingDestroy / EntityDestroyingEvent 做断引用
EntityDestroyingEvent 是删除前通知
EntityDestroyedEvent 是删除提交通知
TransientEventTag 是通用事件清理标记
TransientEventWriter 是创建瞬时事件 entity 的统一入口
Reason 使用 FixedString64Bytes 存储业务原因，不使用 DestroyReason 枚举
销毁原因不通过类或集中常量表封装，调用方直接传入自己的 FixedString64Bytes 原因
```

## 对外接口

```text
EntityLifecycle.CanUse(EntityManager, Entity)
-> 返回普通外部操作是否可以使用该 entity
-> 规则只包含 entity 非空、存在、没有 PendingDestroy

EntityLifecycle.TryRequestDestroy(EntityManager, Target, Reason, out RequestEntity)
-> Target 可用时创建 DestroyRequest
-> Target 不可用或已经 PendingDestroy 时返回 false，不创建重复 DestroyRequest
```

这两个接口是底层基础设施接口，不依赖 Relation、Tree、Behavior 或任何业务语义。
业务合法性仍由上层系统自己判断，例如 self edge、tree cycle。

DeferredDestroy 跟随当前 World 的 `SimulationTick`，不是直接跟随 `AuthorityTick`。

DeferredDestroy 只在 `TickPipelineEvent` 存在且 `Flags` 包含 `Cleanup` 时处理请求和提交销毁。

Tick pipeline 默认每次 update 产生 `Cleanup` 语义，因此没有玩法输入时 DeferredDestroy 仍可以处理清理，但不会推进 `SimulationTick.Value`。

没有 tick pipeline event，或 event 不包含 Cleanup 时，`DestroyRequest` 和 `PendingDestroy` 保留，不会被每帧消费。

Cleanup-only 管线不会推进 `SimulationTick.Value`；DeferredDestroy 的 tick 数字仍然只读取当前 `SimulationTick.Value`。

如果当前 World 是服务器权威 World，`SimulationTick` 本身就是服务器权威推进步。

如果当前 World 是客户端预测 World，DeferredDestroy 也跟随预测 `SimulationTick`，后续由 `AuthorityTick` 负责确认、回滚或重放。

事件清理不按具体事件类型硬编码。

新增事件时，通过 `TransientEventWriter` 创建事件 entity，事件会自动带 `TransientEventTag` 并被统一清理。

RigidBodyLifecycleSystem / HealthBodyLifecycleSystem 废弃旧 Body entity 时不直接 DestroyEntity，而是调用 EntityLifecycle.TryRequestDestroy 创建 DestroyRequest，Reason 为 `RelationBody`。普通 Body 查询通过移除 BodyTag<TScope> / BodyTag / BodyMember 让旧 Body 立即退出作用单位集合，真实销毁仍交给 DeferredDestroySystem。

销毁原因是开放的 FixedString 文本，调用方可以写入模块自己的原因，例如 `QuestCleanup`、`TreeSubtree`、`RollbackRestore`。

`Reason` 当前使用 `FixedString64Bytes` 以保持 ECS component unmanaged；原因文本需要保持短小、稳定、便于测试和日志检索。

## 当前问题

```text
Tree subtree delete 还没有真正接入 Deferred Destroy
非法 DestroyRequest 目前只消费，不产生 rejected event / trace
后续新外部入口需要统一使用 EntityLifecycle.CanUse / TryRequestDestroy
RuntimeDebugEntityDestroySystem 已接入 EntityLifecycle.TryRequestDestroy
GameplayEffectLifecycleSystem 已接入 EntityLifecycle.TryRequestDestroy 清理 inactive active effect
```

## 下一步

```text
1. Tree subtree delete 接入 Deferred Destroy
2. 增加非法 DestroyRequest 的 rejected event 或 trace
3. 后续新请求消费系统接入 EntityLifecycle
```

## 测试清单

```text
DestroyRequest_AddsPendingDestroy
DestroyRequest_EmitsDestroyingEventWithCurrentSimulationTick
PendingDestroy_DoesNotDestroyOnRequestTick
PendingDestroy_DestroysOnDestroyOnTick
EntityDestroyedEvent_UsesDestroyOnTick
DestroyRequest_IsIdempotent
DeferredDestroySystem_DefaultCleanupPipelineCanMarkPendingDestroy
DeferredDestroySystem_KeepsStringDestroyReason
DeferredDestroySystem_WaitsWithoutCleanupFlag
EventCleanup_DestroysTransientEvents
EventCleanupSystem_DestroysWriterCreatedEvent
TransientEventWriter_CreatesEventWithComponent
TransientEventWriter_AddsTransientEventTag
TransientEventWriter_ReturnsCreatedEventEntity
BusinessQueries_SkipPendingDestroy
EntityLifecycle_CanUseExistingNonPendingEntity
EntityLifecycle_RejectsPendingDestroyEntity
EntityLifecycle_TryRequestDestroyCreatesDestroyRequest
EntityLifecycle_TryRequestDestroyRejectsPendingTarget
BehaviorPropagationResolver_DoesNotWriteWorldFactsDirectly
GenericBodyScope_ObsoleteBodyUsesDeferredDestroy
RigidBodyDirtyFromDestroy_MarksOnlyRigidDirtyForHardEdgeAndEndpoint
HealthBodyDirtyFromDestroy_MarksOnlyHealthDirtyForHealthEdge
RuntimeDebugDestroyEntity_CreatesDestroyRequestThroughEntityLifecycle
RuntimeDebugDestroyEntity_SkipsPendingDestroyTarget
RuntimeDebugDestroyEntity_DoesNotDestroyTargetDirectly
```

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
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Infrastructure/Destroy/DestroyComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Infrastructure/Destroy/DestroyEvents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Infrastructure/Event/EventComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Infrastructure/Destroy/EntityLifecycle.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Infrastructure/Destroy/DeferredDestroySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Infrastructure/Event/TransientEventWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Infrastructure/Tick/SimulationTickSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Infrastructure/Event/EventCleanupSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/InfrastructureSystemTests.cs
```

## 依赖了谁
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Deferred Destroy 组件和系统需要通过 DG_ECS_Client.ECS asmdef 编译
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Deferred Destroy 使用当前 World 的 SimulationTick 计算 RequestedTick 和 DestroyOnTick，并通过 TickPipelineEvent.Cleanup 获得消费授权
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：DeferredDestroySystem 通过 TransientEventWriter 创建 EntityDestroyingEvent / EntityDestroyedEvent，并依赖 EventCleanupSystem 清理瞬时事件

## 被谁依赖
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：Tree subtree delete 的真实销毁边界应接入 Deferred Destroy
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：GraphDestroyRequest 通过 DestroyRequest 延迟销毁 relation edge，保留清理外部引用窗口
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior VM Runtime 未来通过 EntityLifecycle 判断实体可操作性和提交删除请求
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：scoped Body 成员、对应 scope 的传播边或 Body 自身进入 PendingDestroy 时，Body lifecycle 通过 EntityLifecycle 判断可用性；废弃 Body entity 通过 DestroyRequest 延迟销毁。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 的 Body source command systems 使用 EntityLifecycle.CanUse 判断 source 可用性，Graph destroy 仍通过 GraphLifecycleSystem 和 Deferred Destroy 落地。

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
GenericBodyScope_ObsoleteBodyUsesDeferredDestroy
RigidBodyDirtyFromDestroy_MarksOnlyRigidDirtyForHardEdgeAndEndpoint
HealthBodyDirtyFromDestroy_MarksOnlyHealthDirtyForHealthEdge
```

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
Client/DG_ECS_Client/Assets/Game/RunTime/AOT/ECS/Component/Infrastructure/Tick/TickComponents.cs
Client/DG_ECS_Client/Assets/Game/RunTime/AOT/ECS/Component/Domain/Core/CoreIdentityComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Infrastructure/Event/TransientEventWriter.cs
Client/DG_ECS_Client/Assets/Game/RunTime/AOT/ECS/System/Infrastructure/Tick/SimulationTickSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/InfrastructureSystemTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：SimulationTick 组件、推进系统和 EditMode 测试需要通过 ECS asmdef 编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：SimulationTickSystem 通过 TransientEventWriter 创建 TickPipelineEvent，并由 EventCleanupSystem 清理。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：TreeLifecycleSystem 只在 TickPipelineEvent 包含 ActiveGameplay 时消费结构请求。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：Graph 生命周期和 incident index 应按 TickPipelineEvent 阶段消费，避免无输入帧偷偷改关系事实或索引。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Deferred Destroy 使用当前 World 的 SimulationTick 决定标记 tick 和真实销毁 tick，并只在 Cleanup 阶段消费。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior VM Runtime 使用 SimulationTick 判断主动推进阶段、等待 tick、超时和结果回链。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Rigid / Health Body SourceDirty、GraphDirty、DirtyFromDestroy 和 Lifecycle systems 只在授权 TickPipelineEvent 阶段工作，且 Body lifecycle 需要对应 `BodyDirtyTag<TScope>` 驱动，避免无授权帧或无输入变化时改变 Body。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 的 Body source command systems 只在 TickPipelineEvent.Flags 包含 ActiveGameplay 时消费 declare / revoke request。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：PresentationMaterializationSystem 第一版需要在明确 tick / presentation 更新位置运行；后续 BehaviorPresentationEmissionSystem 和 BehaviorPresentationCueBridgeSystem 需要在 TickEnd / EventCleanup 前后的明确顺序运行。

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

## TickPipelineFlags

```text
Cleanup：允许清理 / 延迟提交类基础设施消费
PassiveSimulation：预留给不需要玩家主动输入的被动模拟
ActiveGameplay：允许 Domain 主动玩法请求消费
BehaviorVm：预留给行为虚拟机主动推进
Commit：预留给提交 / delta / trace 管线
AdvanceSimulation：本次管线会推进 SimulationTick.Value
```

`AdvanceSimulation` 和其他阶段 flag 分离。

因此可以存在：

```text
默认 Cleanup-only 管线：没有 driver 请求时也会打开，清理系统跑，但 SimulationTick.Value 不前进
ActiveGameplay + AdvanceSimulation 管线：玩法事实推进一个离散步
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
-> TickDomainSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 ActiveGameplay 时消费 BodySourceDeclareRequest<TScope> / BodySourceRevokeRequest<TScope>

GraphIncidentIndexBuildSystem
-> TickEndSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 ActiveGameplay 或 Cleanup 时重建 GraphIncidentEdge buffer

RigidBodyDirtyFromDestroySystem / HealthBodyDirtyFromDestroySystem
-> TickEndSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> RequireForUpdate<EntityDestroyingEvent>
-> 仅当 Flags 包含 Cleanup 时，把对应 scope 的 source / edge / endpoint EntityDestroyingEvent 转成 BodyDirtyTag<TScope>

RigidBodySourceDirtySystem / HealthBodySourceDirtySystem
-> TickEndSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 ActiveGameplay 或 Cleanup 时，把 BodySourceTag<TScope> 覆盖缺失或旧 BodyMember 指向不可用 source 的状态转成 BodyDirtyTag<TScope>

RigidBodyGraphDirtySystem / HealthBodyGraphDirtySystem
-> TickEndSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 ActiveGameplay 或 Cleanup 时，把 scope 对应 `GraphEdge + edge tag` 与当前 BodyMember 覆盖不一致的状态转成 BodyDirtyTag<TScope>

RigidBodyLifecycleSystem / HealthBodyLifecycleSystem
-> TickEndSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 ActiveGameplay 或 Cleanup 且存在 BodyDirtyTag<TScope> 时，从 BodySourceTag<TScope> 和 scope edge facts reconcile Body<TScope> / BodyMember

PresentationMaterializationSystem
-> TickEndSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 只消费 presentation view / cue 和 prefab catalog；第一版允许测试手动创建 view / cue

DeferredDestroySystem
-> TickCommitSystemGroup
-> RequireForUpdate<SimulationTick>
-> RequireForUpdate<TickPipelineEvent>
-> 仅当 Flags 包含 Cleanup 时处理 DestroyRequest 和 PendingDestroy
-> RequestedTick / DestroyOnTick / EntityDestroyedEvent.Tick 均读取 SimulationTick.Value
```

后续表现输入接入：

```text
BehaviorPresentationEmissionSystem
-> TickEndSystemGroup
-> RequireForUpdate<TickPipelineEvent>
-> 晚于 Tree / Graph / Body / displacement 提交后发出 presentation view

BehaviorPresentationCueBridgeSystem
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

多步追帧 / 回滚重放以后做专门请求，不复用当前 `TickDriverRequest`。

## 当前问题

```text
还没有 InputSteppedTickDriver
还没有 FixedRateTickDriver
还没有 AuthorityTick 确认和回滚逻辑
还没有多步追帧 / 回滚重放请求
还没有 tick overflow 策略
PassiveSimulation / BehaviorVm / Commit flag 目前只是预留契约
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
GenericBodyScope_WaitsWithoutAuthorizedTick
GenericBodyScope_WaitsWithoutScopedDirty
RigidBodyScope_DirtyOnlyRebuildsRigidScope
HealthBodyScope_DirtyOnlyRebuildsHealthScope
RigidBodyDirtyFromDestroy_MarksOnlyRigidDirtyForHardEdgeAndEndpoint
HealthBodyDirtyFromDestroy_MarksOnlyHealthDirtyForHealthEdge
```

# Transient Event 路径

## 目的

Transient Event 是 ECS 内一次性事件的底层基础设施。

它解决：

```text
事件以 ECS entity 表达
事件类型以 IComponentData 表达
所有瞬时事件统一带 TransientEventTag
所有瞬时事件由 EventCleanupSystem 类型无关清理
所有生产系统通过 TransientEventWriter 创建事件，避免重复手写创建规则
```

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Infrastructure/Event/EventComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Infrastructure/Event/TransientEventWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Infrastructure/Event/EventCleanupSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/InfrastructureSystemTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：TransientEventTag、TransientEventWriter、EventCleanupSystem 和 EditMode 测试需要通过 ECS asmdef 编译。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：SimulationTickSystem 通过 TransientEventWriter 创建 TickPipelineEvent，并由 EventCleanupSystem 清理。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：DeferredDestroySystem 通过 TransientEventWriter 创建 EntityDestroyingEvent / EntityDestroyedEvent。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：TreeLifecycleSystem 通过 TransientEventWriter 创建 Tree 生命周期事件。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior VM Runtime 后续 Result / Trace 事件会复用 TransientEventWriter，不新增事件分发路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Rigid / Health Body lifecycle systems 通过 TransientEventWriter 创建 `BodyCreatedEvent<TScope>` / `BodyChangedEvent<TScope>` / `BodyMergedEvent<TScope>` / `BodySplitEvent<TScope>` / `BodyDestroyedEvent<TScope>`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Presentation cue 应复用 TransientEventTag / TransientEventWriter / EventCleanupSystem，不新增 EventBus；真实 cue bridge 后续接入，第一版允许测试手动创建 cue。

## 当前组件

```text
TransientEventTag
```

## 当前基础设施

```text
TransientEventWriter
EventCleanupSystem
```

## 当前流程

```text
生产系统产生一次性事件
-> 调用 TransientEventWriter.Create(EntityManager, EventComponent)
-> 创建 event entity
-> 添加 TransientEventTag
-> 添加具体事件组件
-> 返回 event entity
-> 消费系统按具体事件组件查询
-> EventCleanupSystem 在管线末尾销毁所有 TransientEventTag entity
```

## 设计边界

```text
TransientEventWriter 只负责创建事件 entity
TransientEventWriter 不负责事件分发
TransientEventWriter 不负责事件排序
TransientEventWriter 不负责事件树
TransientEventWriter 当前不写 EventMeta / RequestId / Result / Trace
EventCleanupSystem 不按具体事件类型硬编码
跨 tick 等待不能依赖 transient event 存活，后续应使用 RequestId / Result 状态
```

## 当前生产者

```text
SimulationTickSystem
-> 创建 TickPipelineEvent

DeferredDestroySystem
-> 创建 EntityDestroyingEvent
-> 创建 EntityDestroyedEvent

TreeLifecycleSystem
-> 创建 TreeAttachedEvent
-> 创建 TreeDetachedEvent
-> 创建 TreeSubtreeDestroyingEvent

RigidBodyLifecycleSystem / HealthBodyLifecycleSystem
-> 创建 BodyCreatedEvent<TScope>
-> 创建 BodyChangedEvent<TScope>
-> 创建 BodyMergedEvent<TScope>
-> 创建 BodySplitEvent<TScope>
-> 创建 BodyDestroyedEvent<TScope>
```

## 后续生产者

```text
BehaviorPresentationCueBridgeSystem
-> 从 domain / behavior result 创建 PresentationDisplacementCue
-> 从 destroy lifecycle event 创建 PresentationDestroyingCue
-> 从 destroy lifecycle event 创建 PresentationDestroyedCue
```

## 当前问题

```text
还没有 EventMeta / EventId / ParentEventId
还没有 RequestId / Result 回链
还没有 Trace
非法请求仍然多数静默消费
```

## 下一步

```text
1. 在 Behavior VM 前设计 RequestId / Result 回链
2. 在需要解释失败时增加 rejected result 或 trace
3. 如果需要调试因果链，再在 TransientEventWriter 后续扩展 EventMeta
```

## 测试清单

```text
TransientEventWriter_CreatesEventWithComponent
TransientEventWriter_AddsTransientEventTag
TransientEventWriter_ReturnsCreatedEventEntity
EventCleanupSystem_DestroysWriterCreatedEvent
EventCleanupSystem_DestroysTransientEventsWithoutKnowingEventType
GenericBodyScope_EventsUseTransientEventWriter
GenericBodyScope_EventsIdentifyScope
```

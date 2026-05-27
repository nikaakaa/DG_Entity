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
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Event/Components/EventComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Event/Systems/TransientEventWriter.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Event/Systems/EventCleanupSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/InfrastructureSystemTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：TransientEventTag、TransientEventWriter、EventCleanupSystem 和 EditMode 测试需要通过 ECS asmdef 编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Transient Event 文档依赖 Trace 边界说明；Behavior Trace 第一版不是 transient event，不调用 TransientEventWriter。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：SimulationTickSystem 通过 TransientEventWriter 创建 TickPipelineEvent，并由 EventCleanupSystem 清理。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：DeferredDestroySystem 通过 TransientEventWriter 创建 EntityDestroyingEvent / EntityDestroyedEvent。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：TreeLifecycleSystem 通过 TransientEventWriter 创建 Tree 生命周期事件。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：BehaviorRequest、BehaviorResult、BehaviorResolveResult、BehaviorRequestTerminal、BehaviorResultConsumed、BehaviorResultClosed 与 BehaviorRequestLifecycleConflict 是跨 tick / service 状态组件，不依赖 transient event 存活；Resolver 成功或失败都不调用 TransientEventWriter，也不直接创建 BehaviorResult；request-result lifecycle / cleanup 也不把 result 做成 transient event。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Behavior Structured Trace 依赖 Transient Event 边界，明确第一版 Trace 是 request-owned buffer 而不是事件中心。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Consequence Resolve 和 Plan Arbitration 不创建 transient event；blocked、failed 和 loser detail 写入 BehaviorRequestTerminal.Detail，结构化解释写入 request-owned Trace。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Contribution Reducer 不创建 transient event 或 EventBus；terminal detail 表达最终状态，request-owned Trace 表达过程诊断。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push ready tick 链路不创建 transient event 或 EventBus；push-created、blocked、failed 和 causality 使用 request 组件 / terminal detail / request-owned Trace 表达。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Rigid / Health Body lifecycle systems 通过 TransientEventWriter 创建 `BodyCreatedEvent<TScope>` / `BodyChangedEvent<TScope>` / `BodyMergedEvent<TScope>` / `BodySplitEvent<TScope>` / `BodyDestroyedEvent<TScope>`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Presentation cue 应复用 TransientEventTag / TransientEventWriter / EventCleanupSystem，不新增 EventBus；真实 cue bridge 后续接入，第一版允许测试手动创建 cue。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit v0 不创建 transient event；Behavior Trace 第一版是 request-owned buffer。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 约束 future cue / bridge 只能复用已批准 transient event / cue 输入，不新增 EventBus。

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
TransientEventWriter 当前不写 EventMeta / RequestId / Result / Behavior Trace
EventCleanupSystem 不按具体事件类型硬编码
跨 tick 等待不能依赖 transient event 存活，当前 Behavior Runtime 使用 BehaviorRequestId / BehaviorRequest / BehaviorResult / BehaviorResultConsumed / BehaviorResultClosed / BehaviorRequestLifecycleConflict 状态组件；Program Runtime 的 request/result yield-resume 继续使用跨 tick 状态，不把 Result 做成 transient event。Behavior Propagation Resolver 只在 BehaviorRequest 上写 BehaviorResolveResult、BehaviorRequestTerminal 和候选 buffer，不创建 transient event，也不直接创建 BehaviorResult。BehaviorRequestResultLifecycleSystem / CleanupSystem 只创建、关闭或清理跨 tick 状态组件，不调用 TransientEventWriter。
Behavior Consequence Plan v0 只写 plan / effect / terminal，不创建 transient event，也不直接创建 BehaviorResult；Behavior Commit v0 只写 GridPosition、BehaviorCommitApplied、plan Applied 状态和 BehaviorRequestTerminal，不创建 transient event，也不直接创建 BehaviorResult；需要解释 plan / commit 成败原因时，第一版通过 terminal detail 和 request-owned Behavior Trace 处理。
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
RequestId / Request / Result 回链已有 Behavior Runtime 的最小跨 tick 状态组件；Result consumed / closed / duplicate conflict / cleanup 已接入，EventMeta 尚未接入
Behavior Trace 已作为 request-owned buffer 接入 Behavior Pipeline，仍不是 transient event。
非法请求仍然多数静默消费
```

## 下一步

```text
1. 如果需要事件级 meta，再在 TransientEventWriter 后续扩展 EventMeta。
2. 如需 Behavior Trace 与 transient event 的桥接，必须单独 OpenSpec，不能把现有 Trace 直接事件化。
3. BehaviorResult 继续作为跨 tick 状态组件，不把 result 默认做成 transient event。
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
BehaviorPropagationResolver_DoesNotWriteWorldFactsDirectly
BehaviorRequestLifecycle_DoesNotWriteWorldFactsDirectly
BehaviorConsequencePlan_ResolveAndArbitrationDoNotWriteAuthorityFacts
BehaviorCommit_DoesNotCreateTransientEvent
BehaviorStructuredTraceTests
```

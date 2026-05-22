## Context

当前项目已经采用 ECS transient event 模式：

```text
事件 = entity
事件类型 = IComponentData
事件生命周期 = TransientEventTag + EventCleanupSystem
```

这个模式应继续保留。本变更只把“创建瞬时事件 entity”收敛到一个基础设施入口，不改变事件消费方式。

## Goals / Non-Goals

- Goals:
  - 用一个底层入口创建所有生产代码中的 transient event。
  - 保证通过该入口创建的事件一定带 `TransientEventTag`。
  - 保留现有 `EventCleanupSystem` 的类型无关清理机制。
  - 给后续 EventMeta、RequestId、Result 回链和 Trace 留出集中接入点。
- Non-Goals:
  - 不实现事件树。
  - 不实现 EventBus 或 callback 分发。
  - 不新增事件排序系统。
  - 不新增 EventMeta / EventId / ParentEventId。
  - 不改变 Tick、Tree、Deferred Destroy 的业务行为。

## Decisions

- Decision: 入口放在 Event 基础设施附近。
  - Reason: `TransientEventTag` 和 `EventCleanupSystem` 已经定义了事件生命周期，事件创建入口应和生命周期规则放在同一基础设施区域。
- Decision: 第一版只提供静态方法。
  - Reason: 当前只需要无状态创建逻辑，不需要注册表、系统实例或对象生命周期。
- Decision: 入口只接受 unmanaged `IComponentData` 事件组件。
  - Reason: 当前事件均为 ECS component，保持 Burst/ECS 友好的最小契约。
- Decision: 入口返回创建出来的事件 entity。
  - Reason: 测试和未来 EventMeta 扩展可以直接检查事件 entity，同时调用方不需要为了当前行为读取返回值。
- Decision: `TickPipelineEvent` 也纳入统一入口。
  - Reason: 它同样是带 `TransientEventTag` 的瞬时事件，纳入后事件创建规则没有例外。

## Risks / Trade-offs

- Risk: 过早把入口设计成复杂 EventBus。
  - Mitigation: 第一版只做 entity 创建，不做分发、不做订阅、不做事件树。
- Risk: 只统一部分系统会留下两套创建方式。
  - Mitigation: 实施时检查生产代码中的 `TransientEventTag` 添加点，当前生产事件生产点全部迁移。
- Risk: 后续 EventMeta 需求会改变入口参数。
  - Mitigation: 第一版入口保持窄接口，后续通过重载或可选 meta 参数扩展，不在本变更预埋复杂字段。

## Migration Plan

```text
1. 新增 transient event writer。
2. 先用 EditMode 测试锁定 writer 创建事件和加 TransientEventTag 的行为。
3. 迁移 SimulationTickSystem 的 TickPipelineEvent 创建点。
4. 迁移 DeferredDestroySystem 的 EntityDestroyingEvent / EntityDestroyedEvent 创建点。
5. 迁移 TreeLifecycleSystem 的 Tree 事件创建点。
6. 保持所有现有事件消费测试通过。
```

## Manual Verification

```text
1. 在 Unity EditMode 运行 Infrastructure / Tree / Relation 相关测试。
2. 手动触发一次 ActiveGameplay tick 后创建 TreeAttachRequest。
3. 验证 TreeAttachedEvent 仍会出现，并在 EventCleanupSystem 更新后被清理。
4. 手动触发一次 Cleanup tick 后创建 DestroyRequest。
5. 验证 EntityDestroyingEvent / EntityDestroyedEvent 仍按原 tick 语义出现并被清理。
```

## Open Questions

- 暂无。本变更刻意不处理 EventMeta、RequestId 和 Trace。

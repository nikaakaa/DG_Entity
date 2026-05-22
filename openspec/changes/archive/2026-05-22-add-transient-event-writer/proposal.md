# Change: 新增瞬时事件统一创建入口

## Why

当前 `SimulationTickSystem`、`DeferredDestroySystem`、`TreeLifecycleSystem` 都在各自手写 transient event entity 创建逻辑。事件创建规则属于 ECS 基础设施，如果继续散落在各系统里，后续添加 EventMeta、RequestId、Result 回链或 Trace 时会反复修改多个业务系统。

## What Changes

- 新增最小瞬时事件创建入口，用一个地方创建带 `TransientEventTag` 的事件 entity。
- 让 Tick、Deferred Destroy、Tree 当前已有事件生产点改用统一入口。
- 保持现有事件类型、事件生命周期和 `EventCleanupSystem` 清理语义不变。
- 第一版不新增事件树、不新增 EventBus、不新增 Result / Trace / EventMeta 字段。

## Impact

- Affected specs: `event-infrastructure`
- Affected code: `EventComponents.cs` 或邻近 Event 基础设施文件、`SimulationTickSystem`、`DeferredDestroySystem`、`TreeLifecycleSystem`、EditMode tests
- Affected docs: Tick Path、Deferred Destroy Path、Tree Path、Behavior VM Path

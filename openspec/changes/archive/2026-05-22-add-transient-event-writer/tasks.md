## 1. 基础设施入口

- [x] 1.1 在 Event 基础设施目录新增 transient event writer。
- [x] 1.2 提供创建单个 unmanaged `IComponentData` 事件的最小入口。
- [x] 1.3 确保入口创建的 entity 一定带 `TransientEventTag`。
- [x] 1.4 确保入口返回创建出来的事件 entity。
- [x] 1.5 确保入口不依赖 Tick / Tree / Relation / Behavior 领域代码。

## 2. 生产接入点

- [x] 2.1 将 `SimulationTickSystem` 的 `TickPipelineEvent` 创建改为统一入口。
- [x] 2.2 将 `DeferredDestroySystem` 的 `EntityDestroyingEvent` 创建改为统一入口。
- [x] 2.3 将 `DeferredDestroySystem` 的 `EntityDestroyedEvent` 创建改为统一入口。
- [x] 2.4 将 `TreeLifecycleSystem` 的 `TreeAttachedEvent` 创建改为统一入口。
- [x] 2.5 将 `TreeLifecycleSystem` 的 `TreeDetachedEvent` 创建改为统一入口。
- [x] 2.6 将 `TreeLifecycleSystem` 的 `TreeSubtreeDestroyingEvent` 创建改为统一入口。
- [x] 2.7 搜索生产代码中剩余手写 `TransientEventTag` 事件创建点并处理。

## 3. EditMode 测试

- [x] 3.1 增加测试：writer 创建的事件 entity 存在具体事件组件。
- [x] 3.2 增加测试：writer 创建的事件 entity 一定带 `TransientEventTag`。
- [x] 3.3 增加测试：`EventCleanupSystem` 能清理 writer 创建的事件。
- [x] 3.4 回归测试：`SimulationTickSystem` 仍创建 `TickPipelineEvent`。
- [x] 3.5 回归测试：`DeferredDestroySystem` 仍创建 destroy lifecycle events。
- [x] 3.6 回归测试：`TreeLifecycleSystem` 仍创建 Tree events。
- [x] 3.7 运行 Unity EditMode 测试。

## 4. Documentation / Validation

- [x] 4.1 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md`。
- [x] 4.2 更新 `docs/Path/Infrastructure/Destroy/deferred-destroy-path.md`。
- [x] 4.3 更新 `docs/Path/Domain/Relation/tree-path.md`。
- [x] 4.4 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，说明后续 Result / Trace 会复用该入口。
- [x] 4.5 按 Path 双向依赖规则递归检查受影响文档。
- [x] 4.6 运行 Path dependency checker。
- [x] 4.7 运行 `openspec validate add-transient-event-writer --strict --no-interactive`。

## 5. 手动端到端验证

- [x] 5.1 在 Unity 中手动触发 Tree attach 流程，确认事件出现后会被清理。
- [x] 5.2 在 Unity 中手动触发 DestroyRequest 流程，确认 destroying / destroyed 事件仍按 tick 语义出现。
- [x] 5.3 确认没有引入 EventBus、事件树或新的运行时分发路径。

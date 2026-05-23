## 0. 前置确认

- [x] 0.1 确认本 proposal 已被用户批准，批准前不写实现代码。
- [x] 0.2 确认取消 `refactor-relation-group-projection` 并移除旧 `RelationGroup` 泛型缓存代码。
- [x] 0.3 确认 `HealthEdgeTag` 保留为 Graph edge 权威业务事实。

## 1. Graph 组件与请求文件夹

- [x] 1.1 新建 `Component/Domain/Relation/Graph/GraphComponents.cs`。
- [x] 1.2 将 `GraphEdge` 重命名为 `GraphEdge`。
- [x] 1.3 将 `GraphIncidentEdge` 重命名为 `GraphIncidentEdge`。
- [x] 1.4 将 edge 业务 tag 重命名为 `*EdgeTag`。
- [x] 1.5 新建 `Component/Domain/Relation/Graph/GraphLifecycleComponents.cs`。
- [x] 1.6 将 `GraphCreateRequest / GraphRetagRequest / GraphDestroyRequest` 重命名为 `GraphCreateRequest / GraphRetagRequest / GraphDestroyRequest`。
- [x] 1.7 确认旧 `RelationComponents.cs` 不再混放 Graph / Body / Tree / 旧 `RelationGroup` 组件。

## 2. Graph 系统命名与职责

- [x] 2.1 将 `GraphLifecycleSystem` 重命名为 `GraphLifecycleSystem`。
- [x] 2.2 将 `GraphIncidentIndexBuildSystem` 重命名为 `GraphIncidentIndexBuildSystem`。
- [x] 2.3 确认 `GraphLifecycleSystem` 只创建、retag、destroy `GraphEdge`。
- [x] 2.4 确认 `GraphIncidentIndexBuildSystem` 只从当前可用 `GraphEdge` 重建 `GraphIncidentEdge`。
- [x] 2.5 确认 Graph 模块不写 Tree 事实。
- [x] 2.6 确认 Graph 模块不承担派生缓存重建。

## 3. Body 依赖更新

- [x] 3.1 更新 `RelationBodyLifecycleSystem` 读取 `GraphEdge + HardEdgeTag`。
- [x] 3.2 更新 `RelationBodyDirtyFromDestroySystem` 读取 `GraphEdge + HardEdgeTag`。
- [x] 3.3 如果保留 hard edge create / retag 触发 Body dirty，迁移到 Body 模块内的 dirty 来源系统，避免 Graph 模块直接表达 Body 语义。
- [x] 3.4 确认 Body lifecycle 不创建或 retag `GraphEdge`。

## 4. 移除旧 RelationGroup 概念

- [x] 4.1 移除旧 `RelationGroup / RelationGroupMember` 组件或将其标记为待删迁移项。
- [x] 4.2 移除 `RigidRelationGroupTag / RigidRelationGroupDirtyTag`。
- [x] 4.3 移除 `HealthRelationGroupTag / HealthRelationGroupDirtyTag` 和相关测试切片。
- [x] 4.4 移除 Graph 文件夹下旧 `RelationGroup` 泛型缓存系统。
- [x] 4.5 确认 `relation-graph` spec 不再要求 Graph 模块提供 `RelationGroup` cache。

## 5. EditMode 自动测试

- [x] 5.1 更新 Graph lifecycle 测试命名和类型引用。
- [x] 5.2 测试 `GraphCreateRequest` 创建 `GraphEdge` 并复制 edge tags。
- [x] 5.3 测试 `GraphRetagRequest` 更新 edge tags 且 endpoint 不变。
- [x] 5.4 测试 `GraphDestroyRequest` 通过 EntityLifecycle / DeferredDestroy 请求销毁 edge。
- [x] 5.5 测试 `GraphIncidentIndexBuildSystem` 只索引可用 edge 和 endpoint。
- [x] 5.6 测试 `HealthEdgeTag` 可作为 Graph edge 权威业务 tag 被 create / retag 保留。
- [x] 5.7 更新 Body lifecycle 测试，使 HardBody 从 `GraphEdge + HardEdgeTag` 派生。
- [x] 5.8 测试 Graph 不因 Tree membership 产生任何 edge。

## 6. 文档更新

- [x] 6.1 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，说明 Graph 只维护权威边事实和 incident index。
- [x] 6.2 更新 `docs/Path/Domain/Body/body-path.md`，说明 Body 读取 `GraphEdge + HardEdgeTag`。
- [x] 6.3 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md`，替换 Graph 系统命名。
- [x] 6.4 递归检查 Path `依赖了谁` / `被谁依赖` 双向链路。
- [x] 6.5 更新受影响 Goal 文档中的旧 Graph 类型名。

## 7. 验证

- [x] 7.1 运行 Graph 相关 EditMode 测试。
- [x] 7.2 运行 Body 相关 EditMode 测试。
- [x] 7.3 运行 Unity EditMode 全量测试。
- [x] 7.4 运行 Path dependency checker。
- [x] 7.5 运行 `openspec validate refactor-relation-graph-boundary --strict --no-interactive`。
- [x] 7.6 运行 `openspec validate --all --strict --no-interactive`。
- [x] 7.7 手动端到端验证：创建 A/B 的 `GraphCreateRequest + HardEdgeTag`，推进 ActiveGameplay，确认生成 `GraphEdge + HardEdgeTag` 且 incident index 能在 A/B 查到该 edge。
- [x] 7.8 手动端到端验证：对该 edge 发 `GraphDestroyRequest`，推进 Cleanup，确认 edge 进入 PendingDestroy 后 Graph incident index 排除该 edge。
- [x] 7.9 手动端到端验证：A/B 同时为 BodySource 时，`GraphEdge + HardEdgeTag` 能继续驱动 HardBody 合并。

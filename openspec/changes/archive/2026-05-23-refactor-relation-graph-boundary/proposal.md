# Change: 收敛 Relation Graph 边界与命名

## Why

当前 Graph 已经被确定为 Relation 域下最底层的权威关系边事实，但代码和规格仍混用 `GraphEdge`、`RelationGraph...`、旧 `RelationGroup` 缓存等命名，导致 Graph、Body、Tree 的职责边界不够清晰。

本 change 只收敛 Graph：Graph 维护边事实和基础 incident index，不承载 Body、Tree 或旧 `RelationGroup` 缓存语义。

## What Changes

- 将 Graph 权威事实命名从 `GraphEdge` 收敛为 `GraphEdge`。
- 将 Graph 请求命名从 `GraphCreateRequest / GraphRetagRequest / GraphDestroyRequest` 收敛为 `GraphCreateRequest / GraphRetagRequest / GraphDestroyRequest`。
- 将 edge 业务 tag 命名为 edge 语义，例如 `HardEdgeTag / HealthEdgeTag / RopeEdgeTag / CircuitEdgeTag / ContactEdgeTag / StructureEdgeTag / DeleteBoundaryEdgeTag`。
- 将 Graph 系统命名从 `GraphLifecycleSystem / GraphIncidentIndexBuildSystem` 收敛为 `GraphLifecycleSystem / GraphIncidentIndexBuildSystem`。
- 将 Graph 组件和请求移动到 `Component/Domain/Relation/Graph`。
- 保留 Graph incident index 作为底层索引；Graph 不负责 Body lifecycle、Tree subtree cache 或旧 `RelationGroup` cache。
- 从 `relation-graph` 当前规格中移除 `RelationGroup` cache 责任；长期不再保留 group 概念。

## Impact

- Affected specs:
  - `relation-graph`
- Affected active changes:
  - `add-relation-body-lifecycle`：Body 需要改读新的 Graph 命名。
  - `refactor-relation-group-projection`：当前方向与“无 group 概念”冲突，需要取消并移除对应代码。
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/RelationComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/RelationLifecycleComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Graph/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Body/*`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*Relation*`
- Affected docs:
  - `docs/Path/Domain/Relation/relation-graph-path.md`
  - `docs/Path/Domain/Body/body-path.md`
  - `docs/Path/Infrastructure/Tick/simulation-tick-path.md`

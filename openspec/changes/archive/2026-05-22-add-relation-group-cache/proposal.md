# Change: 新增 Relation Group 派生缓存底座

## Why

Relation Graph 已经有统一边事实和 endpoint incident index，但还没有把某类边语义派生成可消费的功能组。后续刚体组、电路组、绳约束组等都应该从 Relation Graph 派生，而不是回到 Tree 或各自建立临时连接路径。

本变更保留通用 `RelationGroup` 缓存形态；当前只批准带 `HardRelationTag` 的 edge 派生 `RigidRelationGroupTag` 缓存。

## What Changes

- 移除 relation edge 的共享 enum / bitmask 语义；业务关系直接作为 ECS tag 或数据组件挂在 edge entity 上。
- `RelationCreateRequest` / `RelationRetagRequest` 通过请求 entity 上的业务 relation 组件声明要创建或保留的 edge 语义。
- 新增 `HardRelationTag`、`StructureRelationTag`、`RopeRelationTag`、`CircuitRelationTag`、`ContactRelationTag`、`DeleteBoundaryRelationTag` 等 edge 语义组件。
- 新增 `RelationGroup` + `RelationGroupMember` 通用缓存形态，并用 `RigidRelationGroupTag` 标识刚体组缓存。
- 新增 `RigidRelationGroupDirtyTag`，驱动 rigid group cache 重建。
- 明确 `RelationGroup` 是派生缓存，不是权威事实。
- 明确 Tree 不参与 `RelationGroup` 构建规则。

## Impact

- Affected specs: `relation-graph`
- Affected code: Relation components, Relation lifecycle create/retag handling, relation group cache build system, relation group dirty bridge from destroy events, EditMode tests
- Affected docs: Relation Graph Path / Goal, Tick Path 当前消费者
- Non-goals: 不实现 circuit group / rope group 专属缓存；不实现 move / push 求解器；不实现 push chain；不提交 `GridPosition`；不迁移 Tree；不删除 `RelationIncidentEdge`

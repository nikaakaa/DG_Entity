# Change: 建立 Relation Incident Index

## Why

当前 `RelationEdge` 已经能表达边事实，但从某个 entity 出发仍需要扫描所有 edge 才能找到相邻关系。后续图遍历、跨边界清理、motion island 和 circuit group 都需要一个可重建的 endpoint 邻接索引。

## What Changes

- 新增 `RelationIncidentEdge` buffer，作为 endpoint 到 relation edge 的派生索引。
- 新增重建式索引系统，从当前有效 `RelationEdge` 重建所有 endpoint incident buffers。
- 将 `Directed` 语义收敛为 `OrderedEndpoints`：端点有顺序，但传播方向由后续 resolver 决定。
- 收紧 relation edge 有效性：默认拒绝 `A == B` 的自环 edge。
- 明确 PendingDestroy 的 edge 或 endpoint 不进入索引。

## Impact

- Affected specs: `relation-graph`
- Affected code: Relation components, Relation lifecycle validation, Relation incident index system, EditMode tests
- Non-goals: 不做行为 resolver、不做 graph traversal、不做 motion/circuit group、不迁移 Composite tree

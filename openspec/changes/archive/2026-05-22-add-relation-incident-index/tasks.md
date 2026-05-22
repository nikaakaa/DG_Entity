## 1. Relation Edge 语义收敛

- [x] 1.1 将 `RelationFlagBits.Directed` 改名为 `OrderedEndpoints`。
- [x] 1.2 更新现有 Relation lifecycle 测试和文档中的方向命名。
- [x] 1.3 让 `RelationCreateRequest` 拒绝 `A == B` 自环 edge，并补测试。

## 2. Incident Index

- [x] 2.1 新增 `RelationIncidentEdge : IBufferElementData`。
- [x] 2.2 新增 `RelationIncidentIndexBuildSystem`，挂到 `TickEndSystemGroup`。
- [x] 2.3 系统在 `ActiveGameplay` 或 `Cleanup` 管线中重建索引。
- [x] 2.4 重建时清空旧 incident buffers，再从有效 relation edge 重新填充。
- [x] 2.5 跳过 `PendingDestroy` 的 edge、缺失 endpoint、`PendingDestroy` endpoint。

## 3. Tests

- [x] 3.1 测试 edge 被加入两个 endpoint 的 incident buffer。
- [x] 3.2 测试自环 create request 被消费但不创建 edge。
- [x] 3.3 测试 PendingDestroy edge 不进入索引。
- [x] 3.4 测试 PendingDestroy endpoint 不获得索引。
- [x] 3.5 测试索引系统等待 `ActiveGameplay` 或 `Cleanup` flag。
- [x] 3.6 运行 Unity EditMode 全量测试。

## 4. Documentation

- [x] 4.1 更新 Relation Graph Goal / Path 文档。
- [x] 4.2 更新 Tick Path 当前消费者。
- [x] 4.3 运行 Path dependency checker。
- [x] 4.4 运行 `openspec validate add-relation-incident-index --strict --no-interactive`。

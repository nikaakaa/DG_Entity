## 1. Relation 业务语义

- [x] 1.1 移除 relation edge 的共享 kind enum / flags bitmask 语义。
- [x] 1.2 新增业务 relation tag：`StructureRelationTag`、`HardRelationTag`、`RopeRelationTag`、`CircuitRelationTag`、`ContactRelationTag`、`DeleteBoundaryRelationTag`。
- [x] 1.3 增加 EditMode 测试覆盖同一条 edge 可同时带多个 relation tags。

## 2. Relation Retag

- [x] 2.1 保留 `RelationRetagRequest`，通过 request entity 上的 relation tags 表达目标 tag 集合。
- [x] 2.2 在 Relation lifecycle 中消费 retag request，只修改已有 edge 的 relation tags。
- [x] 2.3 `HardRelationTag` 增减时标记 rigid relation group dirty。
- [x] 2.4 测试 retag request 被消费，并正确更新 tags。
- [x] 2.5 测试无效 / 残缺 edge 的 retag request 被消费但不创建或修改 relation 事实。

## 3. Relation Group Cache 底座

- [x] 3.1 新增 `RelationGroup` 和 `RelationGroupMember : IBufferElementData`。
- [x] 3.2 新增 `RigidRelationGroupTag`，标识刚体组缓存 entity。
- [x] 3.3 新增 `RigidRelationGroupDirtyTag`，驱动刚体组缓存重建。
- [x] 3.4 实现 rigid group builder 合约：dirty 驱动、清旧缓存、按 `HardRelationTag` 筛 edge、跳过不可用图事实、成员数大于 1 才生成 group。
- [x] 3.5 不实现 circuit / rope 等其他 group 类型。

## 4. Tests

- [x] 4.1 测试同一条 edge 可保存多个 relation tags。
- [x] 4.2 测试 retag request 更新 tags 且不改变 edge endpoints。
- [x] 4.3 测试 retag request 增加 / 移除 `HardRelationTag` 会触发 rigid relation group dirty。
- [x] 4.4 测试无效 / 残缺 edge 的 retag request 被消费但不创建或修改 edge。
- [x] 4.5 测试非 group tags 不触发 group dirty。
- [x] 4.6 测试残缺 relation fact 不进入 RelationGroup 缓存。
- [x] 4.7 测试 `HardRelationTag` edge 会自动派生 rigid RelationGroup 缓存。
- [x] 4.8 测试同一 Cleanup 中多个 EntityDestroyingEvent 会合并 dirty 并重建缓存。
- [x] 4.9 运行 Unity EditMode 全量测试。

## 5. Documentation / Validation

- [x] 5.1 更新 Relation Graph Goal / Path 文档。
- [x] 5.2 更新 Tick Path 当前消费者。
- [x] 5.3 运行 Path dependency checker。
- [x] 5.4 运行 `openspec validate add-relation-group-cache --strict --no-interactive`。

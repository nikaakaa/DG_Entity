## 0. 前置确认

- [ ] 0.1 确认 `com.unity.entities.graphics` 在项目 manifest 中存在。
- [ ] 0.2 确认 Body displacement 或等价 domain displacement result 已存在；表现层不绑定旧 Subject 概念。
- [ ] 0.3 确认第一版不接 UGUI，不创建 GameObject proxy。

## 1. 组件与烘焙数据

- [ ] 1.1 新增 `PresentationSource`，记录表现实体对应的 domain source。
- [ ] 1.2 新增 `PresentationNodeState`，记录节点 source、grid position 和 tick。
- [ ] 1.3 新增 `PresentationRelationState`，记录 relation edge source、A、B 和 tick。
- [ ] 1.4 新增 `PresentationPrefabCatalog` singleton，保存 node / relation 表现 prefab entity。
- [ ] 1.5 新增 `PresentationCueTag`。
- [ ] 1.6 新增 `PresentationDisplacementCue`。
- [ ] 1.7 新增 `PresentationDestroyingCue`。
- [ ] 1.8 新增 `PresentationDestroyedCue`。

## 2. Authoring / Baker

- [ ] 2.1 新增 `PresentationPrefabCatalogAuthoring`，暴露 node prefab 和 relation prefab。
- [ ] 2.2 新增 Baker，把 authoring prefab 引用转成 ECS prefab entity。
- [ ] 2.3 Baker 写入 `PresentationPrefabCatalog` singleton。
- [ ] 2.4 增加 EditMode 测试或 baker 验证辅助，确认 catalog 能保存 prefab entity 引用。

## 3. Node Projection

- [ ] 3.1 新增 `PresentationProjectionSystem`，放在 tick 末端并晚于 Body / displacement 提交。
- [ ] 3.2 扫描可用的 `GridPosition` domain entity。
- [ ] 3.3 为没有表现实体的 source 实例化 node presentation prefab。
- [ ] 3.4 更新 node presentation 的 `PresentationSource`、`PresentationNodeState` 和 transform 数据。
- [ ] 3.5 跳过 missing / `PendingDestroy` source。
- [ ] 3.6 清理或标记 source 不可用的旧 node presentation entity。

## 4. Relation Projection

- [ ] 4.1 扫描可用的 `RelationEdge`。
- [ ] 4.2 跳过 pending destroy edge 和 pending destroy endpoint。
- [ ] 4.3 为没有表现实体的 relation edge 实例化 relation presentation prefab。
- [ ] 4.4 更新 `PresentationRelationState`。
- [ ] 4.5 清理或标记 source edge 不可用的旧 relation presentation entity。

## 5. Event Cue Bridge

- [ ] 5.1 新增 `PresentationCueBridgeSystem`，运行在 `EventCleanupSystem` 前。
- [ ] 5.2 从 domain displacement result 创建 `PresentationDisplacementCue`。
- [ ] 5.3 从 `EntityDestroyingEvent` 创建 `PresentationDestroyingCue`。
- [ ] 5.4 从 `EntityDestroyedEvent` 创建 `PresentationDestroyedCue`。
- [ ] 5.5 确认 cue 是表现层瞬时实体，不写回 domain facts。

## 6. EditMode 测试

- [ ] 6.1 测试 node projection 会为 `GridPosition` source 创建表现实体。
- [ ] 6.2 测试 node projection 更新表现位置。
- [ ] 6.3 测试 pending destroy source 不创建普通 node 表现。
- [ ] 6.4 测试 relation projection 会为有效 `RelationEdge` 创建表现实体。
- [ ] 6.5 测试 pending destroy edge / endpoint 不创建普通 relation 表现。
- [ ] 6.6 测试 domain displacement result 会桥接成 displacement cue。
- [ ] 6.7 测试 destroy lifecycle event 会桥接成 destroying / destroyed cue。
- [ ] 6.8 测试没有 prefab catalog 时系统不分裂创建 GameObject 或独立渲染路径，并暴露明确失败或等待行为。

## 7. 文档与验证

- [ ] 7.1 新增 `docs/Path/Presentation/presentation-layer-path.md`。
- [ ] 7.2 更新 `docs/Path/Infrastructure/Event/transient-event-path.md`，说明 Presentation cue 复用 transient event 输出。
- [ ] 7.3 更新 `docs/Path/Domain/Body/body-path.md`，说明表现层读取 Body / displacement result。
- [ ] 7.4 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，说明表现层只读 relation facts。
- [ ] 7.5 递归检查并维护 Path 双向依赖。
- [ ] 7.6 运行 Unity EditMode 测试。
- [ ] 7.7 运行 Path dependency checker。
- [ ] 7.8 运行 `openspec validate add-presentation-layer --strict --no-interactive`。
- [ ] 7.9 提供手动端到端验证步骤：烘焙 catalog、显示节点/关系、位移 cue、销毁 cue。

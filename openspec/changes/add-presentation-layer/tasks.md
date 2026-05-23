## 0. 前置确认

- [ ] 0.1 确认 `com.unity.entities.graphics` 在项目 manifest 中存在。
- [ ] 0.2 确认第一版不接 UGUI，不创建 GameObject proxy。
- [ ] 0.3 确认第一版不实现真实 Behavior emission / cue bridge。
- [ ] 0.4 确认 Presentation 不直接读取或解释 Tree / Relation Graph / Body。
- [ ] 0.5 确认 EditMode 测试可以手动创建 presentation view / cue 来验证 materialization。

## 1. 表现输入组件

- [ ] 1.1 新增 `BehaviorPresentationNodeView`，记录 source、body、tree root、grid position、stable id 和 tick。
- [ ] 1.2 新增 `BehaviorPresentationRelationView`，记录 source edge、A、B 和 tick。
- [ ] 1.3 新增 `BehaviorPresentationBodyView<TScope>`，记录 source body、member count 和 tick，用于调试展示。
- [ ] 1.4 明确 `BehaviorPresentationBodyView<TScope>` 第一版只用于调试显示，不作为行为入口或权威事实。
- [ ] 1.5 新增 `PresentationSource`，记录表现实体对应的 domain source 或 view source。
- [ ] 1.6 新增 `PresentationNodeState`，记录 materialized 节点状态。
- [ ] 1.7 新增 `PresentationRelationState`，记录 materialized relation 状态。
- [ ] 1.8 新增 `PresentationPrefabCatalog` singleton，保存 node / relation 表现 prefab entity。
- [ ] 1.9 新增 `PresentationCueTag`。
- [ ] 1.10 新增 `PresentationDisplacementCue`。
- [ ] 1.11 新增 `PresentationDestroyingCue`。
- [ ] 1.12 新增 `PresentationDestroyedCue`。

## 2. Authoring / Baker

- [ ] 2.1 新增 `PresentationPrefabCatalogAuthoring`，暴露 node prefab 和 relation prefab。
- [ ] 2.2 新增 Baker，把 authoring prefab 引用转成 ECS prefab entity。
- [ ] 2.3 Baker 写入 `PresentationPrefabCatalog` singleton。
- [ ] 2.4 增加 EditMode 测试或 baker 验证辅助，确认 catalog 能保存 prefab entity 引用。

## 3. Presentation Materialization

- [ ] 3.1 新增 `PresentationMaterializationSystem`，只消费 presentation view / cue 和 `PresentationPrefabCatalog`。
- [ ] 3.2 为没有表现实体的 node view 实例化 node presentation prefab。
- [ ] 3.3 更新 node presentation 的 `PresentationSource`、`PresentationNodeState` 和 transform 数据。
- [ ] 3.4 为没有表现实体的 relation view 实例化 relation presentation prefab。
- [ ] 3.5 更新 `PresentationRelationState`。
- [ ] 3.6 为 scoped body debug view 复用 relation prefab 或明确的 scoped body debug materialization 策略。
- [ ] 3.7 支持通过最新 view 更新已有 presentation entity。
- [ ] 3.8 旧 view 不可用时只根据 view 生命周期、tick 或显式 destroyed cue 处理表现实体，不反查 Domain。
- [ ] 3.9 没有 prefab catalog 时系统等待，不创建 GameObject 或独立渲染路径。
- [ ] 3.10 确认 materialization 不读取 `GridPosition`、Tree、`GraphEdge`、`BodyMember`、Body 或 destroy request。

## 4. Presentation Cue

- [ ] 4.1 `PresentationDisplacementCue` 可由测试或后续 behavior result 创建，并被表现系统作为瞬时输入消费。
- [ ] 4.2 `PresentationDestroyingCue` 可由测试或后续 lifecycle bridge 创建，并被表现系统作为瞬时输入消费。
- [ ] 4.3 `PresentationDestroyedCue` 可由测试或后续 lifecycle bridge 创建，并被表现系统作为瞬时输入消费。
- [ ] 4.4 确认 cue 不写回 domain facts。
- [ ] 4.5 确认第一版不绑定旧 `SubjectDisplacementResult`。
- [ ] 4.6 确认真实 domain / behavior result 到 cue 的 bridge 后续单独实现。

## 5. EditMode 测试

- [ ] 5.1 测试手动创建 node view 后 materialization 会创建 node presentation entity。
- [ ] 5.2 测试 node view 更新后 materialization 会更新 presentation transform 和 state。
- [ ] 5.3 测试手动创建 relation view 后 materialization 会创建 relation presentation entity。
- [ ] 5.4 测试 scoped body debug view 只作为调试输入，不被当成行为入口或权威事实。
- [ ] 5.5 测试 Presentation materialization 不直接读取 Tree / Graph / Body 解析语义。
- [ ] 5.6 测试手动创建 displacement cue 后不会写任何 Domain fact。
- [ ] 5.7 测试手动创建 destroying / destroyed cue 后不会绕过 EntityLifecycle 或直接销毁 Domain entity。
- [ ] 5.8 测试没有 prefab catalog 时 materialization 不分裂创建 GameObject 或独立渲染路径。
- [ ] 5.9 测试第一版不依赖真实 Relation / Behavior emission 系统。

## 6. 后续接入保留

- [ ] 6.1 记录 `BehaviorPresentationEmissionSystem` 后续负责读取 Relation public read-only facts 并发出 view。
- [ ] 6.2 记录 `BehaviorPresentationCueBridgeSystem` 后续负责从 domain / behavior result 派生 cue。
- [ ] 6.3 记录后续接入必须复用本 change 定义的 view / cue，不新增第二套表现输入。

## 7. 文档与验证

- [ ] 7.1 更新 `docs/Path/Presentation/presentation-layer-path.md`，说明第一版是可手动喂 view / cue 的 materialization。
- [ ] 7.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，说明 Behavior / Resolver 后续只发同一组 presentation view / cue。
- [ ] 7.3 更新 `docs/Path/Infrastructure/Event/transient-event-path.md`，说明 Presentation cue 复用 transient event 输出，真实 bridge 后续接入。
- [ ] 7.4 递归检查并维护 Path 双向依赖。
- [ ] 7.5 运行 Unity EditMode 测试。
- [ ] 7.6 运行 Path dependency checker。
- [ ] 7.7 运行 `openspec validate add-presentation-layer --strict --no-interactive`。
- [ ] 7.8 提供手动端到端验证步骤：烘焙 catalog、手动创建 node / relation / scoped body debug view、显示表现实体、手动创建 cue、确认 Presentation 不读写 Domain facts。

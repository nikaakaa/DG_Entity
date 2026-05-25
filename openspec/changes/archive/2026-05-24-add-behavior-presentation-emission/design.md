## Context

`presentation-layer` 已经完成第一版 materialization：Presentation 消费 `BehaviorPresentationNodeView`、`BehaviorPresentationRelationView`、`BehaviorPresentationBodyView<TScope>` 和 `Presentation*Cue`，并从 `PresentationPrefabCatalog` 实例化或更新 ECS presentation entity。

当前缺口是上游没有真实发射系统。测试可以手动创建 view，但实际行为链路中 Commit 写完 `GridPosition` 后，没有系统把长期表现状态同步到 `BehaviorPresentationNodeView`。如果直接让 `PresentationMaterializationSystem` 读取 Domain fact，会违反“Presentation 只消费 view / cue”的边界。

## Goals / Non-Goals

Goals:

- 用一个很窄的 Behavior / Service 系统发射 node presentation view。
- 保持 Presentation 不读取 Domain / Behavior 内部状态。
- 让 `GridPosition + GridPresenceTag + StableEntityId` 的可表现实体能自动进入现有 materialization 流程。
- 明确 tick 顺序，确保 Commit 后的 `GridPosition` 可以在 TickEnd 发射为 view。

Non-Goals:

- 不实现 `BehaviorPresentationRelationView` 发射。
- 不实现 `BehaviorPresentationBodyView<TScope>` 发射。
- 不实现 `BehaviorPresentationCueBridgeSystem`。
- 不处理 displacement / move / push 视觉反馈。
- 不创建新的 presentation prefab、GameObject proxy、UGUI 或渲染路径。
- 不写 `GridPosition`、Tree、Graph、Body、Destroy 或 GameplayTag 权威事实。

## Decisions

- Decision: 第一刀只发射 `BehaviorPresentationNodeView`。
  - Reason: node view 只依赖 Grid / Core / EntityLifecycle，能先闭合“Domain fact -> view -> Presentation”的最小链路。
  - Alternatives considered: 同时发 relation/body/cue。范围会同时触碰 Relation Graph、Body lifecycle 和 transient event bridge，不利于细粒度验收。

- Decision: node view 来源为 `GridPosition + GridPresenceTag + StableEntityId`。
  - Reason: `GridPresenceTag` 当前已经表示参与空间查询，`StableEntityId` 是稳定排序 / 识别字段；这与 GridSpatialIndex 查询语义一致。
  - Alternatives considered: 新增 `PresentationTrackedTag`。这会增加新的标记入口，容易和 GridPresenceTag 形成分裂路径。

- Decision: `BehaviorPresentationNodeView` 写在 source entity 上。
  - Reason: 当前 view 组件是 `IComponentData`，source entity 可以直接携带长期表现 view，避免额外 view entity 生命周期和 source->view 索引。
  - Alternatives considered: 创建独立 view entity。更灵活，但第一刀需要额外处理去重、删除和 source 生命周期，复杂度超出当前目标。

- Decision: 系统挂在 `TickEndSystemGroup`，`UpdateAfter(GridSpatialIndexBuildSystem)`，`UpdateBefore(PresentationMaterializationSystem)`。
  - Reason: TickEnd 能看到本 tick Domain / Commit 后的稳定事实，且 Presentation materialization 同 tick 可以消费最新 view。
  - Alternatives considered: 放在 TickService 或 TickCommit。会早于 TickEnd 派生快照，容易读到阶段未收敛的事实。

- Decision: 发射系统在实体不再可用或缺少 required facts 时移除 source entity 上的 `BehaviorPresentationNodeView`。
  - Reason: view 是长期表现输入，应由当前事实重建；不可用 source 不能继续发出长期表现状态。
  - Caveat: 第一刀不负责销毁已 materialized presentation entity。Presentation entity 的清理仍通过后续 destroyed cue 或单独 view 生命周期策略设计，避免 Presentation 反查 Domain。

## Risks / Trade-offs

- Risk: 移除 view 后旧 presentation entity 可能暂时保留。
  - Mitigation: 本 change 明确不做 presentation entity 清理；后续 cue bridge 或 view lifecycle cleanup 单独 OpenSpec。

- Risk: `GridPresenceTag` 未来可能改名为 `GridQueryableTag`。
  - Mitigation: 本 change 只复用当前已批准语义；命名迁移必须另走 OpenSpec。

- Risk: 当前还有 `refactor-runtime-folder-by-layer` 活跃 change，可能移动目标路径。
  - Mitigation: 实现时按当时已落地目录选择路径；本 proposal 记录当前路径和目标职责，不改变类型名或语义。

## Migration Plan

1. 新增 Behavior / Service 侧 emission 系统。
2. 给 `PresentationMaterializationSystem` 增加显式 `UpdateAfter` 排序。
3. 增加 EditMode 测试覆盖 emission 创建、更新、跳过和不写事实。
4. 更新 Path 文档和双向依赖。

## Open Questions

- 第一刀是否接受以 `GridPresenceTag` 作为 node presentation eligibility。
- 第一刀是否接受 view 写在 source entity 上，而不是独立 view entity。
- 旧 presentation entity 在 view 移除后是否由后续 cue bridge 清理；本 change 默认不清理。

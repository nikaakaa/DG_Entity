# presentation-layer Specification

## Purpose
定义 ECS 表现层的输入契约、prefab catalog 和 materialization 边界，保证表现层只消费 presentation view / cue 与烘焙 prefab，不反向解释或写入 Domain 权威事实。
## Requirements
### Requirement: Presentation Input Contract
表现输入 SHALL 通过 presentation view / cue 组件表达；第一版允许 EditMode 测试或调试 bootstrap 手动创建这些输入，后续 Service / Behavior SHALL 复用同一组输入组件。

#### Scenario: Manual node presentation view is accepted
- **GIVEN** 测试手动创建了 `BehaviorPresentationNodeView`
- **AND** 存在已烘焙的 node presentation prefab
- **WHEN** Presentation materialization 系统更新
- **THEN** 系统根据该 view 创建或更新 node presentation entity
- **AND** 系统不要求真实 Behavior emission 系统存在

#### Scenario: Presentation does not read domain structure
- **GIVEN** 世界中存在 Tree、Relation Graph 或 Body 组件
- **WHEN** Presentation materialization 系统更新
- **THEN** Presentation 只读取 presentation view / cue 和 prefab catalog
- **AND** Presentation 不直接遍历 Tree、Relation Graph 或 Body 来生成表现语义

### Requirement: ECS Presentation Materialization
Presentation 层 SHALL 通过 ECS-to-ECS materialization 维护表现实体，并 SHALL NOT 使用 GameObject proxy 表示游戏实体。

#### Scenario: Node presentation is materialized from view
- **GIVEN** 存在 node presentation view
- **AND** 存在已烘焙的 node presentation prefab
- **WHEN** Presentation materialization 系统更新
- **THEN** 系统创建或更新一个 presentation entity
- **AND** 该 presentation entity 记录它的 source domain entity
- **AND** 该 presentation entity 的表现状态来自 presentation view

#### Scenario: Relation presentation is materialized from view
- **GIVEN** 存在 relation presentation view
- **AND** 存在已烘焙的 relation presentation prefab
- **WHEN** Presentation materialization 系统更新
- **THEN** 系统创建或更新一个 relation presentation entity
- **AND** 该 presentation entity 的表现状态来自 relation presentation view

#### Scenario: Presentation does not write domain facts
- **GIVEN** Presentation materialization 系统更新 node、relation 或 scoped body debug presentation entity
- **WHEN** 更新完成
- **THEN** `GridPosition`、Tree、`GraphEdge`、`BodyMember`、Body 和 destroy request 等 domain facts 不会被 Presentation 层写入

### Requirement: Presentation Prefab Catalog
表现层 SHALL 通过 Baker 烘焙表现 prefab catalog，运行时 SHALL 只实例化 ECS presentation prefab。

#### Scenario: Catalog provides node and relation prefabs
- **GIVEN** Authoring 中配置了 node presentation prefab 和 relation presentation prefab
- **WHEN** Baker 运行
- **THEN** 系统生成 `PresentationPrefabCatalog`
- **AND** catalog 保存 node 和 relation 的 ECS prefab entity 引用

#### Scenario: Runtime uses baked ECS prefab
- **GIVEN** `PresentationPrefabCatalog` 已存在
- **WHEN** Presentation materialization 系统需要创建新的表现实体
- **THEN** 系统实例化 catalog 中的 ECS prefab
- **AND** 系统不会调用 GameObject 实例化路径

#### Scenario: Runtime waits without catalog
- **GIVEN** presentation view 已存在
- **AND** `PresentationPrefabCatalog` 不存在
- **WHEN** Presentation materialization 系统更新
- **THEN** 系统不会创建 GameObject proxy
- **AND** 系统不会创建独立渲染路径

### Requirement: Entities Graphics Instancing Compatibility
表现 prefab SHALL 使用 Entities Graphics 兼容的共享渲染资源形状，以便后续 GPU instancing 可以复用 Mesh 和 Material。

#### Scenario: Shared render resources are preserved
- **GIVEN** 多个 domain entity 使用同一种 node presentation prefab
- **WHEN** Presentation materialization 系统创建多个 node presentation entity
- **THEN** 这些 presentation entity 复用 prefab 上烘焙的共享 Mesh 和 Material 配置
- **AND** 单实例差异由 transform 或 presentation data 表达

#### Scenario: Runtime does not duplicate materials per entity
- **GIVEN** 多个 presentation entity 被创建
- **WHEN** 系统更新它们的表现状态
- **THEN** 系统不会为每个实例运行时复制独立 Material

### Requirement: Structural Debug Presentation Views
`BehaviorPresentationRelationView` 和 `BehaviorPresentationBodyView<TScope>` SHALL 作为结构调试表现输入存在；第一版 SHALL NOT 要求 Presentation 直接读取 Relation facts 来创建这些 view。

#### Scenario: Relation presentation view is manually materialized
- **GIVEN** 测试手动创建了 `BehaviorPresentationRelationView`
- **WHEN** Presentation materialization 系统更新
- **THEN** 系统根据该 view 创建或更新 relation presentation entity
- **AND** Presentation 不直接读取 `GraphEdge`

#### Scenario: Body presentation view is debug-only
- **GIVEN** 测试手动创建了 `BehaviorPresentationBodyView<TScope>`
- **WHEN** Presentation materialization 系统更新
- **THEN** 系统把该 view 当作调试表现输入
- **AND** 该 view 不成为行为入口或权威事实

### Requirement: Presentation Event Cues
Presentation cue SHALL 表达瞬时表现输入；第一版 SHALL 支持由测试或调试 bootstrap 手动创建 cue，真实 domain / behavior result bridge SHALL 后续接入同一组 cue。

#### Scenario: Displacement cue is consumed as presentation input
- **GIVEN** 存在 `PresentationDisplacementCue`
- **WHEN** Presentation materialization 或 cue 消费系统更新
- **THEN** cue 可驱动表现反馈
- **AND** cue 不改变长期 node、relation 或 scoped body debug 表现状态

#### Scenario: Destroy cue is consumed as presentation input
- **GIVEN** 存在 `PresentationDestroyingCue` 或 `PresentationDestroyedCue`
- **WHEN** Presentation materialization 或 cue 消费系统更新
- **THEN** cue 可驱动销毁表现反馈
- **AND** Presentation 不直接写 `DestroyRequest` 或销毁 Domain entity

#### Scenario: Cue does not become authority
- **GIVEN** 表现 cue 已创建
- **WHEN** 后续 Presentation 系统更新
- **THEN** 长期表现状态仍然由 presentation view 决定

### Requirement: Future Behavior Emission Boundary
后续 Service / Behavior 发射系统 SHALL 复用本 change 定义的 presentation view / cue；该后续系统 SHALL NOT 要求 Presentation 读取 Tree、Relation Graph 或 Body。

#### Scenario: Future behavior emission reuses the contract
- **GIVEN** 后续 Service / Behavior 已经基于 Relation public facts 生成 presentation view
- **WHEN** Presentation materialization 系统更新
- **THEN** Presentation 按同一组 view / cue materialize
- **AND** Presentation 不需要知道这些 view 来自测试、调试 bootstrap 或真实 Behavior emission

### Requirement: UGUI Boundary
表现层 SHALL 不实现 UGUI；UGUI 后续 SHALL 作为独立 UI 层读取 ECS 状态或 UI 专用事件。

#### Scenario: Entity presentation does not depend on UGUI
- **GIVEN** 没有任何 UGUI 系统存在
- **WHEN** Presentation materialization 系统更新
- **THEN** ECS 实体表现仍可通过 presentation entity 维护

### Requirement: Behavior Node Presentation Emission
Service / Behavior SHALL 提供 node presentation emission 系统，把已批准的 public facts 转换成 `BehaviorPresentationNodeView`，且不要求 Presentation 读取 Domain 或 Behavior 内部状态。

#### Scenario: Eligible grid entity emits node view
- **GIVEN** 一个 entity 拥有 `GridPosition`、`GridPresenceTag` 和 `StableEntityId`
- **AND** `EntityLifecycle.CanUse` 对该 entity 返回 true
- **WHEN** node presentation emission 系统在授权 tick 中更新
- **THEN** source entity 拥有 `BehaviorPresentationNodeView`
- **AND** 该 view 记录 source entity、grid position、stable id 和当前 tick

#### Scenario: Node view updates from changed grid position
- **GIVEN** 一个符合条件的 source entity 已经拥有 `BehaviorPresentationNodeView`
- **AND** 它的 `GridPosition` 已通过授权事实写入者改变
- **WHEN** node presentation emission 系统在授权 tick 中更新
- **THEN** 已有 view 根据当前 `GridPosition` 更新
- **AND** emission 系统不创建 presentation entity

#### Scenario: Ineligible source does not emit node view
- **GIVEN** 一个 entity 缺少 `GridPresenceTag` 或 `StableEntityId`
- **WHEN** node presentation emission 系统更新
- **THEN** 该 entity 不会获得 `BehaviorPresentationNodeView`

#### Scenario: Pending destroy source does not keep node view
- **GIVEN** 一个 entity 拥有 `BehaviorPresentationNodeView`
- **AND** `EntityLifecycle.CanUse` 判定该 entity 已不可用
- **WHEN** node presentation emission 系统在授权 tick 中更新
- **THEN** source entity 不再拥有 `BehaviorPresentationNodeView`

### Requirement: Behavior Node Emission Tick Boundary
Behavior node presentation emission SHALL 在既有 tick pipeline 内运行，位置晚于 Domain / Commit facts 可用之后，早于 Presentation materialization 消费 view 之前。

#### Scenario: Emission waits without authorized tick
- **GIVEN** 一个符合条件的 grid entity 存在
- **AND** 当前 `TickPipelineEvent.Flags` 不包含 `ActiveGameplay`、`Commit` 或 `Cleanup`
- **WHEN** node presentation emission 系统更新
- **THEN** 不创建或更新 `BehaviorPresentationNodeView`

#### Scenario: Emission precedes materialization
- **GIVEN** 一个符合条件的 grid entity 存在
- **AND** node presentation prefab catalog 存在
- **WHEN** 一个 tick 依次运行 node presentation emission 和 Presentation materialization
- **THEN** node presentation emission 在 Presentation materialization 读取之前写入 `BehaviorPresentationNodeView`
- **AND** Presentation materialization 可以在同一 tick 创建或更新 node presentation entity

### Requirement: Behavior Node Emission Preserves Authority Boundaries
Behavior node presentation emission SHALL 只写 presentation input state，并 SHALL NOT 成为 Domain fact writer、behavior result producer 或 rendering path。

#### Scenario: Emission does not write authority facts
- **GIVEN** node presentation emission 系统更新符合条件和不符合条件的 entities
- **WHEN** 更新完成
- **THEN** 它没有写入 `GridPosition`、Tree、`GraphEdge`、`BodyMember`、Body、`DestroyRequest`、`PendingDestroy`、GameplayTag authority facts、`BehaviorResult` 或 `BehaviorRequestTerminal`

#### Scenario: Presentation remains view-only
- **GIVEN** `BehaviorPresentationNodeView` 由 Behavior node presentation emission 创建
- **WHEN** Presentation materialization 更新
- **THEN** Presentation 仍然只读取 presentation view / cue 和 prefab catalog
- **AND** Presentation 不需要知道 view 来自测试、debug bootstrap 还是真实 Behavior node presentation emission


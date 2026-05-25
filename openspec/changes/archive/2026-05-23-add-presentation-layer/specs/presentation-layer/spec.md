## ADDED Requirements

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

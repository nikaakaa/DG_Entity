## ADDED Requirements

### Requirement: ECS Presentation Projection
表现层 SHALL 通过 ECS-to-ECS 投影维护表现实体，并 SHALL NOT 使用 GameObject proxy 表示游戏实体。

#### Scenario: Node presentation is projected from grid position
- **GIVEN** 一个可用的 domain entity 带有 `GridPosition`
- **AND** 存在已烘焙的 node presentation prefab
- **WHEN** 表现投影系统更新
- **THEN** 系统创建或更新一个 presentation entity
- **AND** 该 presentation entity 记录它的 source domain entity
- **AND** 该 presentation entity 的表现位置来自 `GridPosition`

#### Scenario: Presentation does not write domain facts
- **GIVEN** 表现投影系统更新 node 或 relation presentation entity
- **WHEN** 更新完成
- **THEN** `GridPosition`、`RelationEdge`、`RelationGroupMember` 和 destroy request 等 domain facts 不会被表现层写入

### Requirement: Presentation Prefab Catalog
表现层 SHALL 通过 Baker 烘焙表现 prefab catalog，运行时 SHALL 只实例化 ECS presentation prefab。

#### Scenario: Catalog provides node and relation prefabs
- **GIVEN** Authoring 中配置了 node presentation prefab 和 relation presentation prefab
- **WHEN** Baker 运行
- **THEN** 系统生成 `PresentationPrefabCatalog`
- **AND** catalog 保存 node 和 relation 的 ECS prefab entity 引用

#### Scenario: Runtime uses baked ECS prefab
- **GIVEN** `PresentationPrefabCatalog` 已存在
- **WHEN** 表现投影系统需要创建新的表现实体
- **THEN** 系统实例化 catalog 中的 ECS prefab
- **AND** 系统不会调用 GameObject 实例化路径

### Requirement: Entities Graphics Instancing Compatibility
表现 prefab SHALL 使用 Entities Graphics 兼容的共享渲染资源形状，以便后续 GPU instancing 可以复用 Mesh 和 Material。

#### Scenario: Shared render resources are preserved
- **GIVEN** 多个 domain entity 使用同一种 node presentation prefab
- **WHEN** 表现投影系统创建多个 node presentation entity
- **THEN** 这些 presentation entity 复用 prefab 上烘焙的共享 Mesh 和 Material 配置
- **AND** 单实例差异由 transform 或 presentation data 表达

#### Scenario: Runtime does not duplicate materials per entity
- **GIVEN** 多个 presentation entity 被创建
- **WHEN** 系统更新它们的表现状态
- **THEN** 系统不会为每个实例运行时复制独立 Material

### Requirement: Relation Presentation Projection
表现层 SHALL 从当前可用的 `RelationEdge` facts 投影 relation presentation entity。

#### Scenario: Relation presentation is projected from relation edge
- **GIVEN** 一个可用的 `RelationEdge` 连接可用的 endpoint A 和 B
- **AND** 存在已烘焙的 relation presentation prefab
- **WHEN** 表现投影系统更新
- **THEN** 系统创建或更新一个 relation presentation entity
- **AND** 该 presentation entity 记录 source edge、A 和 B

#### Scenario: Unavailable relation facts are skipped
- **GIVEN** `RelationEdge` 自身或任一 endpoint 不可用
- **WHEN** 表现投影系统更新
- **THEN** 系统不会为该 relation edge 创建普通 relation presentation entity

### Requirement: Presentation Event Cues
表现层 SHALL 从已存在的 transient events 派生表现 cue，并 SHALL 保持长期表现状态可由当前 ECS facts 重建。

#### Scenario: Displacement result creates cue
- **GIVEN** 存在 domain displacement result transient event
- **WHEN** 表现 cue bridge 系统更新
- **THEN** 系统创建 `PresentationDisplacementCue`
- **AND** cue 记录 target / body、成功状态和失败原因

#### Scenario: Destroy lifecycle event creates cue
- **GIVEN** 存在 `EntityDestroyingEvent` 或 `EntityDestroyedEvent`
- **WHEN** 表现 cue bridge 系统更新
- **THEN** 系统创建对应的 destroying 或 destroyed presentation cue

#### Scenario: Cue does not become authority
- **GIVEN** 表现 cue 已创建
- **WHEN** 后续表现投影系统更新
- **THEN** 长期 node 和 relation 表现状态仍然由 `GridPosition`、`RelationEdge` 等当前 ECS facts 决定

### Requirement: Presentation Timing
表现投影和 cue bridge SHALL 在可读取本 tick 结果的位置运行，并 SHALL 在 transient event cleanup 之前消费事件。

#### Scenario: Projection sees displacement results
- **GIVEN** displacement system 在当前 tick 修改了 `GridPosition` 并创建了 displacement result
- **WHEN** 表现层系统在同一 tick 更新
- **THEN** node presentation state 读取更新后的 `GridPosition`
- **AND** cue bridge 能读取 displacement result

#### Scenario: Cleanup happens after cue bridge
- **GIVEN** 当前 tick 存在 transient events
- **WHEN** 表现 cue bridge 系统更新
- **THEN** cue bridge 在 `EventCleanupSystem` 销毁 transient events 之前读取它们

### Requirement: UGUI Boundary
表现层 SHALL 不实现 UGUI；UGUI 后续 SHALL 作为独立 UI 层读取 ECS 状态或 UI 专用事件。

#### Scenario: Entity presentation does not depend on UGUI
- **GIVEN** 没有任何 UGUI 系统存在
- **WHEN** 表现投影系统更新
- **THEN** ECS 实体表现仍可通过 presentation entity 维护

## ADDED Requirements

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

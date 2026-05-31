## ADDED Requirements

### Requirement: RopeConstraint 模块边界
Movement RopeConstraint MUST be a concrete Movement module that enforces approved rope distance constraints before Movement Contribution Reducer runs. It MUST NOT introduce an independent Rope behavior request, private behavior pipeline, private commit path, private result lifecycle, EventBus, hidden queue, runtime mutable handler registry, or runtime reflection dispatch.

#### Scenario: RopeConstraint 接入 Movement contribution 阶段
- **GIVEN** one or more current tick movement contributions exist
- **WHEN** RopeConstraint processes them
- **THEN** it may produce rope correction movement contributions before Movement Contribution Reducer
- **AND** those correction contributions continue through Movement Contribution Reducer, Movement Solve, Plan Arbitration, Commit, and Result Lifecycle
- **AND** RopeConstraint does not create a separate `RopeRequest`

#### Scenario: RopeConstraint 不拥有权威写入
- **WHEN** RopeConstraint evaluates rope constraints
- **THEN** it does not write `GridPosition`
- **AND** it does not create `BehaviorConsequencePlan`
- **AND** it does not create `BehaviorResult`
- **AND** it does not write `GraphEdge`, `RopeEdgeTag`, GE authority facts, gameplay tag authority facts, Presentation views, or Presentation cues

#### Scenario: RopeConstraint 不新增私有管线
- **WHEN** RopeConstraint is implemented as a module
- **THEN** it attaches only to approved Behavior / Movement system groups
- **AND** it does not create a private TickPipeline, EventBus, hidden queue, private commit path, private result lifecycle, runtime mutable handler registry, or runtime reflection scan

### Requirement: RopeConstraint 只读绳边和 Ropeable 能力
Movement RopeConstraint MUST read existing relation and capability facts as inputs. It MUST read rope endpoint capability through `OwnedGameplayTag(Ropeable)` or an approved equivalent read-only semantic query, and MUST NOT create, delete, retag, or otherwise mutate `GraphEdge`, `RopeEdgeTag`, `RopeEdgeDefinitionRef`, GE authority facts, or gameplay tag authority facts.

#### Scenario: RopeConstraint 读取已有 RopeEdgeTag
- **GIVEN** two endpoints are connected by an existing `GraphEdge` with `RopeEdgeTag`
- **WHEN** RopeConstraint collects its rope graph snapshot
- **THEN** it may read that edge as an input relation
- **AND** it does not create, delete, retag, or destroy the edge

#### Scenario: Ropeable 是 GE granted tag 视图
- **GIVEN** an endpoint has `OwnedGameplayTag(Ropeable)` with count greater than zero
- **WHEN** RopeConstraint determines whether the endpoint can receive correction
- **THEN** it reads that tag through an approved query or movement capability query
- **AND** it does not mutate `OwnedGameplayTag`, `ActiveGameplayEffect`, or concrete GE specs

#### Scenario: GE 不执行 rope 求解
- **WHEN** GE or gameplay tag data provides Ropeable capability or approved rope parameters
- **THEN** RopeConstraint treats that data as read-only input
- **AND** GE lifecycle does not traverse rope graph, solve rope distance constraints, write movement contributions, create plans, or write authority facts

### Requirement: RopeDefinition 静态配置
Movement RopeConstraint MUST support static RopeDefinition data for integer-grid rope constraints. A RopeDefinition MUST include a stable `RopeDefinitionId`, integer `RestLengthCells`, integer `MaxLengthCells`, `SolverBudget`, `VisualStyleId`, `RequiredEndpointTag`, and MAY include a `Breakable` placeholder that does not affect runtime behavior in this change.

#### Scenario: RopeDefinition declares integer grid length
- **WHEN** a RopeDefinition is loaded or validated
- **THEN** `RestLengthCells` and `MaxLengthCells` are treated as integer grid distances
- **AND** `0 <= RestLengthCells <= MaxLengthCells`
- **AND** invalid length definitions are rejected deterministically

#### Scenario: Missing edge definition uses default
- **GIVEN** a rope edge has `RopeEdgeTag` but no approved RopeDefinition reference
- **WHEN** RopeConstraint evaluates the edge
- **THEN** it uses the approved default RopeDefinition
- **AND** the default definition may express the existing length-one adjacency rope

#### Scenario: Static config does not carry runtime solve state
- **WHEN** RopeDefinition data is inspected
- **THEN** it does not include runtime endpoint entity, direction, current rope distance, blocker, winner, correction vector, request id, or query result values

#### Scenario: Breakable is placeholder only
- **GIVEN** a RopeDefinition has `Breakable = true` or equivalent placeholder data
- **WHEN** RopeConstraint evaluates an overstretched or blocked rope
- **THEN** this change does not create a Graph destroy request
- **AND** it does not delete, retag, or detach the rope edge

### Requirement: 不可伸长整数格 Rope Constraint
Movement RopeConstraint MUST model rope distance as an inelastic integer-grid constraint. It MUST use `MaxLengthCells` as the maximum allowed Manhattan endpoint distance, MAY expose `RestLengthCells` for status or presentation, and MUST NOT infer diagonal movement, continuous physics, elastic tension, swing, rotation, or rope breakage.

#### Scenario: MaxLength controls violation
- **GIVEN** a RopeDefinition has `MaxLengthCells = N`
- **WHEN** RopeConstraint evaluates a rope edge
- **THEN** the edge is valid when `abs(dx) + abs(dy) <= N`
- **AND** the edge is violated when `abs(dx) + abs(dy) > N`

#### Scenario: Slack rope produces no correction
- **GIVEN** a movement contribution would leave the connected endpoints within `MaxLengthCells`
- **WHEN** RopeConstraint evaluates the rope edge
- **THEN** it produces no rope correction movement contribution for that edge

#### Scenario: Violated rope produces cardinal correction candidate
- **GIVEN** a movement contribution would make `abs(dx) + abs(dy)` exceed `MaxLengthCells`
- **AND** a connected endpoint can receive rope correction
- **WHEN** RopeConstraint evaluates the rope edge
- **THEN** it may produce a cardinal correction candidate for that endpoint
- **AND** it does not directly move that endpoint

#### Scenario: RestLength does not create elasticity
- **GIVEN** endpoint distance is greater than `RestLengthCells` but not greater than `MaxLengthCells`
- **WHEN** RopeConstraint evaluates the rope edge
- **THEN** it may report slack / taut status for debug or presentation
- **AND** it does not generate elastic pullback movement only because RestLength was exceeded

#### Scenario: Diagonal correction is unresolved
- **GIVEN** a violated rope constraint would require diagonal or multi-axis correction
- **WHEN** RopeConstraint evaluates the correction
- **THEN** it marks the rope correction unresolved or failed through approved terminal / Trace semantics
- **AND** it does not guess a diagonal winner by ECS query order

### Requirement: Rope propagation roles and bounded reduction
Movement RopeConstraint MUST treat active / passive endpoints as propagation-round roles, reduce correction candidates deterministically per endpoint, and use the RopeDefinition `SolverBudget` or an approved equivalent explicit bound to prevent cycles, branching graphs, or repeated corrections from causing unbounded work.

#### Scenario: Active and passive endpoints are propagation roles
- **GIVEN** endpoint A has a current propagation round proposed movement
- **AND** endpoint B is connected to A by `RopeEdgeTag`
- **WHEN** RopeConstraint evaluates that edge
- **THEN** A is treated as the active endpoint for that propagation round
- **AND** B is treated as the passive endpoint that may receive correction
- **AND** a correction emitted for B may become an active proposed movement in a later bounded propagation round

#### Scenario: Same endpoint same direction corrections merge
- **GIVEN** multiple rope correction candidates target the same endpoint in the same tick
- **AND** all candidates have the same cardinal direction
- **WHEN** RopeConstraint reduces those candidates
- **THEN** it may merge them into one rope correction movement contribution
- **AND** the merge does not write authority facts

#### Scenario: Same endpoint incompatible corrections are unresolved
- **GIVEN** multiple rope correction candidates target the same endpoint in the same tick
- **AND** the candidates are opposing, perpendicular, or otherwise incompatible
- **WHEN** RopeConstraint reduces those candidates
- **THEN** it marks the correction unresolved or terminal through approved semantics
- **AND** it does not choose a winner by rope edge query order

#### Scenario: Fixed budget prevents cycles
- **GIVEN** rope edges form a chain, branch, or cycle
- **WHEN** RopeConstraint propagates corrections
- **THEN** it uses `SolverBudget`, visited state, snapshot state, or an approved bounded equivalent
- **AND** when the budget is exceeded or the graph does not stabilize, it marks the correction unresolved
- **AND** it does not continue unbounded processing

### Requirement: Rope movement atomicity
Movement RopeConstraint MUST associate required rope correction contributions with their root movement request or equivalent causality so downstream movement reduction, solve, plan arbitration, commit, and result lifecycle can treat the related rope movement set atomically. A related rope movement set MUST NOT partially commit when a required correction is blocked, unresolved, or loses final plan arbitration.

#### Scenario: Chain rope movement succeeds together
- **GIVEN** A is connected to B and B is connected to C by rope edges
- **AND** A has a movement contribution that requires B and C corrections
- **WHEN** RopeConstraint and downstream movement stages all succeed
- **THEN** A, B, and C movement outcomes are committed through the normal Movement Plan and Commit path
- **AND** no endpoint is moved by RopeConstraint directly

#### Scenario: Wall blocks required correction
- **GIVEN** A is connected to B by a rope edge
- **AND** A has a movement contribution that requires B to move
- **AND** B's required correction is blocked by a wall or static obstacle in downstream movement solve / plan
- **WHEN** the related rope movement set is resolved
- **THEN** the related root request is blocked, failed, or unresolved through approved result semantics
- **AND** A does not commit a partial movement that leaves the rope constraint violated

#### Scenario: Final arbitration conflict blocks related set
- **GIVEN** a rope correction reaches Movement Plan Arbitration
- **AND** the final plan conflicts with another approved write to the same grid fact
- **WHEN** arbitration rejects the rope-related plan
- **THEN** the related rope movement set does not partially commit
- **AND** final `GridPosition` authority remains owned by Commit

#### Scenario: Immovable endpoint blocks related rope movement
- **GIVEN** a proposed movement would make a rope edge distance greater than `MaxLengthCells`
- **AND** either endpoint cannot receive or preserve the required rope correction because it is not Ropeable, cannot translate, or is unavailable
- **WHEN** RopeConstraint evaluates that edge
- **THEN** it blocks, fails, or marks unresolved the related rope movement through approved terminal / Trace semantics
- **AND** it does not apply a doubled force model to the other endpoint
- **AND** it does not emit a correction that bypasses the immovable endpoint

### Requirement: RopeConstraint 模块静态声明
Movement RopeConstraint static configuration MUST describe only module-level contracts such as module id, input / output kind, stage attachment, capability requirement ids, result reason ids, and optional static metadata ids. It MUST NOT carry runtime endpoint, direction, target entity, current distance, blocker, winner, correction vector, or query result values.

#### Scenario: Static config declares RopeConstraint contract only
- **WHEN** RopeConstraint is declared in static behavior configuration or generated catalog metadata
- **THEN** the declaration may include `ModuleId`, input kind, output kind, stage id, result reason id, capability id, and approved static metadata id
- **AND** it does not include runtime endpoint entity, movement direction, current rope distance, blocker, winner, or correction vector

#### Scenario: Config does not execute RopeConstraint algorithm
- **WHEN** runtime consumes RopeConstraint static metadata
- **THEN** concrete ECS systems still execute RopeConstraint through approved system groups
- **AND** the catalog does not traverse rope graph, reduce candidates, produce movement contributions, create plans, or write authority facts

#### Scenario: RopeConstraint config does not modify shared pipeline
- **WHEN** a RopeConstraint module declaration is added to static config tables or generated metadata
- **THEN** shared VM, request lifecycle, resolver, plan arbitration, commit, and result lifecycle systems do not need concrete Rope-specific switch branches
- **AND** module execution remains owned by the concrete RopeConstraint module systems

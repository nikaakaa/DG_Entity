## ADDED Requirements

### Requirement: RopeConstraint 模块边界
Movement RopeConstraint MUST be a concrete Movement module contract that enforces approved rope distance constraints before Movement Contribution Reducer runs. It MUST NOT introduce an independent Rope behavior request, private behavior pipeline, private commit path, private result lifecycle, EventBus, hidden queue, runtime mutable handler registry, or runtime reflection dispatch.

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
- **AND** it does not write Presentation views or cues

#### Scenario: RopeConstraint 不新增私有管线
- **WHEN** RopeConstraint is implemented as a module
- **THEN** it attaches only to approved Behavior / Movement system groups
- **AND** it does not create a private TickPipeline, EventBus, hidden queue, private commit path, private result lifecycle, runtime mutable handler registry, or runtime reflection scan

### Requirement: RopeConstraint 只读关系和能力输入
Movement RopeConstraint MUST read existing relation and capability facts as inputs. It MUST NOT create, delete, retag, or otherwise mutate `GraphEdge`, `RopeEdgeTag`, `BodyMember`, `BodyMemberOwner`, `BodySourceTag`, GE authority facts, or gameplay tag authority facts.

#### Scenario: RopeConstraint 读取已有 RopeEdgeTag
- **GIVEN** two endpoints are connected by an existing `GraphEdge` with `RopeEdgeTag`
- **WHEN** RopeConstraint collects its rope graph snapshot
- **THEN** it may read that edge as an input relation
- **AND** it does not create, delete, retag, or destroy the edge

#### Scenario: Ropeable 是只读能力输入
- **GIVEN** an endpoint has an approved ropeable capability view
- **WHEN** RopeConstraint determines whether the endpoint can receive correction
- **THEN** it reads that view through an approved query or component contract
- **AND** it does not mutate the GE, tag, or capability authority behind that view

#### Scenario: GE 不执行 rope 求解
- **WHEN** GE or gameplay tag data provides ropeable capability or rope parameters
- **THEN** RopeConstraint treats that data as read-only input
- **AND** GE lifecycle does not traverse rope graph, solve rope distance constraints, write movement contributions, create plans, or write authority facts

### Requirement: 不可形变曼哈顿 Rope Constraint
Movement RopeConstraint v0 MUST model rope distance as an inelastic Manhattan adjacency constraint with fixed ropeLength = 1. It MUST treat rope correction as cardinal movement correction and MUST NOT infer diagonal movement, continuous physics, elastic tension, swing, rotation, rope breakage, or runtime-configured rope length.

#### Scenario: v0 rope length is fixed to one
- **WHEN** RopeConstraint v0 evaluates a rope edge
- **THEN** it treats the valid endpoint distance as `abs(dx) + abs(dy) <= 1`
- **AND** it does not read rope length from static config, runtime request payload, edge data, GE modifier, or query result

#### Scenario: Slack rope produces no correction
- **GIVEN** a movement contribution would leave the connected endpoints within rope length
- **WHEN** RopeConstraint evaluates the rope edge
- **THEN** it produces no rope correction movement contribution for that edge

#### Scenario: Violated rope produces cardinal correction candidate
- **GIVEN** a movement contribution would make `abs(dx) + abs(dy)` exceed rope length
- **AND** a connected endpoint can receive rope correction
- **WHEN** RopeConstraint evaluates the rope edge
- **THEN** it may produce a cardinal correction candidate for that endpoint
- **AND** it does not directly move that endpoint

#### Scenario: Active and passive endpoints are propagation roles
- **GIVEN** endpoint A has a current propagation round proposed movement
- **AND** endpoint B is connected to A by `RopeEdgeTag`
- **WHEN** RopeConstraint evaluates that edge
- **THEN** A is treated as the active endpoint for that propagation round
- **AND** B is treated as the passive endpoint that may receive correction
- **AND** a correction emitted for B may become an active proposed movement in a later bounded propagation round

#### Scenario: Diagonal correction is unresolved in v0
- **GIVEN** a violated rope constraint would require diagonal or multi-axis correction
- **WHEN** RopeConstraint v0 evaluates the correction
- **THEN** it marks the rope correction unresolved or failed through approved terminal / Trace semantics
- **AND** it does not guess a diagonal winner by ECS query order

#### Scenario: Incompatible active endpoint movement is unresolved
- **GIVEN** both endpoints of a rope edge have current tick proposed movement
- **AND** their moved snapshot would make Manhattan distance greater than 1
- **WHEN** RopeConstraint v0 evaluates the edge
- **THEN** it marks the correction unresolved or terminal through approved semantics
- **AND** it does not choose one active endpoint as winner by ECS query order

#### Scenario: Immovable endpoint blocks related rope movement
- **GIVEN** a proposed movement would make a rope edge distance greater than 1
- **AND** either endpoint cannot receive or preserve the required rope correction because it is not ropeable, cannot translate, or is unavailable
- **WHEN** RopeConstraint v0 evaluates that edge
- **THEN** it blocks, fails, or marks unresolved the related rope movement through approved terminal / Trace semantics
- **AND** it does not apply a doubled force model to the other endpoint
- **AND** it does not emit a correction that bypasses the immovable endpoint

### Requirement: Rope correction 聚合与预算
Movement RopeConstraint MUST reduce correction candidates per affected endpoint deterministically before emitting movement correction. It MUST use fixed iteration budget or an equivalent explicit bounded strategy to prevent cycles, branching graphs, or repeated corrections from causing unbounded work.

#### Scenario: 同 endpoint 同向 correction 合并
- **GIVEN** multiple rope correction candidates target the same endpoint in the same tick
- **AND** all candidates have the same cardinal direction
- **WHEN** RopeConstraint reduces those candidates
- **THEN** it may merge them into one rope correction movement contribution
- **AND** the merge does not write authority facts

#### Scenario: 同 endpoint 冲突 correction unresolved
- **GIVEN** multiple rope correction candidates target the same endpoint in the same tick
- **AND** the candidates are opposing, perpendicular, or otherwise incompatible in v0
- **WHEN** RopeConstraint reduces those candidates
- **THEN** it marks the correction unresolved or terminal through approved semantics
- **AND** it does not choose a winner by rope edge query order

#### Scenario: 固定预算避免死循环
- **GIVEN** rope edges form a chain, branch, or cycle
- **WHEN** RopeConstraint propagates corrections
- **THEN** it uses a fixed iteration budget, visited state, snapshot state, or an approved bounded equivalent
- **AND** when the budget is exceeded or the graph does not stabilize, it marks the correction unresolved
- **AND** it does not continue unbounded processing

### Requirement: RopeConstraint 模块静态声明
Movement RopeConstraint static configuration MUST describe only module-level contracts such as module id, input / output kind, stage attachment, capability requirement ids, result reason ids, and optional static metadata ids. It MUST NOT carry runtime endpoint, direction, target entity, current distance, blocker, winner, correction vector, or query result values.

#### Scenario: 静态配置只声明 RopeConstraint 契约
- **WHEN** RopeConstraint is declared in static behavior configuration or generated catalog metadata
- **THEN** the declaration may include `ModuleId`, input kind, output kind, stage id, result reason id, capability id, and approved static metadata id
- **AND** it does not include runtime endpoint entity, movement direction, current rope distance, blocker, winner, or correction vector

#### Scenario: 配置不执行 RopeConstraint 算法
- **WHEN** runtime consumes RopeConstraint static metadata
- **THEN** concrete ECS systems still execute RopeConstraint through approved system groups
- **AND** the catalog does not traverse rope graph, reduce candidates, produce movement contributions, create plans, or write authority facts

#### Scenario: 新增 RopeConstraint 配置不修改主管线
- **WHEN** a RopeConstraint module declaration is added to static config tables or generated metadata
- **THEN** shared VM, request lifecycle, resolver, plan arbitration, commit, and result lifecycle systems do not need concrete Rope-specific switch branches
- **AND** module execution remains owned by the concrete RopeConstraint module systems

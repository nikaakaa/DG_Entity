## ADDED Requirements

### Requirement: Forced Adjacency Relation Protocol Entry
Relation Protocol SHALL provide an approved way to submit forced adjacency graph create and destroy requests. The protocol entry SHALL preserve the two endpoints but SHALL NOT assign leader / follower, snake, tendon, or actor / subject semantics to them.

#### Scenario: Create forced adjacency request
- **GIVEN** external code requests a forced adjacency constraint between A and B
- **WHEN** it uses `RelationCrud.CreateEdge(A, B).WithEdgeTag<ForcedAdjacencyConstraintEdgeTag>()` or an equivalent approved helper
- **THEN** a `GraphCreateRequest` is created
- **AND** the request carries `ForcedAdjacencyConstraintEdgeTag`
- **AND** no `GraphEdge` is written directly by the caller
- **AND** downstream movement treats A and B as unordered endpoints

#### Scenario: Delete forced adjacency request
- **GIVEN** an existing edge has `GraphEdge + ForcedAdjacencyConstraintEdgeTag`
- **WHEN** external code deletes the constraint through the approved Relation Protocol path
- **THEN** a `GraphDestroyRequest` is created
- **AND** the caller does not directly destroy the edge entity

### Requirement: Forced Adjacency Multi-Connection
The approved forced adjacency debug and protocol helper path SHALL allow multiple forced adjacency edges incident to the same endpoint unless another Graph validation rule rejects the exact duplicate edge. It MUST NOT enforce one outgoing edge, leader, follower, head, tail, or snake-specific cardinality rules.

#### Scenario: Endpoint can connect to multiple neighbors
- **GIVEN** A already has a forced adjacency edge to B
- **WHEN** the Runtime World Editor forced adjacency entry creates A--C through Relation Protocol
- **THEN** it may submit a second create request
- **AND** it does not reject the request because A already has a forced adjacency neighbor

#### Scenario: Exact duplicate is skipped or rejected deterministically
- **GIVEN** A already has a forced adjacency edge to B
- **WHEN** an external entry tries to create A--B again
- **THEN** the helper skips or rejects the exact duplicate deterministically
- **AND** it does not create two identical active edge facts for the same unordered endpoint pair

### Requirement: Forced Adjacency Protocol Does Not Create A Split Path
Forced adjacency protocol helpers SHALL only create approved Relation Protocol requests. They SHALL NOT write `GraphEdge`, `GridPosition`, `BodyMember`, movement contribution, terminal, trace, presentation view, or custom event state directly.

#### Scenario: Protocol helper writes request only
- **WHEN** forced adjacency create / delete helpers run
- **THEN** they create Graph lifecycle requests through Relation Protocol
- **AND** they do not bypass GraphLifecycleSystem
- **AND** they do not introduce a private relation lifecycle

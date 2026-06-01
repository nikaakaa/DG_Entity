## ADDED Requirements

### Requirement: SnakeLink Relation Protocol Entry
Relation Protocol SHALL provide an approved way to submit SnakeLink graph create and destroy requests. The protocol entry SHALL preserve the two endpoints but SHALL NOT assign leader / follower semantics to them.

#### Scenario: Create SnakeLink request
- **GIVEN** external code requests a SnakeLink between A and B
- **WHEN** it uses `RelationCrud.CreateEdge(A, B).WithEdgeTag<SnakeTendonEdgeTag>()` or an equivalent approved helper
- **THEN** a `GraphCreateRequest` is created
- **AND** the request carries `SnakeTendonEdgeTag`
- **AND** no `GraphEdge` is written directly by the caller
- **AND** downstream movement treats A and B as unordered endpoints

#### Scenario: Delete SnakeLink request
- **GIVEN** an existing edge has `GraphEdge + SnakeTendonEdgeTag`
- **WHEN** external code deletes the link through the approved Relation Protocol path
- **THEN** a `GraphDestroyRequest` is created
- **AND** the caller does not directly destroy the edge entity

### Requirement: SnakeLink Multi-Connection
The approved SnakeLink debug and protocol helper path SHALL allow multiple SnakeLink edges incident to the same endpoint unless another Graph validation rule rejects the exact duplicate edge. It MUST NOT enforce a one outgoing edge limit.

#### Scenario: Endpoint can connect to multiple neighbors
- **GIVEN** A already has a SnakeLink edge to B
- **WHEN** the Runtime World Editor SnakeLink entry creates A--C through Relation Protocol
- **THEN** it may submit a second create request
- **AND** it does not reject the request because A already has a SnakeLink neighbor

#### Scenario: Exact duplicate is skipped or rejected deterministically
- **GIVEN** A already has a SnakeLink edge to B
- **WHEN** an external entry tries to create A--B again
- **THEN** the helper skips or rejects the exact duplicate deterministically
- **AND** it does not create two identical active edge facts for the same unordered endpoint pair

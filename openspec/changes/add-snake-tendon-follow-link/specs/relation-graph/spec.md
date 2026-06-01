## ADDED Requirements

### Requirement: SnakeLink Edge Fact
Relation Graph SHALL support `SnakeTendonEdgeTag` or an equivalent approved edge tag as an undirected SnakeLink relation. For movement semantics, `GraphEdge.A` and `GraphEdge.B` SHALL be treated as unordered endpoints. The edge MUST NOT store leader previous cell, follower target cell, current movement scope, solver state, blocker, winner, correction vector, request id, or presentation state.

#### Scenario: Graph lifecycle materializes undirected SnakeLink edge
- **GIVEN** a valid `GraphCreateRequest` carries `SnakeTendonEdgeTag`
- **AND** the request endpoints are A and B
- **WHEN** Graph lifecycle creates the graph edge
- **THEN** the resulting edge connects A and B
- **AND** the edge has `SnakeTendonEdgeTag`
- **AND** movement consumers treat A and B as unordered endpoints

#### Scenario: SnakeLink edge stores no solver state
- **WHEN** a SnakeLink graph edge is inspected
- **THEN** it does not store movement direction, leader, follower, previous cell, target cell, connected component, distance validation result, request id, or presentation state

### Requirement: SnakeLink Edge Lifecycle Authority
Relation Graph SHALL remain the authority for creating and destroying SnakeLink edge facts. Movement systems, Runtime World Editor UI code, and Presentation systems MUST NOT directly create, delete, retag, or mutate `GraphEdge` or `SnakeTendonEdgeTag`.

#### Scenario: External entry creates through graph lifecycle
- **WHEN** an external entry wants to create a SnakeLink connection
- **THEN** it submits an approved graph create request
- **AND** Graph lifecycle writes the final `GraphEdge + SnakeTendonEdgeTag`

#### Scenario: External entry deletes through graph lifecycle
- **GIVEN** an existing `GraphEdge + SnakeTendonEdgeTag`
- **WHEN** an external entry wants to delete the connection
- **THEN** it submits an approved graph destroy request
- **AND** Graph lifecycle removes the edge authority facts

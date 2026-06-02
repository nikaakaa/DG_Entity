## ADDED Requirements

### Requirement: Forced Adjacency Constraint Edge Fact
Relation Graph SHALL support `ForcedAdjacencyConstraintEdgeTag` or an equivalent approved edge tag as an undirected relation whose movement invariant is Manhattan distance = 1 when touched by current tick movement. For movement semantics, `GraphEdge.A` and `GraphEdge.B` SHALL be treated as unordered endpoints. The edge MUST NOT store leader, follower, previous cell, target cell, current movement scope, solver state, blocker, winner, correction vector, request id, or presentation state.

#### Scenario: Graph lifecycle materializes forced adjacency edge
- **GIVEN** a valid `GraphCreateRequest` carries `ForcedAdjacencyConstraintEdgeTag`
- **AND** the request endpoints are A and B
- **WHEN** Graph lifecycle creates the graph edge
- **THEN** the resulting edge connects A and B
- **AND** the edge has `ForcedAdjacencyConstraintEdgeTag`
- **AND** movement consumers treat A and B as unordered endpoints

#### Scenario: Forced adjacency edge stores no solver state
- **WHEN** a forced adjacency graph edge is inspected
- **THEN** it does not store movement direction, leader, follower, previous cell, target cell, connected component, distance validation result, request id, or presentation state

### Requirement: Forced Adjacency Edge Lifecycle Authority
Relation Graph SHALL remain the authority for creating and destroying forced adjacency edge facts. Movement systems, Runtime World Editor UI code, and Presentation systems MUST NOT directly create, delete, retag, or mutate `GraphEdge` or `ForcedAdjacencyConstraintEdgeTag`.

#### Scenario: External entry creates through graph lifecycle
- **WHEN** an external entry wants to create a forced adjacency connection
- **THEN** it submits an approved graph create request
- **AND** Graph lifecycle writes the final `GraphEdge + ForcedAdjacencyConstraintEdgeTag`

#### Scenario: External entry deletes through graph lifecycle
- **GIVEN** an existing `GraphEdge + ForcedAdjacencyConstraintEdgeTag`
- **WHEN** an external entry wants to delete the connection
- **THEN** it submits an approved graph destroy request
- **AND** Graph lifecycle removes the edge authority facts

### Requirement: Snake Edge Tag Retired As Formal Constraint Name
After this change, SnakeTendon / SnakeLink edge naming SHALL NOT remain the formal name for the fixed one-cell adjacency constraint. Any old snake-named edge tag or layout data MAY be read only by explicit migration compatibility code, and MUST NOT create a second formal movement solver or relation authority path.

#### Scenario: New formal path uses forced adjacency naming
- **WHEN** relation graph edge semantic tags are inspected after implementation
- **THEN** the formal one-cell adjacency constraint uses `ForcedAdjacencyConstraintEdgeTag` or an equivalent forced adjacency name
- **AND** new tests and docs do not describe the edge as snake, tendon, leader, or follower

#### Scenario: Old snake data is migration-only
- **GIVEN** compatibility code reads old snake-named layout or tag data
- **WHEN** it creates new runtime relation requests
- **THEN** the resulting formal edge request carries forced adjacency semantics
- **AND** no separate SnakeTendon authority path remains

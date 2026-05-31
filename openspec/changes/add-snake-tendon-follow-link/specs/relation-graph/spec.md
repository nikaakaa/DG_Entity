## ADDED Requirements

### Requirement: Snake Tendon Edge Fact
Relation Graph SHALL support `SnakeTendonEdgeTag` or an equivalent approved edge tag as a directed follow relationship. For `GraphEdge + SnakeTendonEdgeTag`, `EndpointA` SHALL be the leader and `EndpointB` SHALL be the follower.

#### Scenario: Graph lifecycle materializes directed snake tendon edge
- **GIVEN** a valid `GraphCreateRequest` carries `SnakeTendonEdgeTag`
- **AND** the request endpoints are leader A and follower B
- **WHEN** Graph lifecycle creates the graph edge
- **THEN** the resulting edge has `GraphEdge.EndpointA = A`
- **AND** `GraphEdge.EndpointB = B`
- **AND** the edge has `SnakeTendonEdgeTag`

#### Scenario: Snake tendon edge stores no solver state
- **WHEN** a snake tendon graph edge is inspected
- **THEN** it does not store leader previous cell, follower target cell, current distance, blocker, winner, correction vector, unresolved status, request id, or presentation state

### Requirement: Snake Tendon Edge Lifecycle Authority
Relation Graph SHALL remain the authority for creating and destroying snake tendon edge facts. Movement systems, Runtime World Editor UI code, and Presentation systems MUST NOT directly create, delete, retag, or mutate `GraphEdge` or `SnakeTendonEdgeTag`.

#### Scenario: External entry creates through graph lifecycle
- **WHEN** an external entry wants to create a snake tendon connection
- **THEN** it submits an approved graph create request
- **AND** Graph lifecycle writes the final `GraphEdge + SnakeTendonEdgeTag`

#### Scenario: External entry deletes through graph lifecycle
- **GIVEN** an existing `GraphEdge + SnakeTendonEdgeTag`
- **WHEN** an external entry wants to delete the connection
- **THEN** it submits an approved graph destroy request
- **AND** Graph lifecycle removes the edge authority facts

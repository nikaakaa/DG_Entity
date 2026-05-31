## ADDED Requirements

### Requirement: Snake Tendon Relation Protocol Entry
Relation Protocol SHALL provide an approved way to submit snake tendon graph create and destroy requests. The protocol entry SHALL preserve direction by treating the create source as leader and target as follower.

#### Scenario: Create snake tendon request
- **GIVEN** external code requests a snake tendon link from leader A to follower B
- **WHEN** it uses `RelationCrud.CreateEdge(A, B).WithEdgeTag<SnakeTendonEdgeTag>()` or an equivalent approved helper
- **THEN** a `GraphCreateRequest` is created
- **AND** the request carries `SnakeTendonEdgeTag`
- **AND** no `GraphEdge` is written directly by the caller

#### Scenario: Delete snake tendon request
- **GIVEN** an existing edge has `GraphEdge + SnakeTendonEdgeTag`
- **WHEN** external code deletes the link through the approved Relation Protocol path
- **THEN** a `GraphDestroyRequest` is created
- **AND** the caller does not directly destroy the edge entity

### Requirement: Snake Tendon Single Outgoing V1
The approved snake tendon debug entry SHALL enforce at most one outgoing `SnakeTendonEdgeTag` per leader in v1. Multiple outgoing followers require a separate approved change.

#### Scenario: Existing outgoing edge blocks duplicate create
- **GIVEN** leader A already has an outgoing `SnakeTendonEdgeTag` edge to B
- **WHEN** the Runtime World Editor snake tendon entry tries to create A->C
- **THEN** it does not submit a second create request
- **AND** it reports that the existing outgoing link must be deleted first

#### Scenario: Existing same edge skips duplicate create
- **GIVEN** leader A already has an outgoing `SnakeTendonEdgeTag` edge to B
- **WHEN** the Runtime World Editor snake tendon entry tries to create A->B again
- **THEN** it does not submit a duplicate create request

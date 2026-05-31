## ADDED Requirements

### Requirement: Rope Edge Definition Reference
Relation Graph SHALL allow an approved rope edge metadata component or equivalent edge fact to reference a static RopeDefinition for edges tagged with `RopeEdgeTag`. This metadata SHALL be written only by Graph lifecycle from approved Relation Protocol requests and SHALL NOT store runtime solver state.

#### Scenario: Graph lifecycle writes rope definition reference
- **GIVEN** a valid `GraphCreateRequest` carries `RopeEdgeTag` and an approved RopeDefinition reference
- **WHEN** Graph lifecycle creates the graph edge
- **THEN** the resulting `GraphEdge` has `RopeEdgeTag`
- **AND** the edge records the RopeDefinition reference
- **AND** Graph lifecycle remains the writer of the edge authority facts

#### Scenario: Rope edge metadata excludes solver state
- **WHEN** a rope edge definition reference is inspected
- **THEN** it contains only a static definition id or approved static metadata reference
- **AND** it does not contain current endpoint distance, blocker, winner, correction vector, unresolved status, request id, or presentation state

#### Scenario: Missing rope definition reference keeps edge valid
- **GIVEN** a `GraphEdge` has `RopeEdgeTag` but no rope definition reference
- **WHEN** consumers read the edge
- **THEN** the edge remains a valid rope connection fact
- **AND** consumers use the approved default RopeDefinition when they need rope configuration

### Requirement: Rope Edge Lifecycle Authority
Relation Graph SHALL remain the authority for creating, retagging, and destroying rope edge facts. RopeConstraint, GE, Runtime World Editor UI code, and Presentation systems MUST NOT directly create, delete, retag, or mutate `GraphEdge`, `RopeEdgeTag`, or approved rope edge metadata.

#### Scenario: Rope edge create uses graph lifecycle
- **WHEN** an external entry wants to create a rope connection
- **THEN** it submits an approved graph create request
- **AND** Graph lifecycle writes the final `GraphEdge` and `RopeEdgeTag`

#### Scenario: Rope edge delete uses graph lifecycle
- **GIVEN** an existing rope edge
- **WHEN** an external entry wants to delete the rope connection
- **THEN** it submits an approved graph destroy request
- **AND** Graph lifecycle removes the edge authority facts

#### Scenario: Solver does not mutate rope edge facts
- **WHEN** RopeConstraint detects blocked, unresolved, overstretched, or budget-exceeded rope state
- **THEN** it does not destroy, retag, or mutate the rope edge
- **AND** any future breakage behavior requires a separate approved change

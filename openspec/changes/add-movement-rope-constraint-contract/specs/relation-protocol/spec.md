## ADDED Requirements

### Requirement: Relation Protocol Rope Edge Commands
Relation Protocol SHALL provide the approved external write surface for creating and deleting rope edge requests. External code MAY request `RopeEdgeTag` and an approved RopeDefinition reference, but MUST NOT directly write `GraphEdge`, `RopeEdgeTag`, or rope edge metadata.

#### Scenario: Create rope edge command creates request only
- **WHEN** external code submits `CreateEdge(A, B).WithEdgeTag<RopeEdgeTag>()` with an optional RopeDefinition reference
- **THEN** a `GraphCreateRequest` is created for A and B
- **AND** the request carries `RopeEdgeTag` and the approved RopeDefinition reference when provided
- **AND** `GraphEdge` is not written by the protocol command
- **AND** Graph lifecycle remains responsible for writing Graph facts during an authorized tick

#### Scenario: Delete rope edge command creates request only
- **GIVEN** an existing rope edge E
- **WHEN** external code submits a Relation Protocol destroy command for E
- **THEN** a `GraphDestroyRequest` is created for E
- **AND** the protocol command does not directly destroy E
- **AND** Graph lifecycle remains responsible for removing Graph facts during an authorized tick

#### Scenario: Protocol does not enforce Ropeable
- **GIVEN** A or B does not currently have `OwnedGameplayTag(Ropeable)`
- **WHEN** external code submits a rope edge create command for A and B
- **THEN** Relation Protocol may still create the graph request if endpoints are otherwise valid
- **AND** Ropeable capability is enforced later by RopeConstraint, not by Graph authority

#### Scenario: Protocol metadata excludes runtime solver values
- **WHEN** a rope edge create or retag command carries RopeDefinition data
- **THEN** it carries only an approved static RopeDefinition id or metadata reference
- **AND** it does not carry current distance, blocker, winner, correction vector, unresolved state, or presentation state

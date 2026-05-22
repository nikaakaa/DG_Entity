## ADDED Requirements

### Requirement: Relation Endpoint Incident Index
The system SHALL maintain a derived incident-edge buffer on relation endpoints so graph consumers can find adjacent relation edges without scanning all relation edge entities.

#### Scenario: Edge indexed on both endpoints
- **GIVEN** an active relation edge connects entity A and entity B
- **WHEN** the incident index is rebuilt
- **THEN** A's incident buffer contains the edge
- **AND** B's incident buffer contains the edge

#### Scenario: Incident index is rebuildable
- **GIVEN** stale incident buffers exist on endpoints
- **WHEN** the incident index is rebuilt
- **THEN** the old buffer contents are replaced by entries derived from the current valid relation edges

### Requirement: Available Graph Excludes Pending Destroy Relations
The incident index SHALL only include relation edges and endpoints that are currently available for graph use.

#### Scenario: Pending destroy edge is excluded
- **GIVEN** a relation edge has `PendingDestroy`
- **WHEN** the incident index is rebuilt
- **THEN** neither endpoint's incident buffer contains that edge

#### Scenario: Pending destroy endpoint is excluded
- **GIVEN** a relation edge connects entity A and entity B
- **AND** entity A has `PendingDestroy`
- **WHEN** the incident index is rebuilt
- **THEN** A does not receive an incident buffer entry for that edge
- **AND** B does not receive an incident buffer entry for that edge

### Requirement: Relation Edge Endpoint Validity
The relation lifecycle SHALL reject relation create requests whose endpoints cannot form a valid graph edge.

#### Scenario: Self edge is rejected
- **GIVEN** a relation create request has the same entity for A and B
- **WHEN** the relation lifecycle system processes the request
- **THEN** no relation edge is created
- **AND** the request is consumed

### Requirement: Ordered Endpoints Are Metadata
Relation edge endpoint ordering SHALL be represented as metadata and SHALL NOT by itself decide traversal direction.

#### Scenario: Ordered edge remains indexable from both endpoints
- **GIVEN** a relation edge has `OrderedEndpoints`
- **WHEN** the incident index is rebuilt
- **THEN** both endpoint entities receive an incident entry for the edge
- **AND** no traversal direction is resolved by the index system

### Requirement: Incident Index Rebuild Phase
The incident index rebuild system SHALL run only during tick pipeline phases that can change relation availability.

#### Scenario: Active gameplay rebuilds index
- **GIVEN** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the incident index rebuild system updates
- **THEN** it rebuilds incident buffers from valid relation edges

#### Scenario: Cleanup rebuilds index
- **GIVEN** a tick pipeline event contains `Cleanup`
- **WHEN** the incident index rebuild system updates
- **THEN** it rebuilds incident buffers from valid relation edges

#### Scenario: unrelated phase does not rebuild index
- **GIVEN** a tick pipeline event does not contain `ActiveGameplay` or `Cleanup`
- **WHEN** the incident index rebuild system updates
- **THEN** existing incident buffers are left unchanged

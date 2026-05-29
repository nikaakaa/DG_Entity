## MODIFIED Requirements

### Requirement: Incident Index Rebuild Phase
The incident index rebuild system SHALL rebuild `GraphIncidentEdge` only during tick pipeline phases that can change relation availability and only after the incident index has been marked dirty. Stable ActiveGameplay and empty Cleanup pipelines SHALL leave the existing incident index snapshot unchanged.

#### Scenario: Active gameplay rebuilds dirty index
- **GIVEN** a tick pipeline event contains `ActiveGameplay`
- **AND** the graph incident index is dirty
- **WHEN** the incident index rebuild system updates
- **THEN** it rebuilds incident buffers from valid relation edges
- **AND** it clears the incident index dirty marker

#### Scenario: Active gameplay waits without dirty index
- **GIVEN** a tick pipeline event contains `ActiveGameplay`
- **AND** the graph incident index is not dirty
- **WHEN** the incident index rebuild system updates
- **THEN** existing incident buffers are left unchanged

#### Scenario: Cleanup rebuilds dirty index
- **GIVEN** a tick pipeline event contains `Cleanup`
- **AND** a graph edge or graph endpoint availability change has marked the graph incident index dirty
- **WHEN** the incident index rebuild system updates
- **THEN** it rebuilds incident buffers from currently valid relation edges
- **AND** it clears the incident index dirty marker

#### Scenario: Empty cleanup waits without dirty index
- **GIVEN** a tick pipeline event contains only `Cleanup`
- **AND** no graph edge or graph endpoint availability change has marked the graph incident index dirty
- **WHEN** the incident index rebuild system updates
- **THEN** existing incident buffers are left unchanged

#### Scenario: unrelated phase does not rebuild index
- **GIVEN** a tick pipeline event does not contain `ActiveGameplay` or `Cleanup`
- **WHEN** the incident index rebuild system updates
- **THEN** existing incident buffers are left unchanged

## ADDED Requirements

### Requirement: Graph Incident Index Dirty Sources
The graph module SHALL mark the graph incident index dirty only when graph endpoint incidence or graph availability can change. Dirty marking SHALL remain a graph-derived-index concern and SHALL NOT write Body, Grid, Behavior, Tree, or Presentation facts.

#### Scenario: Graph create marks incident index dirty
- **GIVEN** a valid `GraphCreateRequest` is processed during `ActiveGameplay`
- **WHEN** `GraphLifecycleSystem` creates a `GraphEdge`
- **THEN** the graph incident index is marked dirty
- **AND** Graph lifecycle remains the writer of the authoritative `GraphEdge`

#### Scenario: Graph destroy marks incident index dirty
- **GIVEN** a valid `GraphDestroyRequest` targets an available graph edge
- **WHEN** `GraphLifecycleSystem` creates the approved destroy request for that edge
- **THEN** the graph incident index is marked dirty
- **AND** actual destruction still goes through `EntityLifecycle` and `DeferredDestroySystem`

#### Scenario: Retag does not mark incident index dirty
- **GIVEN** a valid `GraphRetagRequest` changes edge semantic tags without changing endpoints
- **WHEN** `GraphLifecycleSystem` applies the new edge tag set
- **THEN** the graph incident index is not marked dirty solely because of the retag
- **AND** graph consumers still read current edge semantic tags from the edge entity

#### Scenario: Graph edge availability marks incident index dirty during cleanup
- **GIVEN** `DeferredDestroySystem` creates an entity destroying event for an entity with `GraphEdge`
- **WHEN** graph incident dirty source systems update during `Cleanup`
- **THEN** the graph incident index is marked dirty

#### Scenario: Endpoint availability marks incident index dirty during cleanup
- **GIVEN** `DeferredDestroySystem` creates an entity destroying event for an endpoint that can have incident graph edges
- **WHEN** graph incident dirty source systems update during `Cleanup`
- **THEN** the graph incident index is marked dirty

#### Scenario: Dirty source does not write authority facts
- **GIVEN** graph incident dirty source systems inspect graph requests or destroy events
- **WHEN** they decide the incident index is dirty
- **THEN** they write only the graph incident index dirty marker
- **AND** they do not write `GraphEdge`, edge semantic tags, `BodyDirtyTag<TScope>`, `GridPosition`, Behavior facts, or Presentation facts

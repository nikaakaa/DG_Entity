# relation-graph Specification

## Purpose
Relation Graph 记录 Relation 域下的权威边事实和 endpoint incident index。Graph 只维护 `GraphEdge`、edge tag、Graph lifecycle request 与 `GraphIncidentEdge` 派生索引，不负责 Body scope、Tree ownership、Resolver 或表现层语义。

## Requirements
### Requirement: Relation Endpoint Incident Index
The graph module SHALL maintain a derived incident-edge buffer on graph endpoints so graph consumers can find adjacent graph edges without scanning all graph edge entities.

#### Scenario: Edge indexed on both endpoints
- **GIVEN** an active `GraphEdge` connects entity A and entity B
- **WHEN** the graph incident index is rebuilt
- **THEN** A's `GraphIncidentEdge` buffer contains the edge
- **AND** B's `GraphIncidentEdge` buffer contains the edge

#### Scenario: Incident index is rebuildable
- **GIVEN** stale `GraphIncidentEdge` buffers exist on endpoints
- **WHEN** the graph incident index is rebuilt
- **THEN** the old buffer contents are replaced by entries derived from the current valid graph edges

### Requirement: Available Graph Excludes Pending Destroy Relations
The graph incident index SHALL only include graph edges and endpoints that are currently available for graph use.

#### Scenario: Pending destroy edge is excluded
- **GIVEN** a `GraphEdge` has `PendingDestroy`
- **WHEN** the graph incident index is rebuilt
- **THEN** neither endpoint's `GraphIncidentEdge` buffer contains that edge

#### Scenario: Pending destroy endpoint is excluded
- **GIVEN** a `GraphEdge` connects entity A and entity B
- **AND** entity A has `PendingDestroy`
- **WHEN** the graph incident index is rebuilt
- **THEN** A does not receive an incident buffer entry for that edge
- **AND** B does not receive an incident buffer entry for that edge

### Requirement: Relation Edge Endpoint Validity
The graph lifecycle SHALL reject graph create requests whose endpoints cannot form a valid graph edge.

#### Scenario: Self edge is rejected
- **GIVEN** a `GraphCreateRequest` has the same entity for A and B
- **WHEN** the graph lifecycle system processes the request
- **THEN** no `GraphEdge` is created
- **AND** the request is consumed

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

### Requirement: Relation Edge Business Tags
Graph edges SHALL carry business semantics as ECS tag or data components on the edge entity instead of enum or bitmask identifiers.

#### Scenario: Edge carries multiple edge tags
- **GIVEN** a graph edge has multiple edge semantic components
- **WHEN** graph consumers inspect the edge entity
- **THEN** all edge semantic components are available on the same graph edge

### Requirement: Relation Edge Retagging
The graph lifecycle SHALL support changing the business edge tags of an existing graph edge without changing its endpoints.

#### Scenario: Retag updates edge tags
- **GIVEN** a `GraphEdge` exists with initial edge tags
- **WHEN** a `GraphRetagRequest` targets that edge with a new desired tag set
- **THEN** the edge keeps the same endpoints
- **AND** the edge stores the new edge tags
- **AND** the retag request is consumed

#### Scenario: Missing retag target is consumed
- **GIVEN** a `GraphRetagRequest` targets a missing edge
- **WHEN** the graph lifecycle system processes the request
- **THEN** no `GraphEdge` is created
- **AND** the retag request is consumed

### Requirement: Graph Module Boundary
The relation graph module SHALL own only authoritative graph edge facts, graph edge lifecycle requests, graph edge business tags, and the graph incident index.

#### Scenario: Graph does not own body or tree facts
- **GIVEN** graph module source files are inspected
- **WHEN** long-lived graph components and systems are identified
- **THEN** the graph module owns graph edge facts and incident index state
- **AND** the graph module does not own Body lifecycle components
- **AND** the graph module does not own Tree parent-child components

#### Scenario: Graph does not own derived cache rebuilds
- **GIVEN** graph module source files are inspected
- **WHEN** graph systems are identified
- **THEN** graph systems do not materialize Body caches
- **AND** graph systems do not materialize Tree subtree caches
- **AND** graph systems do not materialize legacy relation group caches

### Requirement: Graph API Naming
The graph module SHALL expose graph facts, requests, edge tags, and systems using Graph or Edge names rather than the broader Relation naming.

#### Scenario: Graph facts use Graph names
- **WHEN** graph fact components are inspected
- **THEN** graph edges are represented by `GraphEdge`
- **AND** endpoint incident buffers use `GraphIncidentEdge`

#### Scenario: Graph lifecycle requests use Graph names
- **WHEN** graph lifecycle request components are inspected
- **THEN** graph creation uses `GraphCreateRequest`
- **AND** graph retagging uses `GraphRetagRequest`
- **AND** graph destruction uses `GraphDestroyRequest`

#### Scenario: Edge semantics use Edge tag names
- **WHEN** business tags on graph edge entities are inspected
- **THEN** hard connections use `HardEdgeTag`
- **AND** health semantics use `HealthEdgeTag`
- **AND** rope connections use `RopeEdgeTag`
- **AND** circuit connections use `CircuitEdgeTag`
- **AND** contact connections use `ContactEdgeTag`

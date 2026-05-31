## ADDED Requirements
### Requirement: Incident Index Consumer Boundary
The graph incident index SHALL remain a derived read index over authoritative `GraphEdge` facts. Relation Body and other consumers MAY read `GraphIncidentEdge` to avoid scanning all graph edges, but they MUST validate current edge facts, edge semantic tags, endpoint availability, and their own domain-specific scope rules before deriving their own facts.

#### Scenario: Body reads incident index without making Graph own Body
- **GIVEN** an endpoint has a `GraphIncidentEdge` entry for an available `GraphEdge`
- **WHEN** Relation Body reads that entry while reconciling a scoped Body
- **THEN** Relation Body verifies the current edge semantic tag required by its scope
- **AND** Graph does not write `BodyDirtyTag<TScope>`, `BodyMember`, or `BodyMemberOwner<TScope>` as part of incident index ownership

#### Scenario: Consumer ignores stale incident entry
- **GIVEN** an endpoint has a stale `GraphIncidentEdge` entry that points to a missing, pending destroy, or malformed edge
- **WHEN** a consumer reads the incident buffer
- **THEN** the consumer ignores that entry after validating current graph availability
- **AND** the authoritative graph facts are not changed by the consumer

## MODIFIED Requirements

### Requirement: Graph Module Boundary
The relation graph module SHALL own only authoritative graph edge facts, graph edge lifecycle requests, graph edge business tags, and the graph incident index. Graph lifecycle systems SHALL NOT own scoped Body dirty semantics; scoped Body modules may read graph lifecycle requests and graph availability events to decide whether a Body scope must be marked dirty.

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

#### Scenario: Graph lifecycle does not write scoped Body dirty
- **GIVEN** `GraphLifecycleSystem` processes create, retag, or destroy requests
- **WHEN** graph facts are written or graph destroy requests are enqueued
- **THEN** Graph lifecycle does not write `BodyDirtyTag<TScope>`
- **AND** any scoped Body dirty marking caused by graph input changes is owned by Relation Body systems

#### Scenario: Body graph dirty bridge reads graph requests without owning graph facts
- **GIVEN** a Relation Body dirty bridge reads `GraphCreateRequest`, `GraphRetagRequest`, or `GraphDestroyRequest`
- **WHEN** it marks a matching Body scope dirty
- **THEN** it does not write `GraphEdge`
- **AND** it does not change edge semantic tags
- **AND** Graph lifecycle remains the only writer of authoritative graph edge facts

#### Scenario: Cleanup availability changes remain outside Graph authority
- **GIVEN** `DeferredDestroySystem` creates `EntityDestroyingEvent` for a graph edge or endpoint
- **WHEN** Relation Body marks an affected scope dirty during Cleanup
- **THEN** the dirty marker is owned by Relation Body systems
- **AND** Graph lifecycle still does not write `BodyDirtyTag<TScope>`

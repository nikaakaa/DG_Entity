## MODIFIED Requirements

### Requirement: Grid Spatial Index Is A Derived Tick Snapshot

Grid Spatial Index SHALL be a rebuildable derived view of current Grid facts and SHALL remain read-only for resolver and motion consumers during a tick snapshot. Grid Spatial Index rebuild SHALL separate ECS fact collection, Burst-friendly job-ready input records, index building, and snapshot publication so the build computation can be tested without direct `EntityManager` access. Grid Spatial Index rebuild SHALL run only when its query input set has changed or when an approved dirty marker exists.

#### Scenario: Rebuild reflects changed GridPosition after dirty rebuild
- **GIVEN** an available queryable entity is indexed at cell A
- **WHEN** its `GridPosition` is changed to cell B
- **AND** the GridSpatialIndex dirty gate observes the changed input
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** querying cell B returns the entity
- **AND** querying cell A no longer returns the entity from the current snapshot

#### Scenario: Stable authorized tick preserves existing snapshot
- **GIVEN** GridSpatialIndex has already published a snapshot
- **AND** no grid query input has changed
- **AND** no GridSpatialIndex dirty marker exists
- **WHEN** GridSpatialIndex build system updates during an authorized tick phase
- **THEN** it leaves the existing snapshot unchanged
- **AND** it does not increment `GridSpatialIndexState.Version`

#### Scenario: Spatial index does not write GridPosition
- **GIVEN** GridSpatialIndex is rebuilt
- **WHEN** Grid components are inspected before and after the rebuild
- **THEN** no entity's `GridPosition` value is changed by GridSpatialIndex

#### Scenario: Builder uses job-ready input records
- **GIVEN** GridSpatialIndex collect stage has produced unmanaged build input records from queryable Grid facts
- **WHEN** the builder creates cell occupants, chunk occupants, and cell summaries from those input records
- **THEN** the builder does not read `GridPosition`, `GridPresenceTag`, `GridBlockerTag`, `GridLayer`, or `StableEntityId` through `EntityManager`
- **AND** the published snapshot answers queries with the same semantics as a direct rebuild

#### Scenario: Build computation is Burst-friendly
- **GIVEN** GridSpatialIndex collect stage has produced unmanaged build input records
- **WHEN** the build computation is invoked through the approved Burst-friendly entry
- **THEN** it consumes only unmanaged input records and Native containers
- **AND** it does not access managed systems, `EntityManager`, DynamicBuffer, GameObject, MonoBehaviour, or Presentation state
- **AND** its result matches the existing snapshot semantics for occupants, blockers, summaries, and ordering

## ADDED Requirements

### Requirement: Grid Spatial Index Dirty Sources
Grid Spatial Index SHALL treat changes to queryable grid inputs and entity availability as dirty sources for its derived snapshot. Dirty detection MAY be implemented with an explicit dirty marker, an input fingerprint, or both, but it SHALL NOT make GridSpatialIndex the authority for Grid facts.

#### Scenario: Grid position change dirties spatial snapshot
- **GIVEN** an indexed queryable entity has `GridPosition` cell A
- **WHEN** the entity's `GridPosition` changes to cell B
- **THEN** GridSpatialIndex becomes eligible to rebuild during the next authorized rebuild phase

#### Scenario: Presence change dirties spatial snapshot
- **GIVEN** an entity has `GridPosition` and `StableEntityId`
- **WHEN** `GridPresenceTag` is added or removed
- **THEN** GridSpatialIndex becomes eligible to rebuild during the next authorized rebuild phase

#### Scenario: Blocker change dirties spatial snapshot
- **GIVEN** an indexed queryable entity exists
- **WHEN** `GridBlockerTag` is added or removed
- **THEN** GridSpatialIndex becomes eligible to rebuild during the next authorized rebuild phase
- **AND** blocker summary queries reflect the change after rebuild

#### Scenario: Ordering input change dirties spatial snapshot
- **GIVEN** an indexed queryable entity exists
- **WHEN** `GridLayer` or `StableEntityId` changes
- **THEN** GridSpatialIndex becomes eligible to rebuild during the next authorized rebuild phase
- **AND** same-cell ordering reflects the change after rebuild

#### Scenario: Cleanup availability change dirties spatial snapshot
- **GIVEN** an indexed queryable entity enters `PendingDestroy` during Cleanup
- **WHEN** GridSpatialIndex dirty detection runs
- **THEN** GridSpatialIndex becomes eligible to rebuild
- **AND** the rebuilt snapshot excludes the unavailable entity

### Requirement: Grid Spatial Index Dirty Rebuild Phase
GridSpatialIndexBuildSystem SHALL rebuild only during approved TickPipeline phases and only when the grid spatial snapshot is dirty. Empty Cleanup and stable authorized phases SHALL not perform full spatial index rebuild.

#### Scenario: Active gameplay rebuilds dirty spatial index
- **GIVEN** a tick pipeline event contains `ActiveGameplay`
- **AND** GridSpatialIndex is dirty
- **WHEN** GridSpatialIndexBuildSystem updates
- **THEN** it rebuilds the spatial snapshot
- **AND** it clears or records the dirty state as current

#### Scenario: Commit marks spatial index dirty for the next authorized rebuild
- **GIVEN** a tick pipeline event contains `Commit`
- **AND** successful Commit writes have changed `GridPosition`
- **WHEN** Behavior Commit finishes
- **THEN** GridSpatialIndex is marked dirty
- **AND** the next authorized GridSpatialIndexBuildSystem update rebuilds the spatial snapshot for later readers

#### Scenario: Empty cleanup does not rebuild spatial index
- **GIVEN** a tick pipeline event contains only `Cleanup`
- **AND** no grid query entity availability or query input has changed
- **WHEN** GridSpatialIndexBuildSystem updates
- **THEN** it leaves the existing spatial snapshot unchanged
- **AND** it does not increment `GridSpatialIndexState.Version`

#### Scenario: Unrelated phase does not rebuild spatial index
- **GIVEN** a tick pipeline event does not contain `ActiveGameplay`, `Commit`, or `Cleanup`
- **WHEN** GridSpatialIndexBuildSystem updates
- **THEN** it leaves the existing spatial snapshot unchanged

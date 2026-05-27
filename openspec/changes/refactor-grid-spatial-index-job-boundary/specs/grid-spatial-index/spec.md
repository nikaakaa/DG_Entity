## MODIFIED Requirements
### Requirement: Grid Spatial Index Is A Derived Tick Snapshot

Grid Spatial Index SHALL be a rebuildable derived view of current Grid facts and SHALL remain read-only for resolver and motion consumers during a tick snapshot. Grid Spatial Index rebuild SHALL separate ECS fact collection, job-ready input records, index building, and snapshot publication so the build computation can be tested without direct `EntityManager` access.

#### Scenario: Rebuild reflects changed GridPosition only after rebuild
- **GIVEN** an available queryable entity is indexed at cell A
- **WHEN** its `GridPosition` is changed to cell B without rebuilding GridSpatialIndex
- **THEN** querying cell A still returns the entity from the existing snapshot
- **AND** querying cell B does not return the entity from the existing snapshot
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** querying cell B returns the entity

#### Scenario: Spatial index does not write GridPosition
- **GIVEN** GridSpatialIndex is rebuilt
- **WHEN** Grid components are inspected before and after the rebuild
- **THEN** no entity's `GridPosition` value is changed by GridSpatialIndex

#### Scenario: Builder uses job-ready input records
- **GIVEN** GridSpatialIndex collect stage has produced unmanaged build input records from queryable Grid facts
- **WHEN** the builder creates cell occupants, chunk occupants, and cell summaries from those input records
- **THEN** the builder does not read `GridPosition`, `GridPresenceTag`, `GridBlockerTag`, `GridLayer`, or `StableEntityId` through `EntityManager`
- **AND** the published snapshot answers queries with the same semantics as a direct rebuild

### Requirement: Cell Query Uses Built Index

Grid Spatial Index SHALL answer cell queries from a built index and SHALL NOT scan all grid entities for each queried cell. Rebuild MAY remain full-snapshot based, but it SHALL reuse existing persistent containers when capacity allows and SHALL clear stale data before publishing a new snapshot.

#### Scenario: Cell query returns only local occupants
- **GIVEN** queryable entity A with `StableEntityId` is at cell X
- **AND** queryable entity B with `StableEntityId` is at cell Y
- **AND** X and Y are different cells
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** querying cell X returns A
- **AND** querying cell X does not return B

#### Scenario: Multiple entities can share one cell
- **GIVEN** queryable entities A and B both have `StableEntityId`
- **AND** A and B are both at cell X
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** querying cell X returns both A and B

#### Scenario: Chunk query returns occupants from that chunk
- **GIVEN** chunk size is 32
- **AND** queryable entity A with `StableEntityId` is at cell `(1, 1)`
- **AND** queryable entity B with `StableEntityId` is at cell `(40, 1)`
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** querying chunk `(0, 0)` returns A
- **AND** querying chunk `(0, 0)` does not return B

#### Scenario: Empty rebuild clears stale snapshot data
- **GIVEN** GridSpatialIndex previously indexed queryable entities
- **WHEN** a later authorized rebuild has no valid build input records
- **THEN** querying previously occupied cells returns no records
- **AND** `GridSpatialIndexState.OccupantCount` is 0
- **AND** `GridSpatialIndexState.CellCount` is 0

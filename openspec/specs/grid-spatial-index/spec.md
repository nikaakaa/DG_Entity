# grid-spatial-index Specification

## Purpose
TBD - created by archiving change add-grid-spatial-index. Update Purpose after archive.
## Requirements
### Requirement: Grid Facts Are Authoritative Space Inputs

Grid Spatial Index SHALL treat `GridPosition` on queryable entities as the authoritative dynamic entity cell fact and SHALL NOT use cell occupant containers as an authoritative source of entity location.

#### Scenario: Queryable entity is indexed by GridPosition
- **GIVEN** an available entity has `GridPosition`, `GridPresenceTag`, and `StableEntityId`
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** querying that entity's cell returns the entity
- **AND** the index does not require a cell entity to store that occupant as authority

#### Scenario: Non-queryable entity is excluded
- **GIVEN** an available entity has `GridPosition` and `StableEntityId`
- **AND** it does not have `GridPresenceTag`
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** querying that cell does not return the entity

#### Scenario: Queryable entity without stable id is excluded
- **GIVEN** an available entity has `GridPosition` and `GridPresenceTag`
- **AND** it does not have `StableEntityId`
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** querying that cell does not return the entity

### Requirement: Grid Spatial Index Is A Derived Tick Snapshot

Grid Spatial Index SHALL be a rebuildable derived view of current Grid facts and SHALL remain read-only for resolver and motion consumers during a tick snapshot. Grid Spatial Index rebuild SHALL separate ECS fact collection, Burst-friendly job-ready input records, index building, and snapshot publication so the build computation can be tested without direct `EntityManager` access.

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

#### Scenario: Build computation is Burst-friendly
- **GIVEN** GridSpatialIndex collect stage has produced unmanaged build input records
- **WHEN** the build computation is invoked through the approved Burst-friendly entry
- **THEN** it consumes only unmanaged input records and Native containers
- **AND** it does not access managed systems, `EntityManager`, DynamicBuffer, GameObject, MonoBehaviour, or Presentation state
- **AND** its result matches the existing snapshot semantics for occupants, blockers, summaries, and ordering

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

### Requirement: Blocker Query Is Derived From Queryable Blockers

Grid Spatial Index SHALL treat an entity as a cell blocker only when that entity has `GridPosition`, `GridPresenceTag`, and `GridBlockerTag`.

#### Scenario: Queryable blocker is returned as blocker
- **GIVEN** an available entity has `GridPosition`, `GridPresenceTag`, `GridBlockerTag`, and `StableEntityId`
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** blocker query for that cell returns the entity
- **AND** `HasAnyBlocker` for that cell is true

#### Scenario: Blocker without presence is ignored
- **GIVEN** an available entity has `GridPosition`, `GridBlockerTag`, and `StableEntityId`
- **AND** it does not have `GridPresenceTag`
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** blocker query for that cell does not return the entity

#### Scenario: Queryable non-blocker remains visible
- **GIVEN** an available entity has `GridPosition`, `GridPresenceTag`, and `StableEntityId`
- **AND** it does not have `GridBlockerTag`
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** occupant query for that cell returns the entity
- **AND** blocker query for that cell does not return the entity

### Requirement: Cell Summary Supports Constant-Time Blocker Checks

Grid Spatial Index SHALL maintain per-cell summary data so `HasAnyBlocker(cell)` is answered from blocker count summary data rather than by enumerating cell occupants.

#### Scenario: Empty cell summary reports no blocker
- **GIVEN** no queryable blockers exist at cell X
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** `HasAnyBlocker(X)` is false

#### Scenario: Blocker count reports blocker without occupant enumeration
- **GIVEN** an available entity has `GridPosition`, `GridPresenceTag`, `GridBlockerTag`, and `StableEntityId`
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** the summary for that cell has blocker count 1
- **AND** `HasAnyBlocker` for that cell is true from the summary

#### Scenario: Non-blocker increments occupant count only
- **GIVEN** an available entity has `GridPosition`, `GridPresenceTag`, and `StableEntityId`
- **AND** it does not have `GridBlockerTag`
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** the summary for that cell has occupant count 1
- **AND** the summary for that cell has blocker count 0

### Requirement: Spatial Index Excludes Unavailable Entities

Grid Spatial Index SHALL use EntityLifecycle availability rules when building occupant and blocker records.

#### Scenario: Pending destroy queryable entity is excluded
- **GIVEN** an entity has `GridPosition`, `GridPresenceTag`, and `StableEntityId`
- **AND** the entity has `PendingDestroy`
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** querying that cell does not return the entity

#### Scenario: Pending destroy blocker is excluded
- **GIVEN** an entity has `GridPosition`, `GridPresenceTag`, `GridBlockerTag`, and `StableEntityId`
- **AND** the entity has `PendingDestroy`
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** blocker query for that cell does not return the entity
- **AND** `HasAnyBlocker` for that cell is false if no other blockers exist

### Requirement: Same Cell Ordering Is Deterministic

Grid Spatial Index SHALL provide deterministic same-cell ordering by `GridLayer` first and `StableEntityId` second.

#### Scenario: Lower GridLayer sorts first
- **GIVEN** queryable entity A at cell X has `GridLayer` 2
- **AND** queryable entity B at cell X has `GridLayer` 1
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** querying cell X returns B before A

#### Scenario: StableEntityId breaks layer ties
- **GIVEN** queryable entity A at cell X has `GridLayer` 1 and `StableEntityId` 20
- **AND** queryable entity B at cell X has `GridLayer` 1 and `StableEntityId` 10
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** querying cell X returns B before A

#### Scenario: Missing GridLayer uses zero
- **GIVEN** queryable entity A at cell X has no `GridLayer` and has `StableEntityId` 20
- **AND** queryable entity B at cell X has `GridLayer` 1 and `StableEntityId` 10
- **WHEN** GridSpatialIndex is rebuilt
- **THEN** querying cell X returns A before B

### Requirement: Chunk Key Supports Negative Coordinates

Grid Spatial Index SHALL provide world cell to chunk/local-cell conversion using floor division semantics so negative coordinates map to stable chunk and local cell keys.

#### Scenario: Positive cell maps to positive chunk
- **GIVEN** chunk size is 32
- **WHEN** world cell `(33, 2)` is converted
- **THEN** chunk coordinate is `(1, 0)`
- **AND** local cell is `(1, 2)`

#### Scenario: Negative cell uses floor division
- **GIVEN** chunk size is 32
- **WHEN** world cell `(-1, -33)` is converted
- **THEN** chunk coordinate is `(-1, -2)`
- **AND** local cell is `(31, 31)`

### Requirement: Grid Spatial Index Respects Existing Boundaries

Grid Spatial Index SHALL NOT implement motion resolve, terrain chunk authority, commit, presentation, or a new event dispatch path. Burst-friendly rebuild changes SHALL NOT make GridSpatialIndex an authority writer or motion solver.

#### Scenario: Index build does not commit movement
- **GIVEN** GridSpatialIndex is rebuilt
- **WHEN** the rebuild completes
- **THEN** no move, push, rebound, plan arbitration, or commit result is produced
- **AND** no `BehaviorResult` is created by GridSpatialIndex

#### Scenario: Terrain chunk is not implemented by this capability
- **WHEN** GridSpatialIndex capability is implemented
- **THEN** it does not require `GridTerrainCell`
- **AND** it does not require cell entities as terrain or occupant authority

#### Scenario: Burst-friendly rebuild does not create a new pipeline
- **WHEN** GridSpatialIndex build computation is made Burst-friendly
- **THEN** it still runs only inside the approved TickPipeline-authorized GridSpatialIndex rebuild path
- **AND** it does not introduce a private scheduler, EventBus, Motion layer, or alternate Commit path


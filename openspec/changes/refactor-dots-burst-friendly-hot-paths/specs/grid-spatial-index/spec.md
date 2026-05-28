## MODIFIED Requirements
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

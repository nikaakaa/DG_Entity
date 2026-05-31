## ADDED Requirements

### Requirement: Grid Spatial Index Build Uses Scheduled Burst Job

Grid Spatial Index rebuild SHALL execute its build computation through an approved scheduled Burst job when a rebuild is required. The system MAY complete the job in the same update, but it SHALL preserve the existing dirty / fingerprint gate, persistent container reuse, snapshot ordering, and read-only derived view semantics.

#### Scenario: Rebuild schedules Burst job after dirty or fingerprint change
- **GIVEN** GridSpatialIndex collect stage has produced unmanaged build inputs
- **AND** the dirty marker exists or the input fingerprint changed
- **WHEN** the rebuild system updates during an authorized tick
- **THEN** it schedules and completes the Burst build job
- **AND** the published cell occupants, chunk occupants, cell summaries, version, and counts match the approved builder semantics

#### Scenario: Unchanged input skips scheduled rebuild
- **GIVEN** no dirty marker exists
- **AND** the collected input fingerprint matches the current fingerprint
- **WHEN** the rebuild system updates
- **THEN** it does not schedule the build job
- **AND** the current snapshot remains available to consumers

#### Scenario: Scheduled build does not become motion authority
- **WHEN** GridSpatialIndex build computation executes through a scheduled Burst job
- **THEN** it does not write `GridPosition`, movement outcomes, behavior plans, Relation facts, Presentation state, or terrain chunk authority
- **AND** it remains a read-only derived query view after publication

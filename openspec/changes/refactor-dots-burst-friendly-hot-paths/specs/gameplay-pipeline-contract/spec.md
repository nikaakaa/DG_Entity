## ADDED Requirements
### Requirement: DOTS Burst-friendly Refactors Preserve Gameplay Pipeline

DOTS / Burst-friendly refactors SHALL preserve the project Gameplay Pipeline stage contract. Performance refactors MAY change internal data collection, decision, and apply structure, but SHALL NOT introduce a new gameplay pipeline, authority source, request entry, or presentation path.

#### Scenario: Hot path refactor preserves stage ownership
- **WHEN** GridSpatialIndex, Movement Reducer, Movement Solve, or Movement Plan Build is refactored for Burst-friendly execution
- **THEN** each module remains mapped to its existing Gameplay Pipeline stage
- **AND** `GridPosition` authority remains owned by Commit
- **AND** `ActiveGameplayEffect` authority remains owned by GE lifecycle
- **AND** Relation facts remain owned by Relation Protocol and Relation systems
- **AND** `BehaviorResult` remains owned by request-result lifecycle

#### Scenario: Collect decide apply does not create a new stage
- **WHEN** an existing system internally splits into collect / decide / apply code
- **THEN** that split is treated as an implementation detail inside the approved stage
- **AND** it does not create a new public stage, hidden request queue, EventBus, or alternate Commit path

#### Scenario: Burst-friendly logic reads approved snapshots
- **GIVEN** a Burst-friendly decision needs gameplay state, relation state, grid state, or behavior state
- **WHEN** the decision runs
- **THEN** it reads only snapshots or unmanaged inputs collected from approved authority facts or derived views
- **AND** it does not mutate the source authority or derived view directly

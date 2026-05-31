## ADDED Requirements

### Requirement: ECS Hot Path Query Hygiene

Gameplay hot-path refactors SHALL reduce per-tick ECS query construction, singleton lookup, and repeated candidate enumeration without changing stage ownership, authority writers, or TickPipeline authorization.

#### Scenario: Query hygiene preserves gameplay pipeline
- **GIVEN** a system is refactored to cache `EntityQuery` fields or reuse current-update candidate arrays
- **WHEN** the system runs in its approved TickPipeline stage
- **THEN** it processes the same authorized input facts as before
- **AND** it does not introduce a new system stage, EventBus, hidden queue, scheduler, or authority writer

#### Scenario: Cached queries do not cache authority facts across ticks
- **GIVEN** a hot-path system caches an `EntityQuery`
- **WHEN** the system updates on a later tick
- **THEN** the query reflects current ECS state
- **AND** any `ToEntityArray` or Native collection built from that query is scoped to the current update unless a separate approved cache exists

#### Scenario: Singleton reads are not repeated in helper loops
- **GIVEN** a hot-path system needs `SimulationTick` or `TickPipelineEvent`
- **WHEN** multiple helper methods in that update need the same value
- **THEN** the value is read once per update or through a cached singleton query
- **AND** helper methods do not create their own one-off singleton queries inside per-entity loops

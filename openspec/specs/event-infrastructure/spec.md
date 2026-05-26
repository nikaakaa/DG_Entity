# event-infrastructure Specification

## Purpose
TBD - created by archiving change add-transient-event-writer. Update Purpose after archive.
## Requirements
### Requirement: Transient Event Writer
ECS 浜嬩欢鍩虹璁炬柦 SHALL provide a single bottom-level API for creating transient event entities.

#### Scenario: Transient event receives event component
- **GIVEN** external ECS infrastructure code submits an unmanaged event component through the transient event writer
- **WHEN** the writer creates the event entity
- **THEN** the event entity contains that event component

#### Scenario: Transient event receives cleanup tag
- **GIVEN** external ECS infrastructure code submits an unmanaged event component through the transient event writer
- **WHEN** the writer creates the event entity
- **THEN** the event entity contains `TransientEventTag`

#### Scenario: Created event entity is returned
- **GIVEN** external ECS infrastructure code submits an unmanaged event component through the transient event writer
- **WHEN** the writer creates the event entity
- **THEN** the created event entity is returned to the caller

### Requirement: Event Cleanup Compatibility
Events created through the transient event writer SHALL remain compatible with the existing `EventCleanupSystem`.

#### Scenario: Writer-created event is cleaned up
- **GIVEN** an event entity was created through the transient event writer
- **WHEN** `EventCleanupSystem` updates
- **THEN** the event entity is destroyed

### Requirement: Production Event Producers Use Writer
Production systems that create transient events SHALL use the transient event writer instead of manually creating event entities with `TransientEventTag`.

#### Scenario: Tick pipeline event uses writer
- **GIVEN** `SimulationTickSystem` opens a tick pipeline
- **WHEN** it creates `TickPipelineEvent`
- **THEN** the event is created through the transient event writer
- **AND** existing tick pipeline behavior is unchanged

#### Scenario: Destroy lifecycle events use writer
- **GIVEN** `DeferredDestroySystem` emits destroy lifecycle events
- **WHEN** it creates `EntityDestroyingEvent` or `EntityDestroyedEvent`
- **THEN** the events are created through the transient event writer
- **AND** existing deferred destroy behavior is unchanged

#### Scenario: Tree lifecycle events use writer
- **GIVEN** `TreeLifecycleSystem` emits Tree lifecycle events
- **WHEN** it creates `TreeAttachedEvent`, `TreeDetachedEvent`, or `TreeSubtreeDestroyingEvent`
- **THEN** the events are created through the transient event writer
- **AND** existing Tree lifecycle behavior is unchanged


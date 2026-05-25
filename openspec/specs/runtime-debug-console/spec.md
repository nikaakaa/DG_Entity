# runtime-debug-console Specification

## Purpose
TBD - created by archiving change add-runtime-debug-imgui-console. Update Purpose after archive.
## Requirements
### Requirement: IMGUI Runtime Debug Console Availability
Runtime Debug Console SHALL provide a Unity IMGUI based Play Mode debugging surface that is available only in Editor or Development Build contexts.

#### Scenario: Console uses Unity IMGUI without extra package
- **GIVEN** the runtime debug console is enabled in Play Mode
- **WHEN** the debug UI is rendered
- **THEN** it is rendered through Unity IMGUI / `OnGUI`
- **AND** it does not require a third-party Dear ImGui or ImGui.NET package

#### Scenario: Console is disabled for ordinary release builds
- **GIVEN** the project is built as a non-development release build
- **WHEN** runtime code is compiled or started
- **THEN** the debug console UI and debug write entry points are not enabled

### Requirement: Debug Tick Requests Use TickDriverRequest
Runtime Debug Console SHALL request tick pipeline execution by creating `TickDriverRequest` and SHALL NOT write tick facts directly.

#### Scenario: Cleanup tick button creates driver request
- **GIVEN** the IMGUI console is open
- **WHEN** the user clicks the cleanup tick action
- **THEN** a `TickDriverRequest` is created with `Cleanup`
- **AND** the console does not write `SimulationTick` or `TickPipelineEvent`

#### Scenario: Active gameplay tick button creates driver request
- **GIVEN** the IMGUI console is open
- **WHEN** the user clicks the active gameplay step action
- **THEN** a `TickDriverRequest` is created with `ActiveGameplay | AdvanceSimulation`
- **AND** normal tick systems decide how the pipeline is opened

#### Scenario: Commit tick button creates driver request
- **GIVEN** the IMGUI console is open
- **WHEN** the user clicks the commit tick action
- **THEN** a `TickDriverRequest` is created with `Commit`
- **AND** commit-capable systems remain responsible for consuming commit authorization

### Requirement: Debug Grid Entity Spawn
Runtime Debug Console SHALL create test grid entities only through a debug spawn request consumed by a debug ECS system.

#### Scenario: Grid spawn request creates minimal grid entity
- **GIVEN** a `RuntimeDebugSpawnGridEntityRequest` exists with a grid coordinate
- **WHEN** the debug spawn system consumes the request
- **THEN** it creates one source entity with `GridPosition`
- **AND** it adds `GridPresenceTag`
- **AND** it adds `StableEntityId`
- **AND** it consumes the request

#### Scenario: Grid spawn does not create unrelated facts
- **GIVEN** a debug grid entity spawn request is consumed
- **WHEN** the source entity is created
- **THEN** no Tree, Relation Graph, Body, BehaviorRuntime, presentation view, or presentation entity is created by the debug spawn system

#### Scenario: Spawned grid entity enters existing presentation emission
- **GIVEN** a debug spawned entity has `GridPosition + GridPresenceTag + StableEntityId`
- **WHEN** an authorized tick lets existing node emission and materialization systems run
- **THEN** any `BehaviorPresentationNodeView` and presentation entity are produced only by the existing approved systems

### Requirement: Debug Entity Inspection Is Read-Only
Runtime Debug Console SHALL inspect current ECS state without becoming a long-lived fact source.

#### Scenario: Inspector shows selected entity summary
- **GIVEN** an entity is selected in the IMGUI console
- **WHEN** the inspector is drawn
- **THEN** it can display entity id, availability, `GridPosition`, `GridPresenceTag`, `StableEntityId`, `BehaviorPresentationNodeView`, `PresentationSource`, and `PresentationNodeState`
- **AND** it does not add, remove, or modify these inspected facts

#### Scenario: Inspector does not maintain authoritative cache
- **GIVEN** the IMGUI console lists entities
- **WHEN** the world changes between frames
- **THEN** the console refreshes from current ECS state
- **AND** no runtime debug cache is treated as authoritative gameplay or presentation state

### Requirement: Debug Destroy Uses EntityLifecycle
Runtime Debug Console SHALL request entity destruction through `EntityLifecycle.TryRequestDestroy` and SHALL NOT directly destroy selected entities.

#### Scenario: Destroy action creates deferred destroy request
- **GIVEN** the user selects a usable entity in the IMGUI console
- **WHEN** the user clicks the debug destroy action
- **THEN** a `RuntimeDebugDestroyEntityRequest` is created
- **AND** the debug destroy system calls `EntityLifecycle.TryRequestDestroy`
- **AND** a normal `DestroyRequest` is created for the target

#### Scenario: Destroy action skips unavailable target
- **GIVEN** the selected target is missing or already has `PendingDestroy`
- **WHEN** the debug destroy system consumes the request
- **THEN** no duplicate `DestroyRequest` is created
- **AND** the target is not directly destroyed by the debug system

### Requirement: Runtime Debug Console Path Documentation
Runtime Debug Console implementation and documentation SHALL describe its debug-only boundary and preserve bidirectional Path dependencies.

#### Scenario: Path documents record debug boundary
- **GIVEN** the runtime debug console is implemented
- **WHEN** developers read the relevant Path documents
- **THEN** they can see that IMGUI is a debug-only Presentation tool surface
- **AND** debug tick, spawn, destroy, and inspection dependencies point to the approved TickPipeline, EntityLifecycle, Grid, and Presentation paths

#### Scenario: Dependency links remain bidirectional
- **GIVEN** runtime debug console Path documentation has been added or updated
- **WHEN** dependency validation is run
- **THEN** every `依赖了谁` and `被谁依赖` link remains bidirectionally consistent


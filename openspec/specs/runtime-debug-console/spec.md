# runtime-debug-console Specification

## Purpose
TBD - created by archiving change add-runtime-debug-imgui-console. Update Purpose after archive.
## Requirements
### Requirement: Debug Tick Requests Use TickDriverRequest
Runtime debug utility SHALL request tick pipeline execution by creating `TickDriverRequest` and SHALL NOT write tick facts directly.

#### Scenario: Cleanup tick helper creates driver request
- **WHEN** a debug tool requests cleanup through the runtime debug utility
- **THEN** a `TickDriverRequest` is created with `Cleanup`
- **AND** the utility does not write `SimulationTick` or `TickPipelineEvent`

#### Scenario: Active gameplay tick helper creates driver request
- **WHEN** a debug tool requests an active gameplay step through the runtime debug utility
- **THEN** a `TickDriverRequest` is created with `ActiveGameplay | AdvanceSimulation`
- **AND** normal tick systems decide how the pipeline is opened

#### Scenario: Commit-capable tick helper creates driver request
- **WHEN** a debug tool requests commit-capable execution through the runtime debug utility
- **THEN** a `TickDriverRequest` can be created with caller-provided flags including `Commit`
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
Runtime debug utility SHALL inspect current ECS state without becoming a long-lived fact source.

#### Scenario: Inspector helper shows selected entity summary
- **GIVEN** a debug tool asks the utility to inspect an entity
- **WHEN** the utility returns an inspection snapshot
- **THEN** it can include entity id, availability, `GridPosition`, `GridPresenceTag`, `StableEntityId`, `BehaviorPresentationNodeView`, `PresentationSource`, and `PresentationNodeState`
- **AND** it does not add, remove, or modify these inspected facts

#### Scenario: Inspector helper does not maintain authoritative cache
- **GIVEN** the world changes between two inspections
- **WHEN** the utility is called again
- **THEN** it reads from current ECS state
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
- **THEN** every `渚濊禆浜嗚皝` and `琚皝渚濊禆` link remains bidirectionally consistent

### Requirement: Debug PlayerControl Move Input
Runtime debug tools SHALL provide an Editor / Development Build only PlayerControl input bridge for Move / Push debugging. The bridge SHALL create standard Move behavior requests from keyboard direction input and SHALL NOT directly write movement results or tick facts.

#### Scenario: Direction input creates standard Move requests for marked Actors
- **GIVEN** one or more usable Actor debug fixtures are marked by `PlayerControllerBodySource`
- **WHEN** Debug PlayerControl receives a direction key press
- **THEN** it creates one standard `BehaviorRequest(Move)` with `MoveDirection` for each usable marked Actor
- **AND** it creates no more than one auto `TickDriverRequest` for that input
- **AND** it does not directly change `GridPosition`

#### Scenario: Optional auto tick uses TickDriverRequest
- **GIVEN** Debug PlayerControl is configured to auto tick after move
- **WHEN** it successfully creates a Move request
- **THEN** it creates `TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)`
- **AND** it does not directly write `SimulationTick` or `TickPipelineEvent`

#### Scenario: Paced chain runner keeps pending Move Push work moving
- **GIVEN** Debug PlayerControl is configured to auto run pending Move / Push chain ticks
- **AND** a Move request produces downstream Move / Push work that is still pending
- **WHEN** later Unity updates run without another movement key press
- **THEN** Debug PlayerControl creates another `TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)` only after the configured chain tick interval has elapsed
- **AND** it continues creating chain tick requests at that interval while non-terminal Move / Push requests remain
- **AND** it does not stop because of a fixed follow-up count
- **AND** it stops creating chain tick requests when no non-terminal Move / Push request remains
- **AND** it does not directly write movement results, `SimulationTick`, or `TickPipelineEvent`

#### Scenario: Non actor targets are ignored
- **GIVEN** the world contains `PushBox` or `Wall` debug fixtures but no usable Actor fixture
- **WHEN** Debug PlayerControl receives a direction key press
- **THEN** no Move request is created
- **AND** no tick request is created

### Requirement: Debug PlayerControl Setup
Move / Push debug scene setup SHALL attach Debug PlayerControl to the same debug scene object that hosts Runtime World Editor, without creating a new formal gameplay object or tile path.

#### Scenario: Setup attaches debug PlayerControl
- **WHEN** the debug setup menu configures `MovePushDebug`
- **THEN** the same debug object has `RuntimeWorldEditor`
- **AND** the same debug object has `MovePushDebugPlayerControl`

#### Scenario: Setup uses observable chain tick pace
- **WHEN** the debug setup menu configures `MovePushDebug`
- **THEN** Debug PlayerControl is configured to auto tick after move
- **AND** Debug PlayerControl is configured to auto run pending Move / Push chain ticks
- **AND** its chain Full Tick interval is `0.5s`
- **AND** it is not configured to stop chain Full Tick requests after a fixed follow-up count

### Requirement: Runtime Debug Utility Primitives
Runtime debug primitives SHALL be available as static Editor / Development Build utility helpers instead of a standalone scene UI.

#### Scenario: Utility creates primitive debug requests
- **WHEN** Runtime World Editor or tests need debug tick, spawn, destroy, or inspection primitives
- **THEN** they can call the static utility helpers
- **AND** the helpers create the same approved ECS request components as before
- **AND** no standalone debug IMGUI MonoBehaviour is required

#### Scenario: Setup removes legacy scene UI
- **WHEN** the Move / Push playtest setup menu configures the debug scene
- **THEN** the scene does not retain `RuntimeDebugImGuiConsoleAuthoring`, `RuntimeDebugImGuiConsole`, or `MovePushDebugPlaytestConsole`
- **AND** missing script components left by old UI deletion are cleaned from the debug object


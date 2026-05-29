## MODIFIED Requirements

### Requirement: Runtime World Editor Move Push Controls

Runtime World Editor SHALL provide the minimal controls needed to manually verify Move / Push v1 through the approved behavior and tick pipelines. Direction input SHALL be stored as runtime MovePush input for the configured `尝试移动` behavior start, not as static behavior configuration and not as generic Ability data.

#### Scenario: Move command binding comes from static config
- **GIVEN** the generated static command binding catalog contains `调试移动`
- **WHEN** Runtime World Editor submits a move command
- **THEN** the editor resolves the configured behavior definition, runtime input slot, request type, and target binding from the generated command binding catalog
- **AND** the editor does not hardcode the `尝试移动` definition id or `移动请求` request id at the user-facing Move entry
- **AND** the command binding does not store the concrete direction value or runtime target entity

#### Scenario: Move selected starts configured behavior
- **GIVEN** an `Actor` fixture is selected
- **WHEN** the user clicks `Move Right`, `Move Left`, `Move Up`, or `Move Down`
- **THEN** the editor creates one `BehaviorStartRequest` for the configured `尝试移动` behavior definition
- **AND** the start request carries the selected actor and the chosen direction as runtime data
- **AND** the editor does not directly create `BehaviorRequest(Move)`
- **AND** the editor does not directly change `GridPosition`

#### Scenario: Configured behavior emits inspectable move request
- **GIVEN** Runtime World Editor has submitted a configured move behavior start
- **WHEN** the behavior VM advances during a full behavior tick
- **THEN** the configured behavior emits a standard `BehaviorRequest(Move)` with `Actor`, `Target`, `CreatedTick`, request id, priority, and MovePush-owned direction input
- **AND** Runtime World Editor can inspect the resulting Move request state

#### Scenario: Full Tick creates full pipeline driver request
- **WHEN** the user clicks `Full Tick`
- **THEN** the editor creates `TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)`
- **AND** it does not directly write `SimulationTick` or `TickPipelineEvent`

#### Scenario: Presentation and cleanup ticks stay on TickPipeline
- **WHEN** the user clicks `Presentation Tick`
- **THEN** the editor creates `TickDriverRequest(ActiveGameplay | AdvanceSimulation)`
- **WHEN** the user clicks `Cleanup Tick`
- **THEN** the editor creates `TickDriverRequest(Cleanup)`
- **AND** normal tick systems decide how the pipeline runs

### Requirement: Runtime World Editor Debug PlayerControl Reuse
Runtime World Editor SHALL remain the manual layout and inspection entry for Move / Push debug playtest scenes, and Debug PlayerControl MAY reuse the entities it places to provide keyboard-driven configured behavior verification.

#### Scenario: Keyboard verification reuses placed Actor
- **GIVEN** Runtime World Editor has placed a usable `Actor`
- **AND** Debug PlayerControl is present in the same debug scene
- **WHEN** the user presses a configured movement key
- **THEN** the PlayerControl targets that Actor by creating a configured `尝试移动` behavior start
- **AND** Runtime World Editor can still inspect the resulting behavior runtime, Move request, and Move / Push request state

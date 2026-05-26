## MODIFIED Requirements
### Requirement: Move Push Debug Play Entry
Runtime Debug Console SHALL provide an editor/development-only Move / Push playtest entry that can be configured from a Unity Editor menu and entered through the BootStrap scene.

#### Scenario: BootStrap loads debug scene
- **WHEN** the setup menu has configured the project
- **AND** the user enters Play Mode from `BootStrap`
- **THEN** BootStrap loads `MovePushDebug`
- **AND** the debug scene exposes Move / Push setup, move request, tick, cleanup, and inspection controls

#### Scenario: Debug controls use approved ECS paths
- **WHEN** the user clicks `Move Right`
- **THEN** the debug control creates a standard `BehaviorRequest(Move)` with `MoveDirection`
- **AND** it does not write `GridPosition` as the move result
- **WHEN** the user clicks `Full Tick`
- **THEN** the debug control creates `TickDriverRequest` entries
- **AND** existing TickPipeline, BehaviorVm, Plan Arbitration, Commit, and Presentation systems produce the observable result

#### Scenario: Debug panel guides manual validation
- **WHEN** the user opens the Move / Push playtest panel
- **THEN** the panel presents the flow as selecting a scenario, reading the next step, executing an action, and checking validation status
- **AND** the panel states the expected result for empty move, push box, and blocked scenarios
- **AND** the panel derives PASS / WAIT status from current ECS facts without writing movement results or Presentation state

#### Scenario: Player input uses ability body source
- **GIVEN** a debug ability/input control entity has `PlayerControllerBodySource` pointing at a movable Actor or rigid body member
- **WHEN** Debug PlayerControl receives WASD or direction key input
- **THEN** it creates a standard `BehaviorRequest(Move)` with `MoveDirection` for that source
- **AND** it does not select a target by scanning arbitrary Actors as the primary path
- **AND** it does not write `GridPosition`, `SimulationTick`, `TickPipelineEvent`, movement contribution, plan, or PushRequest

#### Scenario: Missing player body source does not create move
- **GIVEN** no usable `PlayerControllerBodySource` exists
- **WHEN** Debug PlayerControl receives WASD or direction key input
- **THEN** no Move request is created
- **AND** no world facts are written as a fallback

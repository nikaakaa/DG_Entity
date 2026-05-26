## ADDED Requirements
### Requirement: Debug PlayerControl Move Input
Runtime debug tools SHALL provide an Editor / Development Build only PlayerControl input bridge for Move / Push debugging. The bridge SHALL create standard Move behavior requests from keyboard direction input and SHALL NOT directly write movement results or tick facts.

#### Scenario: Direction input creates a standard Move request
- **GIVEN** a usable Actor debug fixture exists
- **WHEN** Debug PlayerControl receives a direction key press
- **THEN** it creates one standard `BehaviorRequest(Move)` with `MoveDirection`
- **AND** it does not directly change `GridPosition`

#### Scenario: Optional auto tick uses TickDriverRequest
- **GIVEN** Debug PlayerControl is configured to auto tick after move
- **WHEN** it successfully creates a Move request
- **THEN** it creates `TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)`
- **AND** it does not directly write `SimulationTick` or `TickPipelineEvent`

#### Scenario: Non actor targets are ignored
- **GIVEN** the world contains `PushBox` or `Wall` debug fixtures but no usable Actor fixture
- **WHEN** Debug PlayerControl receives a direction key press
- **THEN** no Move request is created
- **AND** no tick request is created

### Requirement: Debug PlayerControl Setup
Move / Push debug scene setup SHALL attach Debug PlayerControl to the same debug scene object that hosts Runtime World Editor, without creating a new formal gameplay object or tile path.

#### Scenario: Setup attaches debug PlayerControl
- **WHEN** the Move / Push playtest setup menu configures the debug scene
- **THEN** the debug object has `RuntimeWorldEditor`
- **AND** the same debug object has `MovePushDebugPlayerControl`
- **AND** missing script components left by old UI deletion are cleaned from the debug object

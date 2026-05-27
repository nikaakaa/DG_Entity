## MODIFIED Requirements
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

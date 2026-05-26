## ADDED Requirements
### Requirement: Player Input Enters Move Push Through Standard Move Request
Move / Push debugging SHALL accept player direction input only by creating standard Move behavior requests from an approved ability/player control source. Player input SHALL NOT create a second movement path.

#### Scenario: Player source creates move request
- **GIVEN** `PlayerControllerBodySource` points at a valid movable source entity
- **AND** Debug PlayerControl receives a cardinal direction
- **WHEN** the input bridge submits movement
- **THEN** it creates `BehaviorRequest(Move)` with `MoveDirection`
- **AND** the request continues through Move / Push declaration, resolver, Movement Aggregator, Plan Arbitration, Commit, and result lifecycle

#### Scenario: Player input does not bypass push handling
- **GIVEN** the controlled source attempts to move into a pushable blocker
- **WHEN** the standard Move request reaches Movement Solve
- **THEN** `BlockedByPushable` is handled by the existing MovePush handler
- **AND** the input bridge itself does not create `PushRequest`

#### Scenario: Player input does not write movement facts
- **WHEN** the player input bridge handles direction input
- **THEN** it does not write `GridPosition`
- **AND** it does not write `BehaviorMovementContribution`
- **AND** it does not write `BehaviorConsequencePlan`
- **AND** it does not write `BehaviorGridDisplacementEffect`

## RENAMED Requirements
- FROM: `### Requirement: Player Input Enters Move Push Through Standard Move Request`
- TO: `### Requirement: Player Input Enters Move Push Through Configured Behavior`

## MODIFIED Requirements

### Requirement: Player Input Enters Move Push Through Configured Behavior
Move / Push debugging SHALL accept player direction input by starting the configured `尝试移动` behavior definition from an approved debug/player control source. The configured behavior SHALL emit a standard Move behavior request, and player input SHALL NOT create a second movement path or directly create downstream Push requests.

#### Scenario: Player source starts move behavior
- **GIVEN** `PlayerControllerBodySource` points at a valid movable source entity
- **AND** Debug PlayerControl receives a cardinal direction
- **WHEN** the input bridge submits movement
- **THEN** it creates a `BehaviorStartRequest` for the configured `尝试移动` behavior definition
- **AND** the behavior start carries the direction as runtime input
- **AND** the configured behavior emits `BehaviorRequest(Move)` with MovePush-owned direction input
- **AND** the request continues through Move / Push declaration, resolver, Movement Contribution Reducer, Plan Arbitration, Commit, and result lifecycle

#### Scenario: Player input does not bypass push handling
- **GIVEN** the controlled source attempts to move into a pushable blocker
- **WHEN** the configured Move request reaches Movement Solve
- **THEN** `BlockedByPushable` is handled by the existing MovePush handler
- **AND** the input bridge itself does not create `PushRequest`
- **AND** the behavior VM itself does not create `PushRequest` except by executing a configured request step after the relevant result branch

#### Scenario: Player input does not write movement facts
- **WHEN** the player input bridge handles direction input
- **THEN** it does not write `GridPosition`
- **AND** it does not write `BehaviorMovementContribution`
- **AND** it does not write `BehaviorConsequencePlan`
- **AND** it does not write `BehaviorGridDisplacementEffect`

#### Scenario: No direct Move request user entry remains
- **WHEN** Runtime World Editor or Debug PlayerControl submits player movement
- **THEN** those user-facing entries do not directly create `BehaviorRequest(Move)`
- **AND** direct Move request construction may remain only in focused MovePush pipeline tests or internal downstream request systems that are not player/debug input entries

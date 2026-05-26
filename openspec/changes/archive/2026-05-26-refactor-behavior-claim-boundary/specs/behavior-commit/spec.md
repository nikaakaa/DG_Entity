## MODIFIED Requirements
### Requirement: Commit Consumes Explicit Plans
Behavior Commit v0 SHALL consume explicit accepted consequence plans produced by upstream consequence resolve and plan arbitration, and SHALL NOT treat `BehaviorAcceptedClaimIntent` as a required authoritative fact to write.

#### Scenario: Accepted claim alone is not committed
- **GIVEN** a `BehaviorRequest` has `BehaviorAcceptedClaimIntent`
- **AND** it has no accepted consequence plan
- **WHEN** the Commit phase runs
- **THEN** no `GridPosition` is written
- **AND** no success result is produced for that request

#### Scenario: Accepted plan is eligible for commit without accepted claim
- **GIVEN** a `BehaviorRequest` has an accepted grid displacement consequence plan for the same request id
- **AND** the plan target is usable
- **AND** the target's current cell matches the effect from cell
- **WHEN** the Commit phase runs with commit authorization
- **THEN** the plan is eligible to write the target `GridPosition`
- **AND** `BehaviorAcceptedClaimIntent` is not required by Commit

#### Scenario: Proposed plan is not committed
- **GIVEN** a `BehaviorRequest` has a proposed grid displacement plan
- **AND** Plan Arbitration has not accepted that plan
- **WHEN** the Commit phase runs
- **THEN** no `GridPosition` is written
- **AND** the request is not marked successful by Commit

### Requirement: GridPosition Commit
Behavior Commit v0 SHALL submit only plan-arbitration accepted grid position plans and SHALL write `GridPosition` as the authoritative result of those plans.

#### Scenario: Commit writes grid position
- **GIVEN** a request has a grid displacement consequence plan accepted by Plan Arbitration
- **AND** the plan has an effect from cell A to cell B
- **AND** the target entity currently has `GridPosition` A
- **AND** `TickPipelineEvent` contains `Commit`
- **WHEN** Behavior Commit v0 processes the request
- **THEN** the target entity's `GridPosition` becomes B
- **AND** the request is marked as commit applied

#### Scenario: Commit checks expected source cell
- **GIVEN** a request has an accepted grid displacement consequence plan from cell A to cell B
- **AND** the target entity currently has a different `GridPosition`
- **WHEN** Behavior Commit v0 processes the request
- **THEN** it does not write `GridPosition`
- **AND** it marks the request terminal with commit failure


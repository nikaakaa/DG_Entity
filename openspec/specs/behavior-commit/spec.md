# behavior-commit Specification

## Purpose
TBD - created by archiving change add-behavior-commit-v0. Update Purpose after archive.
## Requirements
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

### Requirement: Commit Result Lifecycle
Behavior Commit v0 SHALL report final commit success or failure through the existing request-result lifecycle and SHALL NOT directly wake behavior runtimes. When an accepted plan has source request associations, Commit SHALL propagate final success or failure terminal semantics to all associated non-terminal source requests.

#### Scenario: Successful commit emits final result through lifecycle
- **GIVEN** Commit successfully writes a grid position plan
- **WHEN** the request-result lifecycle runs
- **THEN** it creates a `BehaviorResult` for the original request id
- **AND** the result kind is `Succeeded`
- **AND** the Commit system itself did not directly create that `BehaviorResult`
- **AND** the Commit system itself did not resume the behavior runtime

#### Scenario: Successful reduction commit completes associated sources
- **GIVEN** Commit successfully writes a grid position plan with source request associations
- **WHEN** Commit marks the representative request terminal
- **THEN** every associated non-terminal source request receives succeeded terminal semantics
- **AND** final `BehaviorResult` entities remain owned by request-result lifecycle

#### Scenario: Failed commit emits final result through lifecycle
- **GIVEN** Commit rejects a grid position plan because its target is unusable or invalid
- **WHEN** the request-result lifecycle runs
- **THEN** it creates a `BehaviorResult` for the original request id
- **AND** the result kind is `Failed`
- **AND** the result reason identifies commit failure

#### Scenario: Failed reduction commit fails associated sources
- **GIVEN** Commit fails a grid position plan with source request associations
- **WHEN** Commit marks the representative request terminal
- **THEN** every associated non-terminal source request receives failed terminal semantics
- **AND** already terminal source requests are not overwritten

### Requirement: Commit Tick Authorization
Behavior Commit v0 SHALL write authoritative facts only during a tick phase authorized for commit.

#### Scenario: Missing commit flag waits
- **GIVEN** an eligible grid position commit plan exists
- **AND** `TickPipelineEvent` does not contain `Commit`
- **WHEN** Behavior Commit v0 runs
- **THEN** it does not write `GridPosition`
- **AND** it does not mark the request terminal

#### Scenario: Commit flag allows fact write
- **GIVEN** an eligible grid position commit plan exists
- **AND** `TickPipelineEvent` contains `Commit`
- **WHEN** Behavior Commit v0 runs
- **THEN** it may write the approved `GridPosition` change

### Requirement: Commit Rejects Ambiguous Plans
Behavior Commit v0 SHALL not choose between ambiguous plans by ECS query order.

#### Scenario: Same request has multiple grid plans
- **GIVEN** one request has multiple uncommitted grid position commit plans
- **WHEN** Behavior Commit v0 processes the request
- **THEN** it does not choose one plan by query order
- **AND** it marks the request terminal with commit failure

#### Scenario: Same target has multiple grid plans
- **GIVEN** two uncommitted grid position commit plans target the same entity in the same commit tick
- **WHEN** Behavior Commit v0 processes the plans
- **THEN** it does not choose one plan by query order
- **AND** the conflicting plans are rejected or left to a future plan arbitration capability

### Requirement: Commit Boundary
Behavior Commit v0 SHALL only write approved authority facts and SHALL NOT execute consequence resolve, program control flow, runtime wakeup, entity lifecycle destruction, transient events, or presentation output.

#### Scenario: Commit does not run consequence resolve
- **GIVEN** a request has accepted claim intent but no commit plan
- **WHEN** Behavior Commit v0 runs
- **THEN** it does not infer movement, push, rebound, blocker checks, or target cells from the accepted intent

#### Scenario: Commit does not write unrelated authority facts
- **WHEN** Behavior Commit v0 processes any grid position plan
- **THEN** it does not write `TreeChild`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write `PendingDestroy`
- **AND** it does not create `DestroyRequest`
- **AND** it does not write authoritative GameplayTag facts
- **AND** it does not create transient events

#### Scenario: Commit does not decide GA next step
- **GIVEN** a commit result is produced for a behavior request
- **WHEN** Program Runtime later consumes the result
- **THEN** any next-step decision is made by Behavior Program Runtime result branching
- **AND** Commit does not choose the behavior program's next step


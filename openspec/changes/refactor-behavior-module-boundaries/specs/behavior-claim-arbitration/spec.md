## MODIFIED Requirements
### Requirement: Claim Arbitration V0
Behavior claim arbitration SHALL deterministically select a winner for conflicting explicit claim candidates and SHALL reject the losers. It SHALL arbitrate attempt / execution resources, not resolved target-cell, write-fact, MoveTarget, or GE effect conflicts that are only known after rule resolve.

#### Scenario: Non-conflicting claims are allowed
- **GIVEN** two behavior requests produce claims for different resources
- **WHEN** arbitration runs
- **THEN** both requests may continue
- **AND** neither request is rejected solely because the other exists

#### Scenario: Conflicting claim selects one winner
- **GIVEN** two behavior requests claim the same exclusive resource
- **WHEN** arbitration runs
- **THEN** exactly one request is selected as the winner
- **AND** the other request is rejected

#### Scenario: Target cell conflict is not claimed early
- **GIVEN** two movement requests have no explicit motion claim but later resolve to the same target cell
- **WHEN** Claim Arbitration runs
- **THEN** neither request is rejected solely for that future target cell conflict
- **AND** the conflict is left for Plan Arbitration after rule resolve emits conflict keys

### Requirement: Claim Arbitration Produces Rejected Requests
Behavior claim arbitration SHALL produce rejected request outcomes for losing explicit claims and SHALL forward them to the request-result lifecycle.

#### Scenario: Rejected claim is forwarded
- **GIVEN** a request loses arbitration
- **WHEN** arbitration runs
- **THEN** the request is marked as rejected for later result emission
- **AND** it is not treated as a successful gameplay request

#### Scenario: Rejected request does not write authority
- **GIVEN** a request loses arbitration
- **WHEN** arbitration runs
- **THEN** it does not write GridPosition, TreeChild, GraphEdge, BodyMember, or other authority facts

#### Scenario: Claim does not create final result directly
- **GIVEN** a request loses or wins Claim Arbitration
- **WHEN** Claim Arbitration finishes
- **THEN** it does not create `BehaviorResult`
- **AND** final result emission remains owned by request-result lifecycle

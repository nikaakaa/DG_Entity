# behavior-claim-arbitration Specification

## Purpose
TBD - created by archiving change add-behavior-claim-arbitration-v0. Update Purpose after archive.
## Requirements
### Requirement: Claim Arbitration V0
Behavior claim arbitration SHALL deterministically select winners for conflicting explicit claim candidates and SHALL reject losers. Requests without claim candidates SHALL NOT be rejected by claim arbitration solely because they have no claim work.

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

#### Scenario: Request without claim candidates is skipped
- **GIVEN** a behavior request has no `BehaviorClaimCandidate`
- **WHEN** claim arbitration runs
- **THEN** it does not add `BehaviorAcceptedClaimIntent`
- **AND** it does not mark the request rejected or failed solely because no claim candidate exists

### Requirement: Claim Arbitration Uses Deterministic Tie Breaks
Behavior claim arbitration SHALL use deterministic ordering for ties.

#### Scenario: Higher priority wins
- **GIVEN** two conflicting claims target the same resource
- **AND** one request has higher priority
- **WHEN** arbitration runs
- **THEN** the higher priority request wins

#### Scenario: StableEntityId breaks equal priority ties
- **GIVEN** two conflicting claims target the same resource
- **AND** both requests have the same priority
- **AND** the requests have different StableEntityId values
- **WHEN** arbitration runs
- **THEN** the request with the lower StableEntityId value wins
- **AND** the same input produces the same winner every time

#### Scenario: Request identity breaks final ties
- **GIVEN** two conflicting claims target the same resource
- **AND** both requests have the same priority and StableEntityId
- **WHEN** arbitration runs
- **THEN** the request with the lower RequestId or local request sequence wins

### Requirement: Claim Arbitration Produces Rejected Requests
Behavior claim arbitration SHALL produce rejected request outcomes for losing explicit claims and SHALL forward them to the request-result lifecycle.

#### Scenario: Rejected claim is forwarded
- **GIVEN** a request loses arbitration for an explicit claim resource
- **WHEN** arbitration runs
- **THEN** the request is marked as rejected for later result emission
- **AND** it is not treated as a successful gameplay request

#### Scenario: Rejected request does not write authority
- **GIVEN** a request loses arbitration
- **WHEN** arbitration runs
- **THEN** it does not write GridPosition, TreeChild, GraphEdge, BodyMember, or other authority facts

#### Scenario: Missing claim is not a rejected claim
- **GIVEN** a request has no claim candidate because it declared no claim requirement
- **WHEN** arbitration runs
- **THEN** it is not marked with `ArbitrationFailed`
- **AND** later stages may process it if their own inputs are valid


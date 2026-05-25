## MODIFIED Requirements
### Requirement: Claim Mapping Contract
Behavior Claim Mapping SHALL be the candidate build stage inside Claim Arbitration. It SHALL translate explicit claim requirements and resolver output into claim candidates without choosing winners, creating final results, producing consequence plans, or writing authoritative facts. Resolver output alone SHALL NOT impose a hard-coded claim set for every behavior.

#### Scenario: Claim mapper writes candidates only
- **WHEN** a claim mapper processes a resolved request with explicit claim requirements
- **THEN** it may add `BehaviorClaimCandidate` entries to the request entity
- **AND** it does not add `BehaviorAcceptedClaimIntent`
- **AND** it does not add `BehaviorResult`
- **AND** it does not write Grid, Tree, Graph, Body, Destroy, tag authority facts, or consequence plans

#### Scenario: New claim mapper does not modify arbitration
- **WHEN** a new claim mapper emits valid `BehaviorClaimCandidate` entries
- **THEN** existing claim arbitration can evaluate those candidates through the claim candidate contract
- **AND** arbitration does not need to know which mapper created them

#### Scenario: Claim resources are configured by request semantics
- **GIVEN** a request type needs action slots, motion slots, tag writes, attributes, structure writes, current cells, target cells, or affected cells
- **WHEN** claim mapping runs
- **THEN** the request's declaration or configuration determines which execution resources are claimed
- **AND** resolver output alone does not force a single hard-coded resource set for every behavior

#### Scenario: Request without claim resources skips claim mapping
- **GIVEN** a request type does not declare claim resources
- **WHEN** claim mapping runs
- **THEN** no default claim candidates are created from resolver output
- **AND** the request is not rejected solely by claim mapping

#### Scenario: Target cell conflicts are not claim mapping output
- **GIVEN** a request will move, push, pull, rotate, or otherwise affect target cells
- **WHEN** claim mapping runs
- **THEN** target cell write or occupancy conflicts are not finalized by claim mapping
- **AND** those conflicts are expressed later by consequence plan conflict keys after the consequence is resolved

#### Scenario: Resource kind enum remains v0 contract
- **WHEN** this claim boundary refactor is implemented
- **THEN** existing `BehaviorClaimResourceKind` values may remain the v0 claim resource representation
- **AND** migration to `ResourceTypeId` or configurable resource keys is left to a future resource lock model change

### Requirement: Claim Arbitration Contract
Behavior Claim Arbitration SHALL arbitrate only explicit `BehaviorClaimCandidate` resource conflicts and SHALL NOT depend on resolver concrete output or write authoritative world facts.

#### Scenario: Arbitration consumes candidates
- **WHEN** claim arbitration processes a tick
- **THEN** it reads `BehaviorClaimCandidate` entries
- **AND** it selects winners by deterministic resource conflict rules
- **AND** it does not inspect which resolver strategy or claim mapper produced the candidate

#### Scenario: Winner receives accepted intent only
- **WHEN** a request wins all required exclusive claims
- **THEN** it receives `BehaviorAcceptedClaimIntent`
- **AND** it does not receive a successful `BehaviorResult` from arbitration
- **AND** no authoritative world facts are written

#### Scenario: Request without candidates is ignored by claim arbitration
- **WHEN** a request has no claim candidates because it has no claim requirement
- **THEN** claim arbitration does not add accepted intent
- **AND** claim arbitration does not mark the request as a loser

#### Scenario: Loser uses request-result lifecycle
- **WHEN** a request loses any required exclusive claim
- **THEN** it is marked with `BehaviorRequestTerminal(ArbitrationFailed)`
- **AND** final result emission remains owned by request-result lifecycle


# behavior-claim-candidate Specification

## Purpose
TBD - created by archiving change add-behavior-claim-candidate. Update Purpose after archive.
## Requirements
### Requirement: Claim Candidate Layer
Behavior claim handling SHALL produce claim candidates from resolved behavior requests before any final arbitration decision is made.

#### Scenario: Resolved request produces claim candidates
- **GIVEN** a behavior request already has resolver candidates
- **WHEN** the claim candidate layer runs
- **THEN** it produces claim candidates on the same request chain
- **AND** it does not decide the final winner

#### Scenario: Unresolved request does not produce claims
- **GIVEN** a behavior request has no resolved candidates
- **WHEN** the claim candidate layer runs
- **THEN** it does not invent claim candidates
- **AND** it preserves the failure / terminal state for later lifecycle handling

### Requirement: Claim Candidate Maps To Concrete Resources
Claim candidates SHALL map behavior intent to concrete execution resource locks rather than remaining as abstract resolver outputs. Claim candidates SHALL NOT replace consequence plan conflict keys for target cell, write fact, or affected target conflicts that are only known after consequence resolve.

#### Scenario: Body candidate maps to motion or action resources
- **GIVEN** a resolved body candidate exists
- **WHEN** claim candidate generation runs
- **THEN** it may produce ActionSlot or MotionSlot candidates
- **AND** it does not keep the candidate as a pure body resolution only

#### Scenario: Member candidate maps to execution resources only
- **GIVEN** a resolved member candidate exists
- **WHEN** claim candidate generation runs
- **THEN** it may produce current v0 execution candidates such as RotationSlot or current-cell compatibility candidates
- **AND** it does not claim target cell occupancy as a final plan conflict

#### Scenario: Edge candidate maps to edge-related resource intent
- **GIVEN** a resolved edge candidate exists
- **WHEN** claim candidate generation runs
- **THEN** it may produce TagWrite or structure-related candidates
- **AND** the candidate does not write authoritative tag or structure facts

#### Scenario: Plan conflict keys own resolved consequence conflicts
- **GIVEN** consequence resolve has produced a plan with effects
- **WHEN** target cell, write fact, or MoveTarget conflicts must be arbitrated
- **THEN** those conflicts are represented by `BehaviorPlanConflictKey`
- **AND** they are not inferred from claim candidates

### Requirement: Claim Candidate Is Deterministic
Claim candidate generation SHALL be deterministic for the same request and the same resolved inputs.

#### Scenario: Stable ordering is preserved
- **GIVEN** two requests produce claim candidates in the same tick
- **WHEN** candidate generation runs
- **THEN** their candidate ordering can be sorted by stable request and priority fields
- **AND** it does not depend on ECS query order

#### Scenario: Same input yields same candidate set
- **GIVEN** the same request and the same resolved inputs are processed twice
- **WHEN** claim candidate generation runs
- **THEN** it produces the same candidate set

### Requirement: Claim Candidate Does Not Decide Final Arbitration
Claim candidate generation SHALL NOT decide the final accepted intent or rejected request outcome.

#### Scenario: Claim candidate does not choose a winner
- **GIVEN** multiple requests conflict on the same resource
- **WHEN** claim candidate generation runs
- **THEN** it only produces candidates
- **AND** it does not reject or accept any request as the final winner


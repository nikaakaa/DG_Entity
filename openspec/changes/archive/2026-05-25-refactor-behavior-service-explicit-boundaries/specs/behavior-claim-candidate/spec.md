## MODIFIED Requirements

### Requirement: Claim Candidate Maps To Concrete Resources
Claim candidates SHALL map behavior intent to concrete execution resource locks rather than remaining as abstract resolver outputs. Claim candidates SHALL use explicit names for current-cell execution locks and SHALL NOT replace consequence plan conflict keys for target cell, write fact, or affected target conflicts that are only known after consequence resolve.

#### Scenario: Body candidate maps to motion or action resources
- **GIVEN** a resolved body candidate exists
- **WHEN** claim candidate generation runs
- **THEN** it may produce ActionSlot or MotionSlot candidates
- **AND** it does not keep the candidate as a pure body resolution only

#### Scenario: Member candidate maps to current cell or rotation resources
- **GIVEN** a resolved member candidate exists
- **WHEN** claim candidate generation runs
- **THEN** it may produce CurrentGridCell or RotationSlot candidates
- **AND** CurrentGridCell uses the member's current `GridPosition`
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

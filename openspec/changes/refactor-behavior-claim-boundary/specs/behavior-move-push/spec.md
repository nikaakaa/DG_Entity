## MODIFIED Requirements
### Requirement: Move Request Consequence
Move requests SHALL resolve movement consequences through the standard resolver, consequence plan, plan arbitration, commit, and result lifecycle path. Move requests SHALL NOT require default `MotionSlot` or `CurrentGridCell` claim candidates to express grid displacement conflicts.

#### Scenario: Move into empty cell creates displacement plan
- **GIVEN** a Move request has resolved its target rigid body
- **AND** its target grid cells are empty
- **AND** the request has no terminal state
- **WHEN** consequence resolve runs
- **THEN** the request produces a grid displacement consequence plan
- **AND** commit later writes `GridPosition` only if the plan is accepted

#### Scenario: Move into non-pushable blocker is blocked
- **GIVEN** a Move request would enter a cell occupied by a non-pushable blocker
- **WHEN** consequence resolve runs
- **THEN** no displacement plan is generated for that move
- **AND** the request is marked blocked through the standard request lifecycle path

#### Scenario: Move into pushable blocker creates downstream push
- **GIVEN** a Move request would enter a cell occupied by a pushable blocker
- **WHEN** consequence resolve runs
- **THEN** the source Move request creates a downstream Push request with ready tick metadata
- **AND** the source Move request does not directly write the downstream displacement

#### Scenario: Move is not pre-empted by default motion claim
- **GIVEN** two Move requests resolve to the same body or target cell in the same tick
- **WHEN** claim candidate and claim arbitration stages run
- **THEN** they are not rejected solely by default `MotionSlot` or `CurrentGridCell` candidates
- **AND** any grid displacement conflict is resolved later by plan conflict keys

### Requirement: Push Request Consequence
Push requests SHALL resolve movement consequences through the standard resolver, consequence plan, plan arbitration, commit, and result lifecycle path. Push requests SHALL NOT require default `MotionSlot` or `CurrentGridCell` claim candidates to express grid displacement conflicts.

#### Scenario: Push into empty cell creates displacement plan
- **GIVEN** a ready Push request has resolved its push subject body
- **AND** the target cells are empty
- **WHEN** consequence resolve runs
- **THEN** it produces a grid displacement consequence plan for the push subject
- **AND** commit later writes `GridPosition` only if the plan is accepted

#### Scenario: Push into non-pushable blocker is blocked
- **GIVEN** a ready Push request would move into a non-pushable blocker
- **WHEN** consequence resolve runs
- **THEN** no displacement plan is generated
- **AND** the Push request is marked blocked through the standard lifecycle path

#### Scenario: Push into pushable blocker creates next push
- **GIVEN** a ready Push request would move into another pushable blocker
- **WHEN** consequence resolve runs
- **THEN** it creates the next downstream Push request with ready tick metadata
- **AND** it does not store the next push displacement in the current request plan

#### Scenario: Push is not pre-empted by default motion claim
- **GIVEN** multiple Push-producing sources affect the same body or cell in the same tick
- **WHEN** claim candidate and claim arbitration stages run
- **THEN** they are not rejected solely by default `MotionSlot` or `CurrentGridCell` candidates
- **AND** current v1 still resolves final grid displacement conflicts through plan arbitration rather than force aggregation


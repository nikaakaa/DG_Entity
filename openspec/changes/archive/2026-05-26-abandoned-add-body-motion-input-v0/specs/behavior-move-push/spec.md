## MODIFIED Requirements
### Requirement: Ready Tick Move Push Boundary
Behavior Move / Push SHALL implement push propagation as ready-tick downstream behavior requests across ticks rather than as an atomic same-request push chain. Move / Push motion shall be represented as Body motion input before final grid displacement plans are generated.

#### Scenario: Push propagation creates a downstream request
- **GIVEN** a move or push Body motion solve targets a cell occupied by a pushable blocker
- **WHEN** consequence planning processes the aggregate motion
- **THEN** it creates a downstream `PushRequest` for a ready tick
- **AND** it does not recursively resolve the downstream push inside the current request

#### Scenario: Downstream push uses standard behavior pipeline
- **GIVEN** a downstream `PushRequest` reaches its ready tick
- **WHEN** request gate and following behavior stages run
- **THEN** it is processed as a standard `BehaviorRequest`
- **AND** it produces Body motion input before any final grid displacement plan is generated
- **AND** it must pass through plan arbitration, commit, and result lifecycle before writing any authoritative facts

#### Scenario: No independent motion queue is introduced
- **WHEN** Body motion input is implemented for Move / Push
- **THEN** it does not introduce an independent long-lived Motion layer
- **AND** it does not introduce an EventBus
- **AND** it does not provide a commit bypass for downstream push movement
- **AND** it does not introduce a request holding path separate from `BehaviorRequest`

### Requirement: Move Request Consequence
Move requests SHALL produce Body motion input for one-step grid movement. Body motion solve SHALL later create a grid displacement plan or create a ready-tick downstream push request when blocked by a pushable target.

#### Scenario: Move into empty cell creates displacement plan
- **GIVEN** a move request has a direction input
- **AND** the resolved actor or body target cells are empty of external blockers after Body motion aggregation
- **WHEN** Body motion grid solve runs
- **THEN** it creates a grid displacement consequence plan for the current move source
- **AND** the displacement plan declares write, occupancy, and move-target conflict keys

#### Scenario: Move into non-pushable blocker is blocked
- **GIVEN** a move request contributes Body motion toward a cell occupied by an available external blocker
- **AND** the blocker is not a push entry
- **WHEN** Body motion grid solve runs
- **THEN** no displacement plan is created for that move source
- **AND** the move request is marked terminal with blocked result semantics
- **AND** no downstream push request is created

#### Scenario: Move into pushable blocker creates downstream push
- **GIVEN** a move request contributes Body motion toward a cell occupied by an available pushable blocker
- **WHEN** Body motion grid solve runs
- **THEN** it creates a downstream push request for that blocker or its resolved push subject
- **AND** the current move request is marked terminal as succeeded with `PushRequestCreated` detail or equivalent succeeded outcome
- **AND** the current move request does not wait for the downstream push result

### Requirement: Push Request Consequence
Push requests SHALL produce Body motion input for their push subject. Body motion solve SHALL later create a grid displacement plan or may schedule the next push request when blocked by another pushable target.

#### Scenario: Push into empty cell creates displacement plan
- **GIVEN** a push request has a direction input
- **AND** the resolved push subject target cells are empty of external blockers after Body motion aggregation
- **WHEN** Body motion grid solve runs
- **THEN** it creates a grid displacement consequence plan for the current push request
- **AND** commit may later write `GridPosition` only from the accepted plan

#### Scenario: Push into non-pushable blocker is blocked
- **GIVEN** a push request contributes Body motion toward a cell occupied by an available external blocker
- **AND** the blocker is not a push entry
- **WHEN** Body motion grid solve runs
- **THEN** no displacement plan is created for that push request
- **AND** the push request is marked terminal with blocked result semantics

#### Scenario: Push into pushable blocker creates next push
- **GIVEN** a push request contributes Body motion toward a cell occupied by an available pushable blocker
- **WHEN** Body motion grid solve runs
- **THEN** it creates a next downstream push request
- **AND** the current push request does not wait for that downstream push result
- **AND** already completed upstream requests are not rolled back if the downstream request later fails

### Requirement: Downstream Push Request Deduplication
Ready-tick push propagation SHALL deduplicate equivalent downstream push requests without treating deduplication as Body motion aggregation.

#### Scenario: Equivalent downstream push is deduplicated
- **GIVEN** multiple equivalent downstream push creation attempts target the same ready tick, request type, push subject or entry, direction, and source kind
- **WHEN** Body motion grid solve schedules downstream push requests
- **THEN** only one representative downstream push request is created
- **AND** non-authoritative causality samples may record the merged sources

#### Scenario: Deduplication does not change motion
- **GIVEN** equivalent downstream push creation attempts are deduplicated
- **WHEN** the representative push request is processed
- **THEN** deduplication does not increase movement distance
- **AND** it does not change direction
- **AND** it does not bypass Body motion aggregation, plan arbitration, or commit

#### Scenario: Opposing push is composed only as current tick Body motion input
- **GIVEN** multiple current tick motion sources target the same Body with opposing directions
- **WHEN** Body motion aggregation runs
- **THEN** opposing current tick motion inputs may cancel according to Body motion aggregation rules
- **AND** ready-tick downstream push request deduplication remains separate from that aggregation

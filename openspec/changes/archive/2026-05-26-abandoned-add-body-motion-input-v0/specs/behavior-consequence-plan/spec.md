## MODIFIED Requirements
### Requirement: Behavior Consequence Plan Boundary
Behavior Consequence Plan SHALL be a Service / Behavior stage between request admission / resolver output and commit that turns current tick behavior consequences into non-authoritative plans. Movement-capable behavior SHALL use Body motion input collection before producing final grid displacement plan effects.

#### Scenario: Consequence planning consumes current tick behavior inputs
- **GIVEN** a behavior request has passed request gate and resolver stages
- **WHEN** consequence planning processes current tick behavior work
- **THEN** movement-capable behavior may produce `BodyMotionInput`
- **AND** consequence planning does not require final grid displacement to be produced by the same system that declared the request

#### Scenario: Consequence planning does not write authority facts
- **GIVEN** current tick behavior inputs are collected or resolved into a plan
- **WHEN** consequence planning systems update
- **THEN** the systems do not write `GridPosition`
- **AND** the systems do not write `TreeChild`
- **AND** the systems do not write `GraphEdge`
- **AND** the systems do not write `BodyMember`
- **AND** the systems do not write `PendingDestroy`

#### Scenario: Consequence planning may mark terminal failure
- **GIVEN** a current tick behavior input cannot be resolved into a valid plan
- **WHEN** consequence planning systems update
- **THEN** the original request may receive `BehaviorRequestTerminal`
- **AND** final `BehaviorResult` creation remains the responsibility of request-result lifecycle

## ADDED Requirements
### Requirement: Body Motion Input Collection
Behavior Consequence Plan SHALL support a Body motion input collection step for movement-capable behavior without introducing a separate authority path, EventBus, hidden queue, or generic GE framework.

#### Scenario: Movement requests produce body motion input
- **GIVEN** a move or push request has a resolved rigid body and explicit direction
- **WHEN** Body motion input production runs
- **THEN** it records a current tick motion input keyed by the resolved Body
- **AND** it records source request, direction, strength, source kind, tick, and deterministic ordering data
- **AND** it does not create a final grid displacement plan directly

#### Scenario: Body motion input is not authority
- **GIVEN** a Body motion input exists for Body B in tick T
- **WHEN** later systems inspect authority facts
- **THEN** the input does not replace `GridPosition`, `BodyMember`, Grid spatial index, or relation facts
- **AND** it is not valid as a cross-tick cached movement fact

#### Scenario: Motion input generation does not depend on exclusive motion claim
- **GIVEN** multiple movement sources target the same Body in the same tick
- **WHEN** Body motion input production runs
- **THEN** each eligible source can produce a Body motion input
- **AND** an exclusive `MotionSlot` claim is not the conceptual aggregation point for those inputs

### Requirement: Body Motion Aggregation
Body Motion Aggregation SHALL combine current tick motion inputs for the same Body before grid displacement plans are generated.

#### Scenario: Same direction inputs combine
- **GIVEN** two current tick Body motion inputs target the same Body with the same cardinal direction
- **WHEN** Body motion aggregation runs
- **THEN** the aggregate keeps that direction
- **AND** the aggregate strength represents the combined strength

#### Scenario: Opposing direction inputs cancel
- **GIVEN** two current tick Body motion inputs target the same Body with opposing cardinal directions
- **WHEN** Body motion aggregation runs
- **THEN** their strengths are reduced against each other
- **AND** no grid displacement plan is generated when the resolved strength is zero

#### Scenario: Ambiguous axes are explicit
- **GIVEN** current tick Body motion inputs target the same Body on perpendicular axes
- **WHEN** Body motion aggregation v0 runs
- **THEN** it does not guess a diagonal or arbitrary axis
- **AND** it marks the owning request or aggregate with an explicit unresolved, blocked, or failed outcome

### Requirement: Body Motion Grid Solve
Body Motion Grid Solve SHALL turn aggregated Body motion into existing grid displacement plan effects while preserving plan arbitration and commit boundaries.

#### Scenario: Aggregate moves body into empty target cells
- **GIVEN** a Body motion aggregate has a non-zero cardinal direction
- **AND** every resolved member target cell is empty of available external blockers
- **WHEN** Body motion grid solve runs
- **THEN** it creates a consequence plan with one grid displacement effect per moved member
- **AND** it declares write, occupancy, and move-target conflict keys

#### Scenario: Aggregate blocked by non-pushable blocker
- **GIVEN** a Body motion aggregate target cell contains an available external blocker
- **AND** that blocker is not a push entry
- **WHEN** Body motion grid solve runs
- **THEN** no grid displacement plan is created for that motion
- **AND** the owning request receives blocked terminal semantics

#### Scenario: Aggregate blocked by pushable blocker
- **GIVEN** a Body motion aggregate target cell contains an available pushable blocker
- **WHEN** Body motion grid solve runs
- **THEN** it creates a standard downstream `PushRequest` for a ready tick
- **AND** it does not recursively resolve downstream push displacement in the current request

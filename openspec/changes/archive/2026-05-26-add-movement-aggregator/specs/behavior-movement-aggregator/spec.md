## ADDED Requirements
### Requirement: Movement Aggregator Boundary
Movement Aggregator SHALL be a typed Service / Behavior mechanism for combining current tick movement contributions before final grid displacement plans are generated. It SHALL NOT introduce a generic Channel abstraction, independent Motion layer, EventBus, hidden queue, or authority write path.

#### Scenario: Movement aggregation stays inside Behavior Service
- **GIVEN** current tick behavior requests produce movement contributions
- **WHEN** Movement Aggregator processes those contributions
- **THEN** aggregation runs inside the approved Behavior Service stage chain
- **AND** it does not create a separate Motion stage outside Consequence / Plan boundaries

#### Scenario: Movement aggregation is not a generic channel
- **WHEN** Movement Aggregator is implemented
- **THEN** it is named and scoped as Movement-specific behavior
- **AND** it does not introduce a generic `Channel` abstraction for ability, tag, attribute, movement, and plan conflicts

#### Scenario: Movement aggregation does not write authority facts
- **GIVEN** Movement Aggregator has produced an aggregate result
- **WHEN** authority facts are inspected
- **THEN** Aggregator has not written `GridPosition`
- **AND** it has not written `TreeChild`
- **AND** it has not written `GraphEdge`
- **AND** it has not written `BodyMember`
- **AND** it has not written `PendingDestroy`

### Requirement: Movement Module Folder Boundary
Movement Aggregator SHALL live under the Service / Behavior Consequence boundary as a Movement business submodule. Shared movement contracts and aggregation systems SHALL be separated from concrete Move / Push producer implementation.

#### Scenario: Movement files are under Behavior Consequence Movement
- **WHEN** Movement Aggregator files are implemented
- **THEN** shared movement code is placed under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Movement/Core`
- **AND** Move / Push movement producer code is placed under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Movement/MovePush`
- **AND** no sibling `Service/Behavior/Movement`, `Service/Motion`, `Service/Behavior/Motion`, `Service/Behavior/Channel`, or top-level generic `Service/Behavior/Aggregator` folder is introduced

#### Scenario: Core owns abstraction contracts
- **WHEN** Movement shared components or aggregation systems are implemented
- **THEN** contribution, aggregate, aggregator, solve outcome, and plan build contracts live in `Consequence/Movement/Core`
- **AND** Core code does not depend on concrete Move / Push request type checks
- **AND** future Conveyor, Wind, or GE movement producers can target the same Core contribution contract

#### Scenario: MovePush owns concrete producer behavior
- **WHEN** Move / Push requests are converted into movement contributions
- **THEN** the producer implementation lives in `Consequence/Movement/MovePush`
- **AND** it depends on Movement Core contribution contracts
- **AND** it does not own aggregation, final plan arbitration, or commit behavior

#### Scenario: MovePush request declaration is not Request Core
- **WHEN** Move / Push request type ids, typed push input, dedupe, causality, or request declaration systems are implemented
- **THEN** they live under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/MovePush`
- **AND** they do not live under `Request/Core`
- **AND** they may run in `BehaviorRequestDeclarationSystemGroup` without becoming Movement Core or Consequence Core

#### Scenario: MovePush owns push request creation
- **WHEN** a movement solve outcome says movement is blocked by a pushable blocker
- **THEN** downstream `PushRequest` creation is implemented under `Consequence/Movement/MovePush`
- **AND** Movement Core does not create `PushRequest`
- **AND** Movement Core does not depend on `BehaviorMovePushRequestTypes`

### Requirement: Movement Contribution
Movement-capable behavior SHALL express current tick movement intent or movement effect as explicit non-authoritative movement contributions before final grid displacement plans are generated.

#### Scenario: Move produces contribution
- **GIVEN** a Move request has passed request gate
- **AND** resolver has produced a valid rigid body target and members
- **AND** the request has a supported cardinal direction
- **WHEN** movement contribution production runs
- **THEN** a movement contribution is recorded for the resolved movement subject
- **AND** no final grid displacement plan is created by the producer

#### Scenario: Push produces contribution
- **GIVEN** a Push request reaches its ready tick
- **AND** resolver has produced a valid push subject body and members
- **AND** the request has a supported cardinal direction
- **WHEN** movement contribution production runs
- **THEN** a movement contribution is recorded for the resolved movement subject
- **AND** no final grid displacement plan is created by the producer

#### Scenario: Contribution carries deterministic source data
- **GIVEN** a contribution is recorded
- **WHEN** Movement Aggregator reads it
- **THEN** the contribution exposes source request id, source request entity, movement subject, direction, strength, source kind, tick, priority, and stable sort data or approved equivalents
- **AND** the contribution is not treated as a cross-tick authority fact

#### Scenario: Unsupported diagonal input is explicit
- **GIVEN** a request carries diagonal movement input
- **WHEN** v0 contribution production processes the request
- **THEN** the request receives an explicit unsupported or failed outcome
- **AND** the system does not silently create a diagonal grid displacement plan

### Requirement: Movement Contribution Does Not Depend On Default Motion Claim
Movement contribution production SHALL NOT require default `MotionSlot` or `CurrentGridCell` claim winners. Explicit claims may still be used by behavior types that declare exclusive execution resources.

#### Scenario: Multiple sources can contribute before aggregation
- **GIVEN** two eligible movement-capable requests affect the same movement subject in the same tick
- **AND** neither request declares an explicit exclusive movement resource
- **WHEN** claim candidate and claim arbitration stages run
- **THEN** neither request is rejected solely due to default `MotionSlot` or `CurrentGridCell`
- **AND** both requests may later produce movement contributions

#### Scenario: Explicit action claim still applies
- **GIVEN** a movement-capable request also declares an explicit `ActionSlot` or other approved exclusive execution resource
- **WHEN** claim arbitration runs
- **THEN** that explicit resource may still accept or reject the request
- **AND** a rejected request does not produce a movement contribution

### Requirement: Movement Aggregation V0 Rules
Movement Aggregator v0 SHALL combine current tick cardinal contributions for the same movement subject deterministically and SHALL produce at most one aggregate result per movement subject per tick.

#### Scenario: Same direction contributions combine
- **GIVEN** two current tick movement contributions target the same movement subject with the same cardinal direction
- **WHEN** Movement Aggregator runs
- **THEN** the aggregate keeps that direction
- **AND** aggregate strength reflects the combined strength

#### Scenario: Opposing contributions cancel
- **GIVEN** current tick movement contributions target the same movement subject with opposing cardinal directions
- **WHEN** Movement Aggregator runs
- **THEN** opposing strengths are reduced against each other
- **AND** no grid displacement plan is generated when the resolved strength is zero

#### Scenario: Perpendicular contributions are unresolved
- **GIVEN** current tick movement contributions target the same movement subject on perpendicular axes
- **WHEN** Movement Aggregator v0 runs
- **THEN** it does not guess a diagonal direction
- **AND** it does not select a winner by ECS query order
- **AND** affected requests receive an explicit unresolved, blocked, rejected, or failed outcome

#### Scenario: One aggregate per subject per tick
- **GIVEN** multiple contributions target the same movement subject in tick T
- **WHEN** Movement Aggregator finishes
- **THEN** at most one aggregate result exists for that movement subject and tick

### Requirement: Movement Solve Outcome
Movement Core SHALL turn a non-zero Movement aggregate into an abstract solve outcome before any Move / Push-specific follow-up is executed.

#### Scenario: Aggregate can move into empty target cells
- **GIVEN** a Movement aggregate has a non-zero cardinal direction
- **AND** every moved member has `GridPosition`
- **AND** every target cell is empty of available external blockers
- **WHEN** movement solve runs
- **THEN** it creates a `CanMove` outcome or approved equivalent
- **AND** it does not directly write `GridPosition`

#### Scenario: Aggregate ignores own old cells
- **GIVEN** a Movement aggregate moves a multi-member body
- **AND** one member's target cell is another member's old cell
- **WHEN** movement solve checks blockers
- **THEN** that own old cell occupancy does not block the aggregate

#### Scenario: Aggregate blocked by non-pushable blocker
- **GIVEN** a Movement aggregate target cell contains an available external blocker
- **AND** that blocker is not pushable
- **WHEN** movement solve runs
- **THEN** it creates a `BlockedByObstacle` outcome or approved equivalent
- **AND** no grid displacement plan is created for that aggregate
- **AND** affected source requests receive blocked terminal semantics through the request lifecycle path

#### Scenario: Aggregate blocked by pushable blocker
- **GIVEN** a Movement aggregate target cell contains an available pushable blocker
- **WHEN** movement solve runs
- **THEN** it creates a `BlockedByPushable` outcome or approved equivalent
- **AND** Movement Core does not create a downstream `PushRequest`
- **AND** Movement Core does not mark the source request as `PushRequestCreated`

### Requirement: Movement Plan Build
Movement Core SHALL turn `CanMove` solve outcomes into existing `GridDisplacement` consequence plan data without owning Move / Push-specific follow-up behavior.

#### Scenario: CanMove outcome builds displacement plan
- **GIVEN** a Movement solve outcome permits movement
- **WHEN** Movement plan build runs
- **THEN** it creates one `BehaviorConsequencePlan` with `GridDisplacement` kind
- **AND** it creates one `BehaviorGridDisplacementEffect` per moved member
- **AND** it declares write, occupancy, and move-target conflict keys

#### Scenario: Pushable outcome is not plan build
- **GIVEN** a Movement solve outcome is blocked by a pushable blocker
- **WHEN** Movement plan build runs
- **THEN** it does not create a `GridDisplacement` plan for the blocked movement
- **AND** it does not create a downstream `PushRequest`

### Requirement: Movement Aggregator Uses Existing Plan Arbitration And Commit
Movement Aggregator SHALL hand final movement plans to existing Plan Arbitration and Commit instead of creating a new movement-specific submission or write path.

#### Scenario: Final displacement still uses plan arbitration
- **GIVEN** Movement plan build creates a `GridDisplacement` consequence plan
- **WHEN** other final plans exist in the same tick
- **THEN** existing Plan Arbitration decides final plan conflicts using conflict keys, priority, stable sort data, request id, and plan id
- **AND** Movement Aggregator does not bypass Plan Arbitration

#### Scenario: Commit remains the only grid write
- **GIVEN** a Movement-generated displacement plan is accepted
- **WHEN** Commit runs during a Commit-authorized tick
- **THEN** Commit writes `GridPosition`
- **AND** Movement Aggregator does not write `GridPosition` directly

#### Scenario: Plan arbitration does not merge movement inputs
- **GIVEN** multiple movement contributions exist for the same movement subject
- **WHEN** Plan Arbitration runs
- **THEN** those contributions have already been aggregated or terminaled
- **AND** Plan Arbitration only evaluates final plan conflict keys

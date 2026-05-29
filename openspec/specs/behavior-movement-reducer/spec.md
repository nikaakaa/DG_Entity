# behavior-movement-reducer Specification

## Purpose
记录当前 Movement Contribution Reducer 的边界：它只在 Service / Behavior 的 Consequence Resolve 内归约同 tick movement contribution，不是 GE / GAS Aggregator，也不是独立 Motion 层。
## Requirements
### Requirement: Movement Contribution Reducer Boundary
Movement Contribution Reducer SHALL be a typed Service / Behavior mechanism for combining current tick movement contributions before final grid displacement plans are generated. It SHALL NOT introduce a generic Channel abstraction, independent Motion layer, EventBus, hidden queue, authority write path, or GE / Attribute / Tag Aggregator.

#### Scenario: Movement reduction stays inside Behavior Service
- **GIVEN** current tick behavior requests produce movement contributions
- **WHEN** Movement Contribution Reducer processes those contributions
- **THEN** reduction runs inside the approved Behavior Service stage chain
- **AND** it does not create a separate Motion stage outside Consequence / Plan boundaries

#### Scenario: Movement reduction is not a generic channel
- **WHEN** Movement Contribution Reducer is implemented
- **THEN** it is named and scoped as Movement-specific behavior
- **AND** it does not introduce a generic `Channel` abstraction for ability, tag, attribute, movement, and plan conflicts

#### Scenario: Movement reduction is not a GE aggregator
- **WHEN** current Movement code, tests, Path docs, Goal docs, or current OpenSpec specs describe same-tick movement contribution reduction
- **THEN** they use Reducer / Reduction terminology
- **AND** they do not call the current movement reducer a Movement Aggregator, Attribute Aggregator, Tag Aggregator, GE Aggregator, or generic Aggregator

#### Scenario: Movement reduction does not write authority facts
- **GIVEN** Movement Contribution Reducer has produced a reduction result
- **WHEN** authority facts are inspected
- **THEN** Reducer has not written `GridPosition`
- **AND** it has not written `TreeChild`
- **AND** it has not written `GraphEdge`
- **AND** it has not written `BodyMember`
- **AND** it has not written `PendingDestroy`

### Requirement: Movement Module Folder Boundary
Movement Contribution Reducer SHALL live under the Behavior Modules folder as a Movement behavior family. Shared movement contribution and reduction contracts SHALL live under `Modules/Movement/Core`, grid-body movement solve and plan build implementation SHALL live under `Modules/Movement/Grid`, and concrete Move / Push adapters SHALL live under `Modules/Movement/MovePush`.

#### Scenario: Movement files are under Behavior Modules
- **WHEN** Movement Contribution Reducer code is inspected
- **THEN** shared movement code is placed under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core`
- **AND** grid-body movement solve and plan build code is placed under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid`
- **AND** Move / Push adapter code is placed under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush`

#### Scenario: Core owns movement abstraction contracts
- **WHEN** movement contribution or aggregation contracts are implemented
- **THEN** contribution, reduction, reducer, and abstract outcome contracts live in `Modules/Movement/Core`
- **AND** Core does not depend on MovePush request type ids, PushRequest input, dedupe, causality, or `PushRequestCreated`

#### Scenario: Grid owns grid movement implementation
- **WHEN** movement solve reads `BodyMember`, `GridPosition`, or `GridSpatialIndex`
- **THEN** that solve / plan build implementation lives under `Modules/Movement/Grid`
- **AND** it is not presented as a universal behavior abstraction

#### Scenario: MovePush owns concrete producer behavior
- **WHEN** Move / Push request setup, contribution production, or pushable outcome handling is implemented
- **THEN** the implementation lives under `Modules/Movement/MovePush`
- **AND** it may depend on Movement Core contracts and shared Pipeline contracts
- **AND** it does not create a private pipeline, private Commit, or private ResultLifecycle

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
- **WHEN** Movement Contribution Reducer reads it
- **THEN** the contribution exposes source request id, source request entity, movement subject, direction, strength, source kind, tick, priority, and stable sort data or approved equivalents
- **AND** the contribution is not treated as a cross-tick authority fact

#### Scenario: Unsupported diagonal input is explicit
- **GIVEN** a request carries diagonal movement input
- **WHEN** v0 contribution production processes the request
- **THEN** the request receives an explicit unsupported or failed outcome
- **AND** the system does not silently create a diagonal grid displacement plan

### Requirement: Movement Contribution Does Not Depend On Default Motion Claim
Movement contribution production SHALL NOT require default `MotionSlot` or `CurrentGridCell` claim winners. Explicit claims may still be used by behavior types that declare exclusive execution resources.

#### Scenario: Multiple sources can contribute before reduction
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

### Requirement: Movement Reduction V0 Rules
Movement Contribution Reducer v0 SHALL combine current tick cardinal contributions for the same movement subject deterministically and SHALL produce at most one reduction result per movement subject per tick.

#### Scenario: Same direction contributions combine
- **GIVEN** two current tick movement contributions target the same movement subject with the same cardinal direction
- **WHEN** Movement Contribution Reducer runs
- **THEN** the reduction keeps that direction
- **AND** reduction strength reflects the combined strength

#### Scenario: Opposing contributions cancel
- **GIVEN** current tick movement contributions target the same movement subject with opposing cardinal directions
- **WHEN** Movement Contribution Reducer runs
- **THEN** opposing strengths are reduced against each other
- **AND** no grid displacement plan is generated when the resolved strength is zero

#### Scenario: Perpendicular contributions are unresolved
- **GIVEN** current tick movement contributions target the same movement subject on perpendicular axes
- **WHEN** Movement Contribution Reducer v0 runs
- **THEN** it does not guess a diagonal direction
- **AND** it does not select a winner by ECS query order
- **AND** affected requests receive an explicit unresolved, blocked, rejected, or failed outcome

#### Scenario: One reduction per subject per tick
- **GIVEN** multiple contributions target the same movement subject in tick T
- **WHEN** Movement Contribution Reducer finishes
- **THEN** at most one reduction result exists for that movement subject and tick

### Requirement: Movement Solve Outcome
Movement Core SHALL turn a non-zero Movement reduction into an abstract solve outcome before any Move / Push-specific follow-up is executed.

#### Scenario: Reduction can move into empty target cells
- **GIVEN** a Movement reduction has a non-zero cardinal direction
- **AND** every moved member has `GridPosition`
- **AND** every target cell is empty of available external blockers
- **WHEN** movement solve runs
- **THEN** it creates a `CanMove` outcome or approved equivalent
- **AND** it does not directly write `GridPosition`

#### Scenario: Reduction ignores own old cells
- **GIVEN** a Movement reduction moves a multi-member body
- **AND** one member's target cell is another member's old cell
- **WHEN** movement solve checks blockers
- **THEN** that own old cell occupancy does not block the reduction

#### Scenario: Reduction blocked by non-pushable blocker
- **GIVEN** a Movement reduction target cell contains an available external blocker
- **AND** that blocker is not pushable
- **WHEN** movement solve runs
- **THEN** it creates a `BlockedByObstacle` outcome or approved equivalent
- **AND** no grid displacement plan is created for that reduction
- **AND** affected source requests receive blocked terminal semantics through the request lifecycle path

#### Scenario: Reduction blocked by pushable blocker
- **GIVEN** a Movement reduction target cell contains an available pushable blocker
- **WHEN** movement solve runs
- **THEN** it creates a `BlockedByPushable` outcome or approved equivalent
- **AND** Movement Core does not create a downstream `PushRequest`
- **AND** Movement Core does not mark the source request as `PushRequestCreated`

### Requirement: Movement Plan Build
Movement plan build SHALL convert `CanMove` movement outcomes into final grid displacement plans without marking associated source requests successful before Plan Arbitration and Commit have completed. The plan context SHALL record which source requests contributed to the final plan so downstream Plan Arbitration and Commit can propagate consistent terminal semantics.

#### Scenario: CanMove outcome builds displacement plan
- **WHEN** Movement Core produces a `CanMove` outcome
- **THEN** Movement plan build creates one `BehaviorConsequencePlan` with `GridDisplacement` kind
- **AND** it creates one `BehaviorGridDisplacementEffect` per moved member
- **AND** it creates plan conflict keys for final Plan Arbitration
- **AND** it records all source requests associated with the movement reduction as plan source associations

#### Scenario: Non-representative sources are not completed during plan build
- **GIVEN** a movement reduction contains multiple source requests
- **WHEN** Movement plan build creates the final grid displacement plan
- **THEN** non-representative source requests are not marked `Succeeded` during plan build
- **AND** their final terminal state is left to Plan Arbitration or Commit propagation

#### Scenario: Pushable outcome is not plan build
- **WHEN** Movement Core produces a `BlockedByPushable` outcome
- **THEN** Movement plan build does not create a final grid displacement plan
- **AND** MovePush-specific handling remains responsible for creating any downstream `PushRequest`

### Requirement: Movement Contribution Reducer Uses Existing Plan Arbitration And Commit
Movement Contribution Reducer SHALL hand final movement plans to existing Plan Arbitration and Commit instead of creating a new movement-specific submission or write path. Final success, rejection, or failure of source requests associated with a movement plan SHALL follow the accepted plan and commit outcome.

#### Scenario: Final displacement still uses plan arbitration
- **GIVEN** Movement Contribution Reducer produced a final grid displacement plan
- **WHEN** another final plan conflicts on write target or target cell
- **THEN** existing Plan Arbitration chooses the winner from final plan conflict keys
- **AND** Movement Contribution Reducer does not choose between final write conflicts

#### Scenario: Commit remains the only grid write
- **WHEN** Commit runs during a Commit-authorized tick
- **THEN** Commit writes `GridPosition`
- **AND** Movement Contribution Reducer, Movement solve, and Movement plan build do not write `GridPosition`

#### Scenario: Source results follow final plan outcome
- **GIVEN** a movement reduction produced one final plan from multiple source requests
- **WHEN** that plan is accepted and committed successfully
- **THEN** all non-terminal associated source requests receive succeeded terminal semantics through the request lifecycle path
- **AND** no associated source request is marked successful before final plan success is known

#### Scenario: Plan arbitration does not merge movement inputs
- **WHEN** multiple movement contributions affect the same movement subject before final plan creation
- **THEN** Movement Contribution Reducer handles contribution merge or cancellation
- **AND** Plan Arbitration only sees final plans and their conflict keys

### Requirement: Movement Contribution Reducer Determinism
Movement Contribution Reducer SHALL reduce cardinal same-body, same-tick movement contributions deterministically and produce at most one reduction result for that body and tick.

#### Scenario: Same direction contributions reduce into one movement
- **GIVEN** two current tick movement contributions for the same body point in the same cardinal direction
- **WHEN** Movement Contribution Reducer runs
- **THEN** it produces one non-zero movement reduction for that body and tick
- **AND** source requests remain associated with the reduction for later plan, terminal, or commit propagation

#### Scenario: Opposing contributions neutralize
- **GIVEN** current tick movement contributions for the same body cancel each other to zero
- **WHEN** Movement Contribution Reducer runs
- **THEN** it produces no final movement plan
- **AND** affected source requests receive terminal state with detail equivalent to `MovementNeutralized`

#### Scenario: Perpendicular contributions are unresolved
- **GIVEN** current tick movement contributions for the same body include both horizontal and vertical cardinal axes
- **WHEN** Movement Contribution Reducer v0 runs
- **THEN** it does not pick a winner by ECS query order
- **AND** it does not synthesize diagonal movement
- **AND** affected source requests receive terminal state with detail equivalent to `MovementUnresolved`

### Requirement: Movement Contribution Reducer Uses Existing Plan And Commit
Movement Contribution Reducer SHALL hand reducible movement outcomes to existing movement solve, plan build, Plan Arbitration, and Commit instead of creating a movement-specific submission or write path.

#### Scenario: CanMove outcome enters final plan path
- **GIVEN** a movement reduction can move after solve reads current body and grid facts
- **WHEN** Movement plan build runs
- **THEN** it creates standard `BehaviorConsequencePlan`, `BehaviorGridDisplacementEffect`, and `BehaviorPlanConflictKey`
- **AND** Plan Arbitration remains responsible for final plan acceptance
- **AND** Commit remains responsible for writing `GridPosition`

#### Scenario: Pushable blocker remains MovePush-specific
- **GIVEN** movement solve reports a pushable blocker
- **WHEN** Movement Contribution Reducer and Movement Core finish
- **THEN** Movement Core does not create `PushRequest`
- **AND** the approved MovePush handler may create a ready tick downstream `PushRequest`
- **AND** the downstream request still uses the standard behavior pipeline

### Requirement: Movement Reducer Terminal Debt Is Explicit
Movement Contribution Reducer v0 MAY terminal Neutralized and Unresolved source requests as part of reduction, but this SHALL be documented as a temporary mixed responsibility rather than a new lifecycle owner.

#### Scenario: Neutralized terminal still uses request-result lifecycle
- **GIVEN** reducer v0 marks a neutralized source request terminal
- **WHEN** final result emission occurs
- **THEN** `BehaviorRequestResultLifecycleSystem` remains responsible for creating `BehaviorResult`
- **AND** reducer does not create `BehaviorResult` directly

#### Scenario: Future terminal split requires approval
- **WHEN** a future implementation wants reducer to only output reduction data and move terminal decisions elsewhere
- **THEN** it requires a separate approved change such as `MovementOutcomeTerminalSystem`
- **AND** that change must preserve request-result lifecycle ownership

### Requirement: Movement Reducer Naming Does Not Reserve GE Aggregator
Runtime code, tests, specs, and Path docs SHALL use reducer / reduction naming for current movement contribution reduction and SHALL reserve Aggregator naming for future approved GE / Attribute / Tag aggregation concepts.

#### Scenario: Current movement code uses reducer naming
- **WHEN** current movement reduction code is inspected after implementation
- **THEN** the primary system name uses `MovementContributionReducer`
- **AND** current movement reduction data uses reduction naming or has documented compatibility debt
- **AND** current movement docs do not describe the mechanism as a GE / GAS Aggregator

#### Scenario: Future GE can define its own aggregation
- **WHEN** a future GE / Attribute / Tag change needs Aggregator semantics
- **THEN** it defines those semantics in its own OpenSpec change
- **AND** it does not inherit authority or lifecycle behavior from Movement Contribution Reducer by name collision

### Requirement: Movement Hot Path Uses Collect Decide Apply

Movement Reducer, Movement Solve, and Movement Plan Build SHALL expose their hot-path logic through collect / decide / apply boundaries. Collect stages MAY read ECS facts and derived views, decide stages SHALL operate on unmanaged snapshots without `EntityManager`, and apply stages SHALL remain responsible for ECS buffer/component writes, terminal markers, and Trace.

#### Scenario: Reduction decision is ECS-free
- **GIVEN** collect stage has produced current tick movement contribution snapshots for one movement subject
- **WHEN** Movement reduction decision runs
- **THEN** it produces reduction status, direction, strength, representative request, and source associations from the snapshots
- **AND** it does not access `EntityManager`, DynamicBuffer, managed systems, GE views, or Presentation state

#### Scenario: Solve decision is ECS-free
- **GIVEN** collect stage has produced movement reduction, body member cell snapshots, blocker snapshots, and movement capability snapshots
- **WHEN** Movement solve decision runs
- **THEN** it produces `CanMove`, `BlockedByObstacle`, `BlockedByPushable`, `Neutralized`, `Unresolved`, or `Invalid` outcome data
- **AND** it does not access `EntityManager`, `GridSpatialIndexBuildSystem`, `OwnedGameplayTag`, `PushableTag`, or DynamicBuffer

#### Scenario: Plan draft is ECS-free
- **GIVEN** collect stage has produced a `CanMove` outcome and member cell snapshots
- **WHEN** Movement plan draft building runs
- **THEN** it produces moved member from/to cells and source association data
- **AND** it does not write `BehaviorConsequencePlan`, `BehaviorGridDisplacementEffect`, `BehaviorPlanConflictKey`, `BehaviorConsequencePlanSource`, terminal markers, or Trace

#### Scenario: Apply stage owns side effects
- **WHEN** reduction, solve, or plan draft output must affect ECS state
- **THEN** the system apply stage writes buffers, components, terminal markers, and Trace through existing helpers
- **AND** the decide stage remains side-effect free

### Requirement: Movement Hot Path Is Burst-friendly Without Becoming A New Motion Layer

Movement hot-path refactors SHALL make reduction, solve, and plan draft logic suitable for Burst-friendly execution while preserving current Movement-specific module ownership. The refactor SHALL NOT introduce a generic Channel abstraction, independent Motion layer, hidden queue, or alternate authority write path.

#### Scenario: Burst-friendly decision keeps Movement scope
- **WHEN** Burst-friendly deciders or jobs are added for Movement
- **THEN** they are named and scoped as Movement reduction, Movement solve, or Movement plan draft logic
- **AND** they are not presented as a generic GE / Attribute / Tag aggregator

#### Scenario: Commit remains authority writer
- **WHEN** a Burst-friendly Movement decision produces a movable outcome
- **THEN** it still reaches GridPosition authority only through existing plan, arbitration, and Commit stages
- **AND** no job or decider writes `GridPosition`, `GraphEdge`, `BodyMember`, `BodySourceTag<TScope>`, `PendingDestroy`, or `BehaviorResult`

#### Scenario: Movement semantics are sampled before decide
- **GIVEN** Movement uses `MovementCapabilityQuery` to read `PushableTag` or GE-derived `OwnedGameplayTag`
- **WHEN** Movement solve decision runs
- **THEN** the decision receives only sampled movement semantics such as pushable and translation locked flags
- **AND** it does not compare concrete GE spec ids or read GE buffers directly


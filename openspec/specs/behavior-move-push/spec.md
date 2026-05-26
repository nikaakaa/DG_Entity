# behavior-move-push Specification

## Purpose
TBD - created by archiving change add-ready-tick-move-push-v1. Update Purpose after archive.
## Requirements
### Requirement: Ready Tick Move Push Boundary
Behavior Move / Push v1 SHALL implement push propagation as ready-tick downstream behavior requests across ticks rather than as an atomic same-request push chain. Move / Push same-tick movement SHALL be represented as Movement contributions, resolved by Movement Contribution Reducer / Movement Core solve into abstract outcomes, and converted to downstream PushRequest only by MovePush-specific handling.

#### Scenario: Push propagation creates a downstream request
- **GIVEN** Movement Core has produced a `BlockedByPushable` outcome for a Move or Push source
- **WHEN** MovePush blocked-by-pushable handling processes the outcome
- **THEN** it creates a downstream `PushRequest` for a ready tick
- **AND** it does not recursively resolve the downstream push inside the current request

#### Scenario: Downstream push uses standard behavior pipeline
- **GIVEN** a downstream `PushRequest` reaches its ready tick
- **WHEN** request gate and following behavior stages run
- **THEN** it is processed as a standard `BehaviorRequest`
- **AND** it must pass through resolver, optional explicit claim arbitration, Movement contribution, Movement Contribution Reducer, Movement Core solve, plan arbitration, commit, and result lifecycle before writing any authoritative facts

#### Scenario: No independent motion queue is introduced
- **WHEN** Movement Contribution Reducer is implemented for Move / Push
- **THEN** it does not introduce an independent Motion layer
- **AND** it does not introduce an EventBus
- **AND** it does not provide a commit bypass for downstream push movement
- **AND** it does not introduce a request holding path separate from `BehaviorRequest`

### Requirement: Move Request Consequence
Move requests SHALL produce Movement contributions for one-step grid movement. Movement Contribution Reducer and Movement Core solve SHALL later create a grid displacement plan or abstract outcome; MovePush-specific handling SHALL create ready-tick downstream PushRequest only from pushable outcomes.

#### Scenario: Move into empty cell creates displacement plan
- **GIVEN** a Move request has resolved its target rigid body
- **AND** it produced a supported Movement contribution
- **AND** Movement Contribution Reducer produced a non-zero reduction
- **AND** its target grid cells are empty
- **WHEN** Movement plan build runs from a `CanMove` outcome
- **THEN** the reduction produces a grid displacement consequence plan
- **AND** commit later writes `GridPosition` only if the plan is accepted

#### Scenario: Move into non-pushable blocker is blocked
- **GIVEN** a Move request contribution resolves to a reduction that would enter a cell occupied by a non-pushable blocker
- **WHEN** Movement Core solve runs
- **THEN** no displacement plan is generated for that move
- **AND** affected Move request sources are marked blocked through the standard request lifecycle path

#### Scenario: Move into pushable blocker creates downstream push
- **GIVEN** a Move request contribution resolves to a reduction that would enter a cell occupied by a pushable blocker
- **WHEN** Movement Core solve and MovePush blocked-by-pushable handling run
- **THEN** Movement Core produces a pushable-blocked outcome
- **AND** MovePush handling creates a downstream Push request with ready tick metadata
- **AND** the source Move request does not directly write the downstream displacement

#### Scenario: Move is not pre-empted by default motion claim
- **GIVEN** two Move requests resolve to the same body or target cell in the same tick
- **WHEN** claim candidate and claim arbitration stages run
- **THEN** they are not rejected solely by default `MotionSlot` or `CurrentGridCell` candidates
- **AND** same-subject movement inputs are resolved by Movement Contribution Reducer before final plan arbitration

### Requirement: Push Request Consequence
Push requests SHALL produce Movement contributions for their push subject. Movement Contribution Reducer and Movement Core solve SHALL later create a grid displacement plan or abstract outcome; MovePush-specific handling SHALL create next ready-tick downstream PushRequest only from pushable outcomes.

#### Scenario: Push into empty cell creates displacement plan
- **GIVEN** a ready Push request has resolved its push subject body
- **AND** it produced a supported Movement contribution
- **AND** Movement Contribution Reducer produced a non-zero reduction
- **AND** the target cells are empty
- **WHEN** Movement plan build runs from a `CanMove` outcome
- **THEN** it produces a grid displacement consequence plan for the push subject
- **AND** commit later writes `GridPosition` only if the plan is accepted

#### Scenario: Push into non-pushable blocker is blocked
- **GIVEN** a Push request contribution resolves to a reduction that would move into a non-pushable blocker
- **WHEN** Movement Core solve runs
- **THEN** no displacement plan is generated
- **AND** affected Push request sources are marked blocked through the standard lifecycle path

#### Scenario: Push into pushable blocker creates next push
- **GIVEN** a Push request contribution resolves to a reduction that would move into another pushable blocker
- **WHEN** Movement Core solve and MovePush blocked-by-pushable handling run
- **THEN** Movement Core produces a pushable-blocked outcome
- **AND** MovePush handling creates the next downstream Push request with ready tick metadata
- **AND** it does not store the next push displacement in the current request plan

#### Scenario: Push is not pre-empted by default motion claim
- **GIVEN** multiple Push-producing sources affect the same body or cell in the same tick
- **WHEN** claim candidate and claim arbitration stages run
- **THEN** they are not rejected solely by default `MotionSlot` or `CurrentGridCell` candidates
- **AND** same-subject movement inputs are resolved by Movement Contribution Reducer before final plan arbitration

### Requirement: Downstream Push Request Timing
Downstream push requests SHALL be standard `BehaviorRequest` entities with an explicit ready tick and SHALL be re-evaluated against the authority facts that exist when the request runs.

#### Scenario: Downstream push waits until ready tick
- **GIVEN** a downstream push request is created with ready tick T
- **WHEN** behavior service stages run before T
- **THEN** request gate prevents the downstream push request from entering declaration, resolver, claim, consequence, plan, and commit stages

#### Scenario: Downstream push re-reads current facts
- **GIVEN** a downstream push request was created at tick N
- **AND** its target or target cell changed before the ready tick
- **WHEN** the downstream push request is processed
- **THEN** resolver and consequence resolve use the current authority facts
- **AND** they do not rely on cached blocker or position data from tick N

#### Scenario: Default cost is one tick
- **GIVEN** move or push consequence resolve schedules a downstream push request in v1
- **WHEN** no explicit push cost configuration exists
- **THEN** the downstream request ready tick is current tick plus one

### Requirement: Downstream Push Request Deduplication
Ready-tick push propagation SHALL deduplicate equivalent downstream push requests without treating dedupe as same-tick Movement reduction.

#### Scenario: Equivalent downstream push is deduplicated
- **GIVEN** multiple equivalent downstream push creation attempts target the same ready tick, request type, push subject or entry, direction, and source kind
- **WHEN** MovePush blocked-by-pushable handling schedules downstream push requests
- **THEN** only one representative downstream push request is created
- **AND** non-authoritative causality samples may record the merged sources

#### Scenario: Deduplication does not change motion
- **GIVEN** equivalent downstream push creation attempts are deduplicated
- **WHEN** the representative push request is processed
- **THEN** deduplication does not increase movement distance
- **AND** it does not change direction
- **AND** it does not bypass Movement Contribution Reducer, claim arbitration, plan arbitration, or commit

#### Scenario: Opposing push is composed only as same-tick Movement contributions
- **GIVEN** two ready-tick downstream push creation attempts target the same subject with opposing directions
- **WHEN** they are merely being deduplicated for future ready tick execution
- **THEN** they are not reduced to a zero vector by downstream request deduplication
- **AND** once those requests are eligible in the same tick, their Movement contributions may be resolved by Movement Contribution Reducer

### Requirement: Move Push Uses Domain Facts
Move / Push v1 SHALL read pushability and grid occupancy as domain facts while keeping move / push business rules in Service / Behavior.

#### Scenario: Pushability is a domain fact
- **GIVEN** a blocker has the approved pushable fact such as `PushableTag`
- **WHEN** move or push consequence resolve evaluates a blocked target cell
- **THEN** it may treat that blocker as a push entry
- **AND** it does not make Grid or Relation modules decide push behavior

#### Scenario: Movement rules stay in Service Behavior
- **WHEN** move / push business logic determines blocked, downstream-request, or plan outcomes
- **THEN** that logic lives in Service / Behavior consequence or request stages
- **AND** Domain Grid remains responsible only for grid facts and spatial index data
- **AND** Commit remains responsible for authoritative `GridPosition` writes

### Requirement: Data Oriented Move Push Implementation
Move / Push v1 SHALL express cross-tick behavior through ECS data components and existing behavior stage systems rather than through object-oriented controller calls or hidden queues.

#### Scenario: Cross tick push is data driven
- **GIVEN** move or push consequence resolve needs to produce downstream push
- **WHEN** it schedules the downstream work
- **THEN** it creates a standard `BehaviorRequest` with data components for request type, ready tick, direction, source, causality, and dedupe identity
- **AND** no controller method directly invokes downstream push resolution

#### Scenario: Stage systems consume data
- **GIVEN** a downstream push request exists
- **WHEN** behavior service stages run
- **THEN** request gate, declaration, resolver, claim, consequence, plan arbitration, commit, and result lifecycle systems consume explicit ECS components
- **AND** they do not read hidden singleton queues or object-local pending state for push propagation

### Requirement: Player Input Enters Move Push Through Standard Move Request
Move / Push debugging SHALL accept player direction input only by creating standard Move behavior requests from an approved ability/player control source. Player input SHALL NOT create a second movement path.

#### Scenario: Player source creates move requests
- **GIVEN** one or more `PlayerControllerBodySource` components point at valid movable source entities
- **AND** Debug PlayerControl receives a cardinal direction
- **WHEN** the input bridge submits movement
- **THEN** it creates a `BehaviorRequest(Move)` with `MoveDirection` for each valid controlled source
- **AND** each request continues through Move / Push declaration, resolver, Movement Contribution Reducer, Plan Arbitration, Commit, and result lifecycle

#### Scenario: Player input does not bypass push handling
- **GIVEN** the controlled source attempts to move into a pushable blocker
- **WHEN** the standard Move request reaches Movement Solve
- **THEN** `BlockedByPushable` is handled by the existing MovePush handler
- **AND** the input bridge itself does not create `PushRequest`

#### Scenario: Player input does not write movement facts
- **WHEN** the player input bridge handles direction input
- **THEN** it does not write `GridPosition`
- **AND** it does not write `BehaviorMovementContribution`
- **AND** it does not write `BehaviorConsequencePlan`
- **AND** it does not write `BehaviorGridDisplacementEffect`

### Requirement: MovePush Request Declaration Boundary
Move / Push request type identity, typed push request input, downstream push dedupe metadata, causality metadata, and request declaration systems SHALL be implemented as MovePush-specific request modules, not as Behavior Request Core contracts.

#### Scenario: MovePush request contracts are concrete
- **WHEN** MovePush request type ids or push propagation input components are implemented
- **THEN** they live under `Service/Behavior/Request/MovePush`
- **AND** `Service/Behavior/Request/Core` remains limited to generic request envelope and request-stage filter contracts

#### Scenario: MovePush declaration remains request-stage only
- **WHEN** Move / Push declaration systems process an eligible request
- **THEN** they may add `BehaviorRequestDeclaration`, typed movement input, resolver declarations, and request policy data
- **AND** they do not create Movement contributions
- **AND** they do not create final consequence plans
- **AND** they do not create downstream push requests
- **AND** they do not write authoritative world facts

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
Move requests SHALL resolve movement consequences through the standard resolver, Movement Contribution Reducer, movement solve, consequence plan, plan arbitration, commit, and result lifecycle path. Move requests SHALL NOT require default `MotionSlot` or `CurrentGridCell` claim candidates to express grid displacement conflicts.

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
- **AND** any grid displacement conflict is resolved later by movement reduction and plan conflict keys

### Requirement: Push Request Consequence
Push requests SHALL resolve movement consequences through the standard resolver, Movement Contribution Reducer, movement solve, consequence plan, plan arbitration, commit, and result lifecycle path. Push requests SHALL NOT require default `MotionSlot` or `CurrentGridCell` claim candidates to express grid displacement conflicts.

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
- **AND** current v1 resolves same-body movement inputs through Movement Contribution Reducer before final grid displacement conflicts reach plan arbitration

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

Move / Push SHALL read grid occupancy and resolved Body facts from Domain, while reading pushability and movement lock semantics through an approved Movement semantic query. During migration the query MAY read legacy `PushableTag`, but long-term gameplay pushability SHOULD be expressed by gameplay tags such as `Movement.Pushable`. Legacy pushability SHALL NOT be treated as a generic Ability fact.

#### Scenario: Pushability is read through movement semantics
- **GIVEN** a blocker has either legacy `PushableTag` or owned gameplay tag `Movement.Pushable`
- **WHEN** move or push consequence resolve evaluates a blocked target cell
- **THEN** Movement semantic query may treat that blocker as a push entry
- **AND** MovePush systems do not compare concrete GE spec ids
- **AND** Grid and Relation modules do not decide push behavior

#### Scenario: Movement rules stay in Service Behavior
- **WHEN** move / push business logic determines blocked, downstream-request, or plan outcomes
- **THEN** that logic lives in Service / Behavior consequence or request stages
- **AND** Domain Grid remains responsible only for grid facts and spatial index data
- **AND** Commit remains responsible for authoritative `GridPosition` writes

#### Scenario: Translation lock blocks whole rigid body
- **GIVEN** a `Body<RigidBodyScopeTag>` contains members A and B
- **AND** member B has owned gameplay tag `Movement.TranslationLocked`
- **WHEN** Movement semantic query evaluates whether the body can translate
- **THEN** it returns blocked for the whole rigid body in v1
- **AND** it does not remove B from the Body
- **AND** it does not revoke `BodySourceTag<RigidBodyScopeTag>`

#### Scenario: PushableTag is compatibility only
- **WHEN** runtime files are inspected for direct `PushableTag` reads in Move / Push behavior
- **THEN** the compatibility read is localized to `MovementCapabilityQuery` or an equivalent Movement semantic query
- **AND** MovePush request declaration, reducer, solve, and handler systems do not each duplicate their own legacy pushable checks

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

### Requirement: MovePush Request Declaration Boundary
Move / Push request type identity, typed push request input, downstream push dedupe metadata, causality metadata, and request declaration systems SHALL be implemented as MovePush-specific request modules, not as Behavior Request Core contracts. MovePush declaration MAY use shared non-authoritative resolver contract writers for common resolver marker setup, but concrete MovePush request ids and typed movement input SHALL remain in the MovePush module.

#### Scenario: MovePush request contracts are concrete
- **WHEN** MovePush request type ids or push propagation input components are implemented
- **THEN** they live under `Service/Behavior/Modules/Movement/MovePush/Request` or an approved MovePush module request folder
- **AND** `Service/Behavior/Pipeline/Request/Core` remains limited to generic request envelope and request-stage filter contracts

#### Scenario: MovePush declaration remains request-stage only
- **WHEN** Move / Push declaration systems process an eligible request
- **THEN** they may add `BehaviorRequestDeclaration`, typed movement input, resolver declarations, and request policy data
- **AND** they do not create Movement contributions
- **AND** they do not create final consequence plans
- **AND** they do not create downstream push requests
- **AND** they do not write authoritative world facts

#### Scenario: MovePush declaration uses shared resolver contract writer
- **WHEN** Move / Push declaration needs target-scoped rigid body resolution
- **THEN** it may call a shared resolver contract writer to add `BehaviorResolveWithTargetScopedBody` and `BehaviorResolveScope<RigidBodyScopeTag>`
- **AND** that writer does not know whether the request is Move, Push, Rotate, Rope, or another concrete request type

#### Scenario: MovePush remains replaceable by another module
- **WHEN** a future Rotate or Rope module needs the same target-scoped body resolver contract
- **THEN** it can use the same resolver contract writer without modifying MovePush declaration systems
- **AND** MovePush does not become the template owner for unrelated modules

### Requirement: Move Push Consumes GE Port Composite Through Body

Move / Push SHALL treat GE port-created composites the same as any other rigid Body: GE port tags and the bridge may create relation requests, but movement still reads the resulting `Body<RigidBodyScopeTag>` through the existing resolver and movement chain.

#### Scenario: GE port connection moves as rigid body
- **GIVEN** an Actor at `(0,0)` and a PushBox at `(1,0)` have complementary GE port tags
- **AND** the GE port bridge, Graph lifecycle, and Rigid Body lifecycle have produced one `Body<RigidBodyScopeTag>` containing both members
- **WHEN** a standard Move request moves the Actor to the right
- **THEN** Move / Push resolves the Actor's rigid body through the existing resolver
- **AND** movement consequence creates one rigid body displacement plan
- **AND** commit moves both Body members if the plan is accepted

#### Scenario: Composite move does not use push request as a substitute
- **GIVEN** an Actor and adjacent PushBox are connected into one rigid Body by GE port bridge and Relation Graph
- **WHEN** the Actor moves toward the PushBox's cell direction as part of the same Body
- **THEN** the move is handled as a Body displacement
- **AND** it does not create a downstream PushRequest merely because a connected member occupies the adjacent cell

#### Scenario: Composite move is blocked by external wall
- **GIVEN** a GE port-connected rigid Body contains two members
- **AND** an external Wall occupies any target cell that one member would enter
- **WHEN** Move / Push evaluates the Body displacement
- **THEN** no displacement plan is committed
- **AND** the source request is blocked through the standard request lifecycle path

#### Scenario: Move Push does not read concrete GE specs
- **WHEN** Move / Push processes a composite created from GE port tags
- **THEN** Move / Push reads only resolver output, Body facts, Grid facts, and movement components
- **AND** it does not compare concrete GE port spec ids
- **AND** it does not read `ActiveGameplayEffect` directly

### Requirement: Movement Semantic Query Boundary

Move / Push SHALL centralize movement gameplay tag, legacy trait, and modifier reads behind a Movement semantic query so Movement Solve and MovePush handlers do not each duplicate GE view or legacy component checks.

#### Scenario: Query reads gameplay tags without owning them
- **GIVEN** an entity has `OwnedGameplayTag` for `Movement.Pushable`
- **WHEN** Movement semantic query checks pushability
- **THEN** it may return pushable
- **AND** it does not add, remove, or modify `OwnedGameplayTag`
- **AND** it does not add, remove, or modify `ActiveGameplayEffect`

#### Scenario: Query preserves legacy compatibility
- **GIVEN** an entity has legacy `PushableTag`
- **AND** it does not have `OwnedGameplayTag` for `Movement.Pushable`
- **WHEN** Movement semantic query checks pushability during the migration period
- **THEN** it may return pushable
- **AND** the compatibility read is localized to the query

#### Scenario: Solve uses query result
- **WHEN** Movement Solve distinguishes `BlockedByObstacle` from `BlockedByPushable`
- **THEN** it uses the approved Movement semantic query result
- **AND** it does not directly compare concrete GE spec ids
- **AND** it does not become a GE aggregator

#### Scenario: Future push parameters require separate owner
- **WHEN** future `PushWeight`, `PushPower`, or equivalent movement parameters are introduced
- **THEN** they are defined by an approved movement parameter or GE modifier boundary
- **AND** this change does not make Movement semantic query a full Attribute or push-force solver

### Requirement: Player Input Enters Move Push Through Configured Behavior
Move / Push debugging SHALL accept player direction input by starting the configured `尝试移动` behavior definition from an approved debug/player control source. The configured behavior SHALL emit a standard Move behavior request, and player input SHALL NOT create a second movement path or directly create downstream Push requests.

#### Scenario: Player source starts move behavior
- **GIVEN** `PlayerControllerBodySource` points at a valid movable source entity
- **AND** Debug PlayerControl receives a cardinal direction
- **WHEN** the input bridge submits movement
- **THEN** it creates a `BehaviorStartRequest` for the configured `尝试移动` behavior definition
- **AND** the behavior start carries the direction as runtime input
- **AND** the configured behavior emits `BehaviorRequest(Move)` with MovePush-owned direction input
- **AND** the request continues through Move / Push declaration, resolver, Movement Contribution Reducer, Plan Arbitration, Commit, and result lifecycle

#### Scenario: Player input does not bypass push handling
- **GIVEN** the controlled source attempts to move into a pushable blocker
- **WHEN** the configured Move request reaches Movement Solve
- **THEN** `BlockedByPushable` is handled by the existing MovePush handler
- **AND** the input bridge itself does not create `PushRequest`
- **AND** the behavior VM itself does not create `PushRequest` except by executing a configured request step after the relevant result branch

#### Scenario: Player input does not write movement facts
- **WHEN** the player input bridge handles direction input
- **THEN** it does not write `GridPosition`
- **AND** it does not write `BehaviorMovementContribution`
- **AND** it does not write `BehaviorConsequencePlan`
- **AND** it does not write `BehaviorGridDisplacementEffect`

#### Scenario: No direct Move request user entry remains
- **WHEN** Runtime World Editor or Debug PlayerControl submits player movement
- **THEN** those user-facing entries do not directly create `BehaviorRequest(Move)`
- **AND** direct Move request construction may remain only in focused MovePush pipeline tests or internal downstream request systems that are not player/debug input entries

### Requirement: MovePush Downstream Ownership Under Configured VM
MovePush SHALL keep a single owner for downstream push request creation when behavior configuration and MovePush blocked-by-pushable handling both participate in a flow. A single source blocked-by-pushable outcome SHALL NOT create duplicate downstream PushRequests through both automatic MovePush handling and VM-configured branch emission.

#### Scenario: Automatic downstream push remains single owner
- **GIVEN** the current MovePush automatic blocked-by-pushable handler is enabled
- **AND** a Move or Push request produces `BlockedByPushable`
- **WHEN** MovePush handling creates a downstream PushRequest
- **THEN** the source request may finish as `PushRequestCreated`
- **AND** a configured VM branch for the same source result does not create a second equivalent PushRequest in the same ownership mode

#### Scenario: First version keeps automatic downstream push
- **WHEN** the first behavior configuration-driven boundary implementation is applied
- **THEN** MovePush automatic blocked-by-pushable propagation remains enabled
- **AND** VM configuration may branch after observing `PushRequestCreated`
- **AND** VM configuration does not become the owner of the downstream PushRequest in that first version

#### Scenario: VM-owned downstream push requires explicit mode
- **GIVEN** a future approved configuration mode makes VM branch steps responsible for creating downstream PushRequests
- **WHEN** a Move or Push request produces a pushable-blocked result
- **THEN** automatic MovePush downstream request creation is disabled or made non-authoritative for that request mode
- **AND** the VM-configured branch is the single owner that emits the follow-up PushRequest
- **AND** the follow-up request still enters the standard request, declaration, resolver, consequence, plan, commit, and result lifecycle path

#### Scenario: MovePush request ids are not the whole config boundary
- **WHEN** behavior configuration support is added
- **THEN** the change does not require immediately replacing `Move` and `Push` request type constants
- **AND** the critical boundary remains whether request declaration, module reducer / solver, Plan Arbitration, and Commit are preserved


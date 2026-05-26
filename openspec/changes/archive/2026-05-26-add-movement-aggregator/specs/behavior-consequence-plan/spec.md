## MODIFIED Requirements
### Requirement: Behavior Consequence Plan Boundary
Behavior Consequence Plan SHALL be a Service / Behavior stage before commit that turns valid current-tick behavior requests and typed consequence inputs into non-authoritative consequence plans. A concrete consequence rule MAY require explicit claim success when that behavior declares claim resources, but accepted claim intent SHALL NOT be the universal precondition for every consequence plan. Movement-capable behavior SHALL use Movement contributions and Movement Aggregator before producing final grid displacement plan effects.

#### Scenario: Valid request can enter consequence planning without claim work
- **GIVEN** a `BehaviorRequest` has passed request gate
- **AND** resolver output required by the concrete consequence rule is available
- **AND** the request has no explicit claim requirement
- **WHEN** consequence resolve systems update
- **THEN** the concrete rule may create typed consequence input or a consequence plan for that request

#### Scenario: Rejected claim does not enter consequence planning
- **GIVEN** a `BehaviorRequest` has been marked terminal by claim arbitration
- **WHEN** consequence resolve systems update
- **THEN** no movement contribution or consequence plan is created for that request

#### Scenario: Consequence planning does not write authority facts
- **GIVEN** a valid current-tick request is processed by consequence resolve
- **WHEN** consequence resolve systems produce a contribution, aggregate, or plan
- **THEN** the systems do not write `GridPosition`
- **AND** the systems do not write `TreeChild`
- **AND** the systems do not write `GraphEdge`
- **AND** the systems do not write `BodyMember`
- **AND** the systems do not write `PendingDestroy`

#### Scenario: Consequence planning may mark terminal failure
- **GIVEN** a request cannot be resolved into a valid contribution, aggregate, or plan
- **WHEN** consequence resolve systems update
- **THEN** the original request may receive `BehaviorRequestTerminal`
- **AND** final `BehaviorResult` creation remains the responsibility of request-result lifecycle

### Requirement: Rigid Body Grid Displacement Validation Rule
Behavior Consequence Plan v0 SHALL include a narrow rigid body grid displacement output path only to validate the general plan layer. Movement-capable Move / Push requests SHALL produce Movement contributions first; Movement Core solve SHALL produce abstract movement outcomes; only `CanMove` outcomes SHALL become final grid displacement plans. The output path SHALL require explicit direction input and SHALL NOT derive movement direction from legacy `BehaviorRequest.Payload`. The output path SHALL NOT require default `MotionSlot` or `CurrentGridCell` claim winners.

#### Scenario: Rigid body displacement creates one effect per member
- **GIVEN** Movement Core has produced a `CanMove` outcome for a `Body<RigidBodyScopeTag>`
- **AND** all resolved members have `GridPosition`
- **AND** the aggregate has a supported non-zero cardinal direction
- **WHEN** Movement plan build runs
- **THEN** it creates one consequence plan
- **AND** it creates one grid displacement effect for each resolved member

#### Scenario: Missing explicit direction fails planning
- **GIVEN** a current-tick request resolved a `Body<RigidBodyScopeTag>`
- **AND** the request has no `BehaviorGridDisplacementInput`
- **AND** the request has a legacy `BehaviorRequest.Payload` value
- **WHEN** movement contribution production runs
- **THEN** no movement contribution or consequence plan is created
- **AND** the request receives `BehaviorRequestTerminal` with detail `MissingDirection` or equivalent explicit detail

#### Scenario: Default motion claim is not required
- **GIVEN** a current-tick Move or Push request has resolved rigid body output
- **AND** the request has no `BehaviorAcceptedClaimIntent` for `MotionSlot`
- **WHEN** movement contribution production and Movement Aggregator run
- **THEN** absence of that default motion claim does not by itself prevent movement contribution or aggregate generation

#### Scenario: Own old cells do not block rigid displacement
- **GIVEN** a Movement aggregate target cell is currently occupied by another member of the same resolved body
- **WHEN** Movement Core solve checks blockers
- **THEN** that old cell occupancy does not block the plan

#### Scenario: External blocker blocks rigid displacement
- **GIVEN** a Movement aggregate target cell contains an available external non-pushable blocker
- **WHEN** Movement Core solve checks blockers
- **THEN** no displacement plan is accepted for commit
- **AND** affected source requests receive `BehaviorRequestTerminal` with blocked result kind

#### Scenario: Validation rule does not include advanced movement
- **WHEN** Movement Aggregator v0 is implemented
- **THEN** it does not implement AtomicPushChain
- **AND** it does not implement rebound
- **AND** it does not implement rope constraints
- **AND** it does not implement rotate
- **AND** it does not implement GameplayEffect, Attribute, Tag, or ActiveEffect systems

### Requirement: Future Complex Rules Use Plan Context
Future push, rebound, rope, rotate, damage, tag, attribute, and relation rules SHALL extend the unified plan context or their approved typed aggregator before commit rather than creating separate submission or commit paths. Movement interactions SHALL use Movement Aggregator for same-tick movement input fusion. Ready-tick cross-tick propagation SHALL create standard downstream behavior requests instead of storing future-tick authority inside the current plan.

#### Scenario: Future movement interactions aggregate through Movement Aggregator
- **WHEN** future push, rebound, rope, conveyor, wind, or movement modifier rules produce same-tick movement input
- **THEN** they produce Movement contributions or an approved equivalent input to Movement Aggregator
- **AND** they do not directly submit independent movement plans to commit

#### Scenario: Future rule recursion is bounded
- **WHEN** future rules need same-request recursive interactions such as atomic push chains or rope pulls
- **THEN** they SHALL use explicit resolve budget, maximum depth, visited state, and deterministic rule order
- **AND** they SHALL NOT form direct rule-to-rule call chains that bypass typed aggregation or plan aggregation

#### Scenario: Ready-tick push does not store downstream displacement in current plan
- **GIVEN** Movement Core solve produces a `BlockedByPushable` outcome
- **WHEN** MovePush-specific handling creates a downstream push request
- **THEN** the current request's plan does not include downstream push displacement effects
- **AND** downstream movement is resolved by the downstream request when it reaches its ready tick

#### Scenario: Current request plan remains current tick only
- **GIVEN** a consequence plan is created during tick T
- **WHEN** commit evaluates that plan
- **THEN** it commits only accepted effects that belong to the current request and tick
- **AND** it does not commit future downstream request effects from the same plan

## ADDED Requirements
### Requirement: Typed Aggregators Before Final Plan Arbitration
Behavior Consequence Plan SHALL allow typed aggregators, such as Movement Aggregator, to merge same-type inputs before final consequence plans are submitted to Plan Arbitration.

#### Scenario: Movement inputs are merged before plan conflict keys
- **GIVEN** multiple movement contributions affect the same movement subject in the same tick
- **WHEN** Movement Aggregator resolves them into an aggregate
- **THEN** final grid displacement conflict keys are generated only from the aggregate result
- **AND** Plan Arbitration does not need to inspect raw movement contributions

#### Scenario: Non-movement aggregators require separate approval
- **WHEN** Attribute, Tag, ActiveGameplayEffect, Damage, Relation, or Destroy aggregation is needed
- **THEN** it SHALL be introduced by a separate approved OpenSpec change
- **AND** the Movement Aggregator change does not create a generic aggregator framework for those domains

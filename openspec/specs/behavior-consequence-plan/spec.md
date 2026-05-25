# behavior-consequence-plan Specification

## Purpose
TBD - created by archiving change add-behavior-consequence-plan-v0. Update Purpose after archive.
## Requirements
### Requirement: Behavior Consequence Plan Boundary
Behavior Consequence Plan SHALL be a Service / Behavior stage between claim arbitration and commit that turns accepted behavior requests into non-authoritative consequence plans.

#### Scenario: Only accepted requests enter consequence planning
- **GIVEN** a `BehaviorRequest` has not received `BehaviorAcceptedClaimIntent`
- **WHEN** consequence resolve systems update
- **THEN** no consequence plan is created for that request

#### Scenario: Consequence planning does not write authority facts
- **GIVEN** a `BehaviorRequest` has received `BehaviorAcceptedClaimIntent`
- **WHEN** consequence resolve systems produce a plan
- **THEN** the systems do not write `GridPosition`
- **AND** the systems do not write `TreeChild`
- **AND** the systems do not write `GraphEdge`
- **AND** the systems do not write `BodyMember`
- **AND** the systems do not write `PendingDestroy`

#### Scenario: Consequence planning may mark terminal failure
- **GIVEN** an accepted request cannot be resolved into a valid plan
- **WHEN** consequence resolve systems update
- **THEN** the original request may receive `BehaviorRequestTerminal`
- **AND** final `BehaviorResult` creation remains the responsibility of request-result lifecycle

### Requirement: Behavior Consequence Plan Data
Behavior Consequence Plan SHALL express request-owned plan identity, plan status, priority, tick, and one or more non-authoritative effects.

#### Scenario: One plan can contain multiple displacement effects
- **GIVEN** an accepted request resolves to movement of multiple body members
- **WHEN** a consequence plan is created
- **THEN** one plan may contain multiple grid displacement effects
- **AND** each effect records its target entity, from cell, and to cell

#### Scenario: Plan status is separate from authority state
- **GIVEN** a consequence plan has status proposed, accepted, rejected, or applied
- **WHEN** plan data is inspected
- **THEN** that status does not replace `GridPosition`
- **AND** that status does not replace `BehaviorRequestTerminal`

### Requirement: Behavior Plan Aggregation
Behavior Consequence Plan SHALL provide one unified plan aggregation context for consequence rules to append effects, conflict keys, constraint results, and diagnostics.

#### Scenario: Rules append to unified plan context
- **GIVEN** a consequence rule resolves an accepted request
- **WHEN** it produces consequences
- **THEN** it appends effects and conflict keys to the unified plan context
- **AND** it does not create an independent behavior-specific plan submission path

#### Scenario: One request has one proposed plan in v0
- **GIVEN** one accepted request is processed during consequence resolve v0
- **WHEN** plans are proposed for that request
- **THEN** the request has at most one proposed consequence plan
- **AND** that plan may contain multiple effects

#### Scenario: Plan context is not a cross-tick authority source
- **GIVEN** a consequence plan was created for a request in tick T
- **WHEN** later systems inspect authority facts
- **THEN** the plan does not replace Domain facts
- **AND** the plan does not become a cross-tick source of authority

### Requirement: Behavior Plan Conflict Keys
Behavior Consequence Plan SHALL express plan arbitration inputs as conflict keys derived from plan effects rather than from behavior type references.

#### Scenario: Displacement effect declares write conflict
- **GIVEN** a grid displacement effect targets entity E
- **WHEN** the effect is added to a plan
- **THEN** the plan declares a conflict key equivalent to writing `GridPosition` of E

#### Scenario: Displacement effect declares occupancy conflict
- **GIVEN** a grid displacement effect moves a blocking target into cell C
- **WHEN** the effect is added to a plan
- **THEN** the plan declares a conflict key equivalent to occupying grid cell C

#### Scenario: Arbitration does not compare behavior types
- **GIVEN** two plans have conflicting conflict keys
- **WHEN** plan arbitration chooses a winner
- **THEN** it uses conflict keys, priority, stable sort, request id, and plan id
- **AND** it does not branch on move, push, rebound, rope, rotate, or other behavior type names

### Requirement: Plan Arbitration
Behavior Plan Arbitration SHALL choose deterministic winners and losers among proposed plans without writing authoritative world facts.

#### Scenario: Non-conflicting plans are accepted together
- **GIVEN** two proposed plans affect different target entities and different target cells
- **WHEN** plan arbitration runs
- **THEN** both plans may be accepted

#### Scenario: Conflicting displacement plans choose deterministic winner
- **GIVEN** two proposed plans attempt conflicting grid displacement effects in the same tick
- **WHEN** plan arbitration runs
- **THEN** exactly one plan is accepted by priority, stable sort, and request id ordering
- **AND** the loser request receives `BehaviorRequestTerminal`

#### Scenario: Same request multi-plan is rejected in v0
- **GIVEN** one request has more than one proposed consequence plan
- **WHEN** plan arbitration v0 runs
- **THEN** the request is deterministically rejected or failed
- **AND** no plan is selected by ECS query order

#### Scenario: Plan loser does not create result directly
- **GIVEN** plan arbitration rejects a plan
- **WHEN** the loser request is marked terminal
- **THEN** plan arbitration does not create `BehaviorResult`
- **AND** request-result lifecycle remains responsible for final result entity creation

### Requirement: Accepted Plan Commit
Behavior Commit SHALL write authoritative `GridPosition` facts only from accepted grid displacement plan effects and SHALL commit multi-effect plans atomically.

#### Scenario: Accepted displacement plan writes grid positions
- **GIVEN** a plan has been accepted by plan arbitration
- **AND** every displacement effect target is available
- **AND** every displacement effect target current cell matches its from cell
- **WHEN** commit runs during a Commit-authorized tick
- **THEN** each target `GridPosition` is set to its to cell
- **AND** the request receives `BehaviorRequestTerminal` with succeeded result kind

#### Scenario: Commit failure writes no partial facts
- **GIVEN** an accepted plan has multiple displacement effects
- **AND** at least one effect target is unavailable or no longer at its from cell
- **WHEN** commit runs during a Commit-authorized tick
- **THEN** none of that plan's target `GridPosition` facts are changed
- **AND** the request receives `BehaviorRequestTerminal` with failed result kind

#### Scenario: Commit does not recover runtime directly
- **GIVEN** commit succeeds or fails a plan
- **WHEN** commit marks the request terminal
- **THEN** commit does not write `BehaviorRuntime` state
- **AND** commit does not create `BehaviorResult`

### Requirement: Rigid Body Grid Displacement Validation Rule
Behavior Consequence Plan v0 SHALL include a narrow rigid body grid displacement rule only to validate the general plan layer. The rule SHALL require explicit `BehaviorGridDisplacementInput` on the request and SHALL NOT derive movement direction from legacy `BehaviorRequest.Payload`.

#### Scenario: Rigid body displacement creates one effect per member
- **GIVEN** an accepted request resolved a `Body<RigidBodyScopeTag>`
- **AND** all resolved members have `GridPosition`
- **AND** the request has `BehaviorGridDisplacementInput` with a non-zero direction
- **WHEN** the rigid body grid displacement rule runs
- **THEN** it creates one consequence plan
- **AND** it creates one grid displacement effect for each resolved member

#### Scenario: Missing explicit direction fails planning
- **GIVEN** an accepted request resolved a `Body<RigidBodyScopeTag>`
- **AND** the request has no `BehaviorGridDisplacementInput`
- **AND** the request has a legacy `BehaviorRequest.Payload` value
- **WHEN** the rigid body grid displacement rule runs
- **THEN** no consequence plan is created
- **AND** the request receives `BehaviorRequestTerminal` with detail `MissingDirection`

#### Scenario: Own old cells do not block rigid displacement
- **GIVEN** a rigid body displacement target cell is currently occupied by another member of the same resolved body
- **WHEN** the rigid body grid displacement rule checks blockers
- **THEN** that old cell occupancy does not block the plan

#### Scenario: External blocker blocks rigid displacement
- **GIVEN** a rigid body displacement target cell contains an available external blocker
- **WHEN** the rigid body grid displacement rule checks blockers
- **THEN** no displacement plan is accepted for commit
- **AND** the request receives `BehaviorRequestTerminal` with blocked result kind

#### Scenario: Validation rule does not include advanced movement
- **WHEN** rigid body grid displacement v0 is implemented
- **THEN** it does not implement push
- **AND** it does not implement rebound
- **AND** it does not implement rope constraints
- **AND** it does not implement rotate

### Requirement: Future Complex Rules Use Plan Context
Future push, rebound, rope, rotate, damage, tag, attribute, and relation rules SHALL extend the unified plan context for the current request's resolved consequences rather than creating separate submission or commit paths. Ready-tick cross-tick propagation SHALL create standard downstream behavior requests instead of storing future-tick authority inside the current plan.

#### Scenario: Future movement interactions aggregate through plan context
- **WHEN** future push, rebound, rope, or rotate rules produce consequences for the current request
- **THEN** they append effects, conflict keys, constraint results, or diagnostics to the unified plan context
- **AND** they do not directly submit independent plans to commit

#### Scenario: Future rule recursion is bounded
- **WHEN** future rules need same-request recursive interactions such as atomic push chains or rope pulls
- **THEN** they SHALL use explicit resolve budget, maximum depth, visited state, and deterministic rule order
- **AND** they SHALL NOT form direct rule-to-rule call chains that bypass plan aggregation

#### Scenario: Ready-tick push does not store downstream displacement in current plan
- **GIVEN** move or push consequence resolve chooses ready-tick push propagation
- **WHEN** it creates a downstream push request
- **THEN** the current request's plan does not include downstream push displacement effects
- **AND** downstream movement is resolved by the downstream request when it reaches its ready tick

#### Scenario: Current request plan remains current tick only
- **GIVEN** a consequence plan is created during tick T
- **WHEN** commit evaluates that plan
- **THEN** it commits only accepted effects that belong to the current request and tick
- **AND** it does not commit future downstream request effects from the same plan


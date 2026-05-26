## MODIFIED Requirements

### Requirement: Behavior Consequence Plan Boundary
Behavior Consequence Plan SHALL be a Service / Behavior stage before commit that turns valid current-tick behavior requests into non-authoritative consequence plans. A concrete consequence rule MAY require explicit claim success when that behavior declares claim resources, but accepted claim intent SHALL NOT be the universal precondition for every consequence plan. Movement-capable behavior MAY first pass through a Movement Contribution Reducer inside Consequence Resolve before final grid displacement plans are generated.

#### Scenario: Valid request can enter consequence planning without claim work
- **GIVEN** a `BehaviorRequest` has passed request gate
- **AND** resolver output required by the concrete consequence rule is available
- **AND** the request has no explicit claim requirement
- **WHEN** consequence resolve systems update
- **THEN** the concrete rule may create a consequence plan for that request

#### Scenario: Rejected claim does not enter consequence planning
- **GIVEN** a `BehaviorRequest` has been marked terminal by claim arbitration
- **WHEN** consequence resolve systems update
- **THEN** no consequence plan is created for that request

#### Scenario: Consequence planning does not write authority facts
- **GIVEN** a valid current-tick request is processed by consequence resolve
- **WHEN** consequence resolve systems produce a plan
- **THEN** the systems do not write `GridPosition`
- **AND** the systems do not write `TreeChild`
- **AND** the systems do not write `GraphEdge`
- **AND** the systems do not write `BodyMember`
- **AND** the systems do not write `PendingDestroy`

#### Scenario: Consequence planning may mark terminal failure
- **GIVEN** a request cannot be resolved into a valid plan
- **WHEN** consequence resolve systems update
- **THEN** the original request may receive `BehaviorRequestTerminal`
- **AND** final `BehaviorResult` creation remains the responsibility of request-result lifecycle

#### Scenario: Movement reducer runs before final movement plan
- **GIVEN** multiple movement contributions affect the same resolved body in the current tick
- **WHEN** Consequence Resolve processes movement-capable behavior
- **THEN** Movement Contribution Reducer may reduce those inputs before any final grid displacement plan is submitted
- **AND** reducer output does not itself write authoritative facts

### Requirement: Behavior Plan Aggregation
Behavior Consequence Plan SHALL provide one unified final plan context for consequence rules to append effects, conflict keys, constraint results, and diagnostics. Typed reducers may reduce same-domain inputs before those final plans are appended, but they SHALL NOT create independent submission or commit paths.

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

#### Scenario: Typed reducer precedes final plan context
- **GIVEN** movement contributions are reduced by Movement Contribution Reducer
- **WHEN** the resulting movement can move
- **THEN** Movement Plan Build appends standard grid displacement effects and conflict keys to the unified final plan context
- **AND** the reducer does not submit a plan directly to Commit

### Requirement: Future Complex Rules Use Plan Context
Future push, rebound, rope, rotate, damage, tag, attribute, and relation rules SHALL extend the unified final plan context or an approved typed reducer before commit rather than creating separate submission or commit paths. Ready-tick cross-tick propagation SHALL create standard downstream behavior requests instead of storing future-tick authority inside the current plan. Future GE, Attribute, Tag, or ActiveEffect aggregation SHALL require separate approval and SHALL NOT be implied by the current Movement Contribution Reducer.

#### Scenario: Future movement interactions use movement reducer or final plan context
- **WHEN** future push, rebound, rope, rotate, conveyor, wind, or rooted rules produce movement consequences for the current tick
- **THEN** they produce movement contributions for Movement Contribution Reducer or use another explicitly approved movement input
- **AND** final accepted movement still reaches Commit through standard consequence plans and conflict keys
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

#### Scenario: GE aggregation is not implied by movement reducer
- **WHEN** future GE, Attribute, Tag, or ActiveEffect rules need modifier aggregation or authority writes
- **THEN** they must be introduced through a separate approved capability
- **AND** they do not reuse Movement Contribution Reducer as a generic GE Aggregator

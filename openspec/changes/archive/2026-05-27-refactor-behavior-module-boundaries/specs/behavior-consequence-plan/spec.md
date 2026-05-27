## MODIFIED Requirements
### Requirement: Behavior Consequence Plan Boundary
Behavior Rule / Consequence Resolve SHALL be a Service / Behavior stage between resolver / optional claim and plan arbitration that turns valid behavior requests into non-authoritative consequence plans, downstream approved requests, or terminal outcomes.

#### Scenario: Valid resolved request may enter consequence planning
- **GIVEN** a `BehaviorRequest` is ready, not terminal, and has `BehaviorResolveResult(Succeeded)`
- **WHEN** a rule supports that request type
- **THEN** the rule may create a consequence plan even when no explicit claim was required
- **AND** requests that explicitly required claim resources may still require `BehaviorAcceptedClaimIntent`

#### Scenario: Consequence planning does not write authority facts
- **GIVEN** a valid request enters consequence resolve
- **WHEN** consequence resolve systems produce a plan
- **THEN** the systems do not write `GridPosition`
- **AND** the systems do not write `TreeChild`
- **AND** the systems do not write `GraphEdge`
- **AND** the systems do not write `BodyMember`
- **AND** the systems do not write `PendingDestroy`

#### Scenario: Consequence planning may mark terminal failure
- **GIVEN** a valid request cannot be resolved into a valid plan
- **WHEN** consequence resolve systems update
- **THEN** the original request may receive `BehaviorRequestTerminal`
- **AND** final `BehaviorResult` creation remains the responsibility of request-result lifecycle

#### Scenario: Consequence planning does not choose plan winners
- **GIVEN** a rule creates a proposed consequence plan
- **WHEN** other plans conflict with it
- **THEN** winner selection is deferred to Plan Arbitration
- **AND** the rule does not accept or reject plans by comparing unrelated requests

### Requirement: Future Complex Rules Use Plan Context
Future push, rebound, rope, rotate, damage, tag, attribute, GE, and relation rules SHALL extend the unified plan context or approved downstream request flow rather than creating separate submission or commit paths. Ready-tick cross-tick propagation SHALL create standard downstream behavior requests instead of storing future-tick authority inside the current plan.

#### Scenario: Future movement interactions aggregate through plan context
- **WHEN** future push, rebound, rope, or rotate rules produce consequences for the current request
- **THEN** they append effects, conflict keys, constraint results, or diagnostics to the unified plan context
- **AND** they do not directly submit independent plans to commit

#### Scenario: Future GE interactions require approved effect boundary
- **WHEN** future GE or effect rules need to grant tags, modify attributes, or apply duration effects
- **THEN** they use an approved Effect / GE boundary introduced by a separate OpenSpec change
- **AND** they do not write authoritative tag, attribute, or effect facts from the current module-boundary refactor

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

## MODIFIED Requirements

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

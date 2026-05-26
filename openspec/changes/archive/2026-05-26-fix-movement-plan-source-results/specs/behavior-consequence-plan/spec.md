## MODIFIED Requirements
### Requirement: Behavior Consequence Plan Data
Behavior Consequence Plan SHALL express request-owned plan identity, plan status, priority, tick, one or more non-authoritative effects, and optional source request associations for plans produced by aggregate inputs.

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

#### Scenario: Aggregate plan records source requests
- **GIVEN** a consequence plan is produced from aggregated movement sources
- **WHEN** the plan is created
- **THEN** the plan context records the source request ids and entities associated with that plan
- **AND** those source associations do not become authority facts or cross-tick world state

### Requirement: Plan Arbitration
Behavior Plan Arbitration SHALL choose deterministic winners and losers among proposed plans without writing authoritative world facts. When rejecting a plan with source request associations, it SHALL propagate rejection terminal semantics to all associated non-terminal source requests through the existing request-result lifecycle path.

#### Scenario: Non-conflicting plans are accepted together
- **GIVEN** two proposed plans affect different target entities and different target cells
- **WHEN** plan arbitration runs
- **THEN** both plans may be accepted

#### Scenario: Conflicting displacement plans choose deterministic winner
- **GIVEN** two plans attempt conflicting grid displacement effects in the same tick
- **WHEN** plan arbitration runs
- **THEN** exactly one plan is accepted by priority, stable sort, and request id ordering
- **AND** the loser request receives `BehaviorRequestTerminal`
- **AND** associated source requests for the loser plan receive equivalent rejected terminal semantics unless they are already terminal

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

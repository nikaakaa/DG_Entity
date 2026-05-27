## MODIFIED Requirements
### Requirement: Plan Arbitration
Behavior Plan Arbitration SHALL choose deterministic winners and losers among proposed plans without writing authoritative world facts. When rejecting a plan with source request associations, it SHALL propagate rejection terminal semantics to all associated non-terminal source requests through the existing request-result lifecycle path.

Behavior Plan Arbitration SHALL separate ECS data collection, pure arbitration decision, and ECS side-effect application. The decision stage SHALL consume plan input snapshots and conflict key snapshots without direct `EntityManager` or DynamicBuffer access, and SHALL output accepted / rejected decisions that the apply stage uses to update ECS state, terminal markers, source propagation, and Trace.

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

#### Scenario: Arbitration decision is independent from ECS apply side effects
- **GIVEN** collect stage has produced plan input snapshots and conflict key snapshots for current-tick proposed plans
- **WHEN** the arbitration decision stage chooses accepted and rejected plans
- **THEN** the decision stage does not access `EntityManager`
- **AND** it does not read DynamicBuffer data directly
- **AND** it does not write plan status, terminal components, source request terminal, Trace, `GridPosition`, Tree, Graph, Body, Destroy, GE, Presentation, or BehaviorRuntime state
- **AND** the apply stage performs ECS writes according to the decisions

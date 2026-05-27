## MODIFIED Requirements

### Requirement: Movement Contribution Reducer Boundary
Movement Contribution Reducer SHALL be a typed Service / Behavior / Movement mechanism for reducing current tick `BehaviorMovementContribution` inputs before final grid displacement plans are generated. It SHALL NOT be a GE / GAS Aggregator, generic Channel abstraction, independent Motion layer, EventBus, hidden queue, or authority write path.

#### Scenario: Reducer handles movement contributions only
- **GIVEN** Move / Push or another approved movement producer emits current tick movement contributions for a resolved body
- **WHEN** Movement Contribution Reducer processes those contributions
- **THEN** it groups them by movement body and tick
- **AND** it produces movement reduction data or movement solve inputs only
- **AND** it does not create a generic aggregation framework for Attribute, Tag, ActiveGameplayEffect, Damage, Relation, Destroy, or unrelated behavior domains

#### Scenario: Reducer is not GE
- **WHEN** Movement Contribution Reducer is implemented
- **THEN** it does not create `GameplayEffectSpec`
- **AND** it does not create Attribute modifiers
- **AND** it does not write authoritative GameplayTag facts
- **AND** it does not create or update ActiveGameplayEffect facts

#### Scenario: Reducer does not write authority facts
- **GIVEN** Movement Contribution Reducer has produced a reduction result
- **WHEN** the same tick continues
- **THEN** Reducer has not written `GridPosition`
- **AND** it has not written Tree, Graph, Body, Destroy, GameplayTag authority facts, or `BehaviorResult`
- **AND** final authority writes remain owned by approved Commit or concrete authority rule systems

## ADDED Requirements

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

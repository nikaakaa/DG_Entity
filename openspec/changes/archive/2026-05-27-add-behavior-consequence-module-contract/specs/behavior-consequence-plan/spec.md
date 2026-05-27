## ADDED Requirements

### Requirement: Consequence Module Input Contract
Behavior Consequence modules SHALL read only approved current-tick inputs when producing non-authoritative consequences.

Approved inputs SHALL include `BehaviorRequest`, request stage filters, `BehaviorResolveResult(Succeeded)`, approved resolver output components, optional `BehaviorAcceptedClaimIntent` for request types that declared explicit claim resources, current `SimulationTick`, approved Domain facts, and approved derived read views. Concrete modules SHALL NOT depend on upstream concrete system instances or hidden queues.

#### Scenario: Module reads standard request and resolver output
- **GIVEN** a behavior request is ready for Consequence Resolve
- **AND** resolver output required by a concrete module is available
- **WHEN** the module runs
- **THEN** it reads the request and resolver output through ECS components or buffers
- **AND** it does not call the concrete resolver system that produced them

#### Scenario: Module may require explicit claim only when declared
- **GIVEN** a request type declares explicit claim resources
- **WHEN** its Consequence module processes the request
- **THEN** it may require `BehaviorAcceptedClaimIntent`
- **AND** request types without explicit claim resources are not rejected solely for missing accepted claim intent

#### Scenario: Future derived views are read-only inputs
- **GIVEN** a future module reads approved derived views such as GE tag or modifier views
- **WHEN** it produces a consequence
- **THEN** those views are treated as read-only inputs
- **AND** the module does not mutate the source authority behind those views

### Requirement: Consequence Module Output Contract
Behavior Consequence modules SHALL emit only approved non-authoritative outputs and terminal outcomes.

Approved outputs SHALL include typed reducer inputs, typed reducer outcomes, `BehaviorConsequencePlan`, typed plan effects, `BehaviorPlanConflictKey`, `BehaviorConsequencePlanSource`, approved downstream `BehaviorRequest`, `BehaviorRequestTerminal`, and request-owned diagnostic Trace. Final `BehaviorResult` creation SHALL remain owned by request-result lifecycle.

#### Scenario: Module emits plan through shared plan contract
- **GIVEN** a concrete module resolves a valid request into a current-tick consequence
- **WHEN** the consequence can become a proposed plan
- **THEN** the module writes `BehaviorConsequencePlan`
- **AND** it writes typed plan effects and conflict keys required by Plan Arbitration
- **AND** it does not submit a private plan directly to Commit

#### Scenario: Module emits terminal through lifecycle path
- **GIVEN** a concrete module cannot produce a valid consequence
- **WHEN** it rejects, blocks, or fails the request
- **THEN** it writes `BehaviorRequestTerminal`
- **AND** it does not create `BehaviorResult`
- **AND** request-result lifecycle remains responsible for final result emission

#### Scenario: Module may emit downstream request
- **GIVEN** a concrete module needs cross-tick propagation
- **WHEN** it schedules downstream work
- **THEN** it creates an approved downstream `BehaviorRequest`
- **AND** the downstream request must pass through the standard request, resolver, consequence, plan, commit, and result lifecycle stages
- **AND** the current plan does not store downstream authoritative effects

### Requirement: Consequence Module Authority Boundary
Behavior Consequence modules SHALL NOT write authoritative world facts or bypass shared behavior stages.

They SHALL NOT write `GridPosition`, `TreeChild`, `GraphEdge`, `BodyMember`, `BodySourceTag<TScope>`, `BodyDirtyTag<TScope>`, `PendingDestroy`, `DestroyRequest`, `BehaviorResult`, `BehaviorRuntime` state, transient event entities, Presentation views or cues, `ActiveGameplayEffect`, `OwnedGameplayTag`, or `GameplayModifierAggregate` unless a separate approved capability explicitly assigns that authority.

#### Scenario: Module does not write authority facts
- **GIVEN** a concrete Consequence module processes a ready request
- **WHEN** it emits a consequence, downstream request, or terminal
- **THEN** it does not write Grid, Tree, Graph, Body, Destroy, BehaviorRuntime, BehaviorResult, GE, transient event, or Presentation authority facts

#### Scenario: Commit remains the authority writer for grid displacement
- **GIVEN** a Consequence module emits a grid displacement plan
- **WHEN** the plan later succeeds
- **THEN** `GridPosition` is written only by Commit
- **AND** the module itself does not mutate `GridPosition`

#### Scenario: GE authority remains outside Consequence
- **GIVEN** a future Consequence module needs to apply a Gameplay Effect
- **WHEN** it produces intent for that work
- **THEN** it uses an approved GE boundary introduced by a separate OpenSpec change
- **AND** it does not create or mutate `ActiveGameplayEffect` directly

### Requirement: Consequence Typed Reducer Boundary
Typed reducers inside Consequence Resolve SHALL be domain-specific input reducers, not a generic aggregation framework.

Movement Contribution Reducer SHALL remain a Movement business-family reducer. Attribute, Tag, Damage, Relation, Destroy, or GE aggregation SHALL require separate approved typed reducers or authority boundaries.

#### Scenario: Movement reducer handles movement inputs only
- **WHEN** Movement Contribution Reducer processes current-tick inputs
- **THEN** it reads movement contributions and writes movement reductions or outcomes
- **AND** it does not aggregate GE modifiers, gameplay tags, damage, relation intents, or destroy requests

#### Scenario: New aggregation domain requires explicit approval
- **WHEN** a future module needs Attribute, Tag, Damage, Relation, Destroy, or GE aggregation
- **THEN** it introduces an explicit typed reducer, typed effect, or authority boundary through a separate approved change
- **AND** it does not reuse Movement Contribution Reducer as a generic aggregator

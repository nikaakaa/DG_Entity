## MODIFIED Requirements

### Requirement: Gameplay Pipeline Stage Contract

Gameplay Pipeline Contract SHALL define the project-level stage language for gameplay work as Input / Runtime, Request, Gate, Resolve, Rule Producer / Rule Module, Plan, Arbitration, Commit, Result, State Update, Adapter / Bridge, Relation Update, and Presentation Read. Existing modules SHALL be documented against these stages without creating a new parallel runtime pipeline. GE Trigger Adapter SHALL be treated as an Adapter / Bridge aggregation point that runs after GE state / view update and before Behavior Runtime start processing when it creates behavior starts.

#### Scenario: Existing modules map to stages
- **WHEN** the contract is documented
- **THEN** Behavior Runtime maps to Input / Runtime
- **AND** `BehaviorRequest` maps to Request
- **AND** Behavior request gate systems map to Gate
- **AND** Behavior resolver systems map to Resolve
- **AND** Movement and other consequence systems map to Rule Producer / Rule Module
- **AND** consequence plans and conflict keys map to Plan
- **AND** claim and plan arbitration map to Arbitration
- **AND** Behavior Commit maps to Commit
- **AND** request-result lifecycle maps to Result
- **AND** Gameplay Effect lifecycle maps to State Update
- **AND** Gameplay Relation adapters map to Adapter / Bridge
- **AND** GE Trigger Adapter maps to Adapter / Bridge when it translates GE state or derived views into `BehaviorStartRequest`
- **AND** Relation Protocol command systems, Graph lifecycle, and Body lifecycle map to Relation Update
- **AND** Presentation systems map to Presentation Read

#### Scenario: Contract does not create a new pipeline
- **WHEN** this contract is applied
- **THEN** no new EventBus, hidden queue, AbilitySystemComponent, independent Motion layer, private Commit path, or private Presentation rendering path is introduced
- **AND** existing approved TickPipeline authorization remains the execution boundary for runtime work

#### Scenario: GE trigger adapter has a single aggregation point
- **GIVEN** GE state or derived views produce trigger candidates
- **WHEN** an approved GE Trigger Adapter runs
- **THEN** it collects and deduplicates candidates before creating behavior starts
- **AND** it creates only standard `BehaviorStartRequest` entities
- **AND** Behavior VM and downstream behavior stages remain the only execution path for the started behavior

### Requirement: Gameplay State And State Views

Gameplay State SHALL represent authoritative or derived gameplay state that can be read by approved gates, adapters, rule modules, or presentation readers without becoming a behavior entry point. Derived state views SHALL remain traceable to their source authority and SHALL NOT become new authority sources. State update systems SHALL NOT drive behavior by themselves; GE-driven behavior requires an approved trigger adapter aggregation point.

#### Scenario: Gameplay Effect state is separated from Behavior execution
- **GIVEN** an `ActiveGameplayEffect` exists
- **WHEN** Behavior Runtime advances
- **THEN** the active effect is not stored as Behavior runtime stack state
- **AND** Behavior Runtime does not own GE duration, removal, tag contribution, or modifier contribution

#### Scenario: Derived views remain read-only inputs
- **GIVEN** a target has `OwnedGameplayTag` or `GameplayModifierAggregate`
- **WHEN** a future gate, adapter, rule module, or presentation reader consumes that view
- **THEN** it treats the view as read-only input
- **AND** it does not mutate `ActiveGameplayEffect` or the provider data that produced the view

#### Scenario: State does not drive behavior by itself
- **GIVEN** a gameplay state entity or derived view exists
- **WHEN** state update systems run
- **THEN** they do not automatically create `BehaviorRequest`
- **AND** triggered or periodic behavior creation requires a separate approved executor change

#### Scenario: Trigger adapter bridges GE state to behavior start
- **GIVEN** an approved GE Trigger Adapter reads `ActiveGameplayEffect`, `OwnedGameplayTag`, or `GameplayModifierAggregate`
- **WHEN** a configured trigger binding matches
- **THEN** the adapter may create `BehaviorStartRequest`
- **AND** it does not mutate the GE source state or derived view
- **AND** it does not write behavior runtime stack state directly

### Requirement: Adapter And Bridge Boundary

Gameplay adapters and bridges SHALL translate approved state, request, result, or rule output into approved inputs for another existing stage. They SHALL NOT create new authority paths, bypass TickPipeline, or directly mutate source authority behind derived views. GE Trigger Adapter SHALL translate GE state or derived views into standard `BehaviorStartRequest` only after collecting, deduplicating, and applying configured trigger policy.

#### Scenario: GE view to behavior gate adapter
- **GIVEN** a future adapter reads GE tag or modifier views
- **WHEN** it influences behavior request eligibility
- **THEN** it writes only approved gate input or request terminal data
- **AND** it does not write `ActiveGameplayEffect`
- **AND** it does not write `GridPosition`, `GraphEdge`, `TreeChild`, or `BodyMember`

#### Scenario: GE modifier to movement adapter
- **GIVEN** a future adapter reads `GameplayModifierAggregate`
- **WHEN** it influences movement
- **THEN** it produces approved typed movement parameters or movement contributions
- **AND** Movement Core does not compare concrete GE spec ids
- **AND** Movement Core remains responsible only for movement contribution reduction and movement solve semantics

#### Scenario: Behavior outcome to GE apply adapter
- **GIVEN** a future behavior rule or result needs to apply a Gameplay Effect
- **WHEN** it crosses into GE
- **THEN** it creates an approved `GameplayEffectApplyRequest` or equivalent apply intent
- **AND** it does not create or mutate `ActiveGameplayEffect` directly

#### Scenario: GE relation intent to Relation Protocol adapter
- **GIVEN** a future GE state or derived view implies a relation change
- **WHEN** a relation adapter handles that intent
- **THEN** it submits an approved Relation Protocol command
- **AND** it does not write `GraphEdge`, `TreeChild`, `BodyMember`, or relation dirty tags directly

#### Scenario: GE body relation intent to relation adapter
- **GIVEN** a GE derived tag view implies entity E should participate in a Body scope
- **WHEN** a gameplay body relation adapter handles that intent
- **THEN** it submits approved scoped BodySource grant or release input
- **AND** it does not write `BodySourceTag<TScope>`, `BodyDirtyTag<TScope>`, `BodyMember`, or `BodyMemberOwner<TScope>` directly

#### Scenario: GE trigger adapter emits behavior starts only
- **GIVEN** an approved GE Trigger Adapter reads active effects or GE derived views
- **WHEN** it applies trigger output
- **THEN** it creates standard `BehaviorStartRequest`
- **AND** it does not create `BehaviorRequest` directly
- **AND** it does not execute Behavior VM instructions
- **AND** it does not write `BehaviorResult`
- **AND** it does not write Grid, Relation, Body, GE source, or Presentation authority facts

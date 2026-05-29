# gameplay-pipeline-contract Specification

## Purpose
TBD - created by archiving change define-gameplay-pipeline-contract. Update Purpose after archive.
## Requirements
### Requirement: Gameplay Pipeline Stage Contract

Gameplay Pipeline Contract SHALL define the project-level stage language for gameplay work as Input / Runtime, Request, Gate, Resolve, Rule Producer / Rule Module, Plan, Arbitration, Commit, Result, State Update, Adapter / Bridge, Relation Update, and Presentation Read. Existing modules SHALL be documented against these stages without creating a new parallel runtime pipeline.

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
- **AND** Relation Protocol command systems, Graph lifecycle, and Body lifecycle map to Relation Update
- **AND** Presentation systems map to Presentation Read

#### Scenario: Contract does not create a new pipeline
- **WHEN** this contract is applied
- **THEN** no new EventBus, hidden queue, AbilitySystemComponent, independent Motion layer, private Commit path, or private Presentation rendering path is introduced
- **AND** existing approved TickPipeline authorization remains the execution boundary for runtime work

### Requirement: Gameplay State And State Views

Gameplay State SHALL represent authoritative or derived gameplay state that can be read by approved gates, adapters, rule modules, or presentation readers without becoming a behavior entry point. Derived state views SHALL remain traceable to their source authority and SHALL NOT become new authority sources.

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

### Requirement: Request And Gate Boundary

Gameplay requests SHALL express intended work without writing authoritative facts. Gate stages SHALL decide whether a request may continue based on approved current state, lifecycle, readiness, resource, tag, cooldown, or cost inputs, and SHALL NOT perform world consequence solving or authority commits.

#### Scenario: Requests are intent only
- **WHEN** a gameplay request such as `BehaviorRequest`, `GameplayEffectApplyRequest`, `GameplayEffectRemoveRequest`, or a Relation Protocol command is created
- **THEN** the request records intended work
- **AND** it does not itself write Grid, Tree, Graph, Body, Attribute, GE active state, Destroy, Result, or Presentation authority facts

#### Scenario: Gate can reject without solving consequences
- **WHEN** an approved gate rejects a request
- **THEN** it may write the approved terminal, rejected, or pending status for that request type
- **AND** it does not resolve target cells
- **AND** it does not produce consequence plans
- **AND** it does not write authoritative world facts
- **AND** final behavior result emission remains owned by request-result lifecycle when the request is a `BehaviorRequest`

#### Scenario: New gates require approved inputs
- **WHEN** a future tag, cooldown, cost, immunity, lifecycle, or resource gate is introduced
- **THEN** it declares which state views or authority facts it reads
- **AND** it does not become a second resolver, rule module, or commit path

### Requirement: Adapter And Bridge Boundary

Gameplay adapters and bridges SHALL translate approved state, request, result, or rule output into approved inputs for another existing stage. They SHALL NOT create new authority paths, bypass TickPipeline, or directly mutate source authority behind derived views.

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

### Requirement: Authority Ownership Contract

Each authoritative fact type SHALL have a single approved owner path. Future features SHALL introduce new authority owners through OpenSpec before writing new facts, and existing modules SHALL NOT write facts outside their approved ownership.

#### Scenario: Existing authority ownership remains explicit
- **WHEN** gameplay systems write authoritative facts
- **THEN** `GridPosition` writes remain owned by Behavior Commit
- **AND** Relation facts remain owned by Relation Protocol and Relation systems
- **AND** Body membership remains owned by Relation Body lifecycle
- **AND** `ActiveGameplayEffect` remains owned by GE lifecycle
- **AND** `BehaviorResult` remains owned by request-result lifecycle
- **AND** Presentation materialization remains display state only

#### Scenario: Future Attribute authority is not implied
- **WHEN** a future feature needs Attribute base/current, damage, heal, cost, or cooldown value commits
- **THEN** it introduces an Attribute authority or commit path through a separate approved OpenSpec change
- **AND** GE modifier aggregate is not treated as Attribute current value authority

#### Scenario: Presentation never owns authority
- **WHEN** Presentation reads state views, result cues, or future gameplay cues
- **THEN** it may create or update presentation-only display data
- **AND** it does not write Domain, Behavior, GE, Attribute, Relation, or Destroy authority facts

### Requirement: GAS Concept Landing Contract

GAS-inspired concepts MAY be borrowed as semantics, but each concept SHALL land in an approved project stage and SHALL NOT require adopting a central AbilitySystemComponent shape.

#### Scenario: Tags and effects land in gameplay state and gates
- **WHEN** GameplayTag, GameplayEffect, ActiveGameplayEffect, duration policy, stacking, immunity, or activation-blocked semantics are introduced
- **THEN** they are mapped to Gameplay State, State Views, Apply Gates, or Request Gates
- **AND** they do not bypass the existing request, rule, commit, and result stages

#### Scenario: Modifiers and attributes land in state and typed authority
- **WHEN** Modifier, Attribute, cost, cooldown, damage, or heal semantics are introduced
- **THEN** they are mapped to gameplay state views, typed rule modules, apply gates, or a future Attribute authority / commit path
- **AND** Movement Reducer is not reused as a generic GE / Attribute / Tag aggregator

#### Scenario: Execution and cues land in rule or presentation stages
- **WHEN** ExecutionCalculation, periodic execution, triggered execution, granted ability, or GameplayCue semantics are introduced
- **THEN** execution semantics are mapped to approved rule modules, effect executors, requests, or adapters
- **AND** cue semantics are mapped to Presentation cue adapters
- **AND** neither execution nor cue semantics directly write unrelated authority facts

### Requirement: Contract Documentation And Regression Tests

Gameplay Pipeline Contract SHALL be recorded in Goal and Path documentation and SHALL include EditMode regression coverage or explicit reuse of existing EditMode tests to prove existing modules obey the contract.

#### Scenario: Documentation records dependencies
- **WHEN** this contract is applied
- **THEN** `docs/Goal` and `docs/Path` contain a Gameplay Pipeline Contract document
- **AND** related GE, Behavior, Movement, Commit, Relation, and Presentation Path documents record bidirectional dependencies where they directly rely on the contract

#### Scenario: Contract tests verify no authority bypass
- **WHEN** contract EditMode tests run
- **THEN** they verify or reuse existing tests verifying GE does not create `BehaviorRequest` or write Grid, Tree, Graph, Body, or Presentation authority
- **AND** they verify or reuse existing tests verifying Behavior resolver, claim, consequence, plan, and commit boundaries do not create private result or authority paths
- **AND** they verify or reuse existing tests verifying Presentation does not write Domain or Gameplay authority facts

#### Scenario: No concrete gameplay loop is required
- **WHEN** this contract change is implemented
- **THEN** it does not need to implement Rooted blocks Move, cooldown, cost, damage, granted ability, or attribute gameplay
- **AND** those features remain separate future OpenSpec changes

### Requirement: Same Tick Gameplay Relation Ordering

Gameplay Pipeline SHALL order GE view rebuild, gameplay relation adapters, Relation Protocol command systems, Relation Graph / Body lifecycle, and Behavior resolver so approved GE relation and BodySource changes can be observed by Behavior in the same ActiveGameplay tick.

#### Scenario: RigidBody source GE is visible before Behavior resolve
- **GIVEN** a GE apply request grants `BodySource.Rigid` to entity E
- **AND** the current tick contains ActiveGameplay
- **WHEN** the tick processes state update, adapters, relation update, and Behavior resolve
- **THEN** GE view rebuild happens before the Gameplay RigidBody relation adapter
- **AND** BodySource grant resolution and Relation Protocol source command systems run before Behavior resolver
- **AND** Behavior resolver can observe the resulting `Body<RigidBodyScopeTag>` if lifecycle prerequisites are satisfied

#### Scenario: RigidBody port and source GE can compose in one tick
- **GIVEN** two adjacent entities receive GE tags for `BodySource.Rigid` and complementary `Port.*` edge marker tags in the same ActiveGameplay tick
- **WHEN** gameplay relation adapters and Relation systems run
- **THEN** source grants, hard edge request, graph lifecycle, and rigid Body lifecycle are ordered before Behavior resolver
- **AND** Behavior resolver can observe one `Body<RigidBodyScopeTag>` containing both members when all Relation commands are valid

#### Scenario: Same tick ordering does not bypass authority owners
- **WHEN** same tick gameplay relation ordering is implemented
- **THEN** GE lifecycle still owns `ActiveGameplayEffect`
- **AND** Relation Protocol still owns source and graph commands
- **AND** Relation Body lifecycle still owns Body materialization
- **AND** Behavior Commit remains the only writer of `GridPosition`

### Requirement: DOTS Burst-friendly Refactors Preserve Gameplay Pipeline

DOTS / Burst-friendly refactors SHALL preserve the project Gameplay Pipeline stage contract. Performance refactors MAY change internal data collection, decision, and apply structure, but SHALL NOT introduce a new gameplay pipeline, authority source, request entry, or presentation path.

#### Scenario: Hot path refactor preserves stage ownership
- **WHEN** GridSpatialIndex, Movement Reducer, Movement Solve, or Movement Plan Build is refactored for Burst-friendly execution
- **THEN** each module remains mapped to its existing Gameplay Pipeline stage
- **AND** `GridPosition` authority remains owned by Commit
- **AND** `ActiveGameplayEffect` authority remains owned by GE lifecycle
- **AND** Relation facts remain owned by Relation Protocol and Relation systems
- **AND** `BehaviorResult` remains owned by request-result lifecycle

#### Scenario: Collect decide apply does not create a new stage
- **WHEN** an existing system internally splits into collect / decide / apply code
- **THEN** that split is treated as an implementation detail inside the approved stage
- **AND** it does not create a new public stage, hidden request queue, EventBus, or alternate Commit path

#### Scenario: Burst-friendly logic reads approved snapshots
- **GIVEN** a Burst-friendly decision needs gameplay state, relation state, grid state, or behavior state
- **WHEN** the decision runs
- **THEN** it reads only snapshots or unmanaged inputs collected from approved authority facts or derived views
- **AND** it does not mutate the source authority or derived view directly


## MODIFIED Requirements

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

## ADDED Requirements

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

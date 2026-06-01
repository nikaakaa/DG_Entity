## MODIFIED Requirements

### Requirement: Gameplay Pipeline Stage Contract

Gameplay Pipeline Contract SHALL define the project-level stage language for gameplay work as Input / Runtime, Request, Gate, Resolve, Rule Producer / Rule Module, Plan, Arbitration, Commit, Result, State Update, Adapter / Bridge, Relation Update, and Presentation Read. Existing modules SHALL be documented against these stages without creating a new parallel runtime pipeline. GE structural refactors SHALL preserve this stage mapping: GE core lifecycle remains State Update, GE Trigger Adapter remains Adapter / Bridge, and concrete gameplay relation adapters remain Adapter / Bridge feeding Relation Update.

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
- **AND** GE Trigger Adapter maps to Adapter / Bridge when it translates GE state or derived views into `BehaviorStartRequest`
- **AND** Gameplay Relation adapters map to Adapter / Bridge when they translate GE views into Relation Protocol or BodySource inputs
- **AND** Relation Protocol command systems, Graph lifecycle, and Body lifecycle map to Relation Update
- **AND** Presentation systems map to Presentation Read

#### Scenario: Contract does not create a new pipeline
- **WHEN** this contract is applied or GE files are structurally refactored
- **THEN** no new EventBus, hidden queue, AbilitySystemComponent, independent Motion layer, private Commit path, private Presentation rendering path, or second TickPipeline is introduced
- **AND** existing approved TickPipeline authorization remains the execution boundary for runtime work

#### Scenario: GE structure refactor preserves aggregation points
- **WHEN** GE runtime code is organized by structural seam
- **THEN** GE core lifecycle still owns only GE State Update
- **AND** GE Trigger Adapter remains the single Adapter / Bridge aggregation point for GE-to-Behavior starts
- **AND** concrete gameplay relation adapters remain the Adapter / Bridge aggregation points for GE-to-Relation inputs

### Requirement: Adapter And Bridge Boundary

Gameplay adapters and bridges SHALL translate approved state, request, result, or rule output into approved inputs for another existing stage. They SHALL NOT create new authority paths, bypass TickPipeline, or directly mutate source authority behind derived views. GE Trigger Adapter SHALL translate GE state or derived views into standard `BehaviorStartRequest` only after collecting, deduplicating, and applying configured trigger policy. GE relation adapters SHALL translate GE derived tag views into Relation Protocol commands or scoped BodySource grant inputs without becoming Relation authority.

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

#### Scenario: Adapter file moves do not change stage ownership
- **WHEN** trigger or relation adapter source files are moved to clearer folders
- **THEN** their update order and TickPipeline authorization remain equivalent
- **AND** their output remains approved request or start input for existing downstream stages

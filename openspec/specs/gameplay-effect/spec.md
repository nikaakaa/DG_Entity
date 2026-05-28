# gameplay-effect Specification

## Purpose
TBD - created by archiving change add-gameplay-effect-v0. Update Purpose after archive.
## Requirements
### Requirement: Gameplay Effect Authority Boundary

Gameplay Effect v0 SHALL represent active gameplay effects as authoritative gameplay state under `Service/Gameplay` while keeping behavior execution, relation lifecycle, movement solving, and final fact commits in their existing approved systems.

#### Scenario: Active effect is authoritative state

- **WHEN** a gameplay effect is successfully applied
- **THEN** the world contains an `ActiveGameplayEffect` or equivalent active effect entity
- **AND** the active effect records source, instigator, target, spec, start tick, expire tick, and state
- **AND** Behavior Runtime does not store the active effect as runtime stack state

#### Scenario: GE does not bypass existing authority systems

- **WHEN** Gameplay Effect systems apply, expire, remove, rebuild tag views, or rebuild modifier views
- **THEN** they do not directly write `GridPosition`
- **AND** they do not directly write `TreeChild`
- **AND** they do not directly write `GraphEdge`
- **AND** they do not directly write `BodyMember`
- **AND** they do not create `BehaviorRequest`
- **AND** they do not write Presentation authority state

### Requirement: Gameplay Effect Apply Request

Gameplay Effect v0 SHALL apply effects through request data consumed only during authorized ActiveGameplay ticks.

#### Scenario: Apply waits without ActiveGameplay

- **GIVEN** a pending `GameplayEffectApplyRequest`
- **WHEN** the current tick does not contain ActiveGameplay
- **THEN** no active effect is created
- **AND** the apply request remains pending

#### Scenario: Apply creates active effect

- **GIVEN** a pending `GameplayEffectApplyRequest` references an existing spec and available target
- **AND** the current simulation tick is T
- **WHEN** an ActiveGameplay tick consumes the request
- **THEN** an active effect is created for the target
- **AND** the active effect start tick is T
- **AND** the active effect expire tick is derived from the spec duration
- **AND** the apply request is consumed

#### Scenario: Invalid apply is deterministic

- **GIVEN** a pending apply request references a missing spec or unavailable target
- **WHEN** an ActiveGameplay tick consumes the request
- **THEN** no active effect is created
- **AND** the request is consumed or marked failed deterministically

### Requirement: Gameplay Effect Duration And Removal

Gameplay Effect v0 SHALL use `SimulationTick` for finite duration and SHALL support explicit removal by active effect entity.

#### Scenario: Finite duration expires by tick

- **GIVEN** an active effect has expire tick E
- **WHEN** the current simulation tick is at least E
- **AND** the current tick contains ActiveGameplay
- **THEN** the active effect is marked expired or removed
- **AND** its tag and modifier contributions are removed from derived views
- **AND** cleanup proceeds through EntityLifecycle

#### Scenario: Infinite duration does not expire by tick

- **GIVEN** an active effect was applied from a spec with `DurationTicks = 0`
- **WHEN** later ActiveGameplay ticks run
- **THEN** the active effect remains active until an explicit remove request or lifecycle destruction

#### Scenario: Remove request removes active effect

- **GIVEN** an active effect exists
- **AND** a remove request targets that active effect entity
- **WHEN** an ActiveGameplay tick consumes the remove request
- **THEN** the active effect is marked removed
- **AND** its tag and modifier contributions are removed from derived views
- **AND** the remove request is consumed

### Requirement: Gameplay Effect Static Spec Provider

Gameplay Effect v0 SHALL use a deterministic static spec provider for initial runtime and tests while preserving a future Luban-backed provider boundary.

#### Scenario: Static spec defines duration tags and modifiers

- **GIVEN** a static GE spec exists
- **WHEN** an apply request references that spec id
- **THEN** GE systems can read duration ticks, granted tags, modifiers, and priority from the provider
- **AND** runtime systems do not depend on Luban data directly

#### Scenario: Missing spec does not apply

- **GIVEN** an apply request references an unknown spec id
- **WHEN** an ActiveGameplay tick consumes the request
- **THEN** no active effect is created
- **AND** no tag or modifier contribution is produced

### Requirement: Gameplay Tags Granted By Effects

Gameplay Effect v0 SHALL support granted gameplay tags as id-based effect contributions and SHALL expose a target-owned derived tag count view.

#### Scenario: Granted tag appears while effect is active

- **GIVEN** an active effect grants tag X
- **WHEN** tag view rebuilds
- **THEN** the target has an owned tag view entry for X
- **AND** the count for X includes that active effect's contribution

#### Scenario: Shared tag counts multiple active effects

- **GIVEN** two active effects on the same target both grant tag X
- **WHEN** tag view rebuilds
- **THEN** the target has one owned tag view entry for X
- **AND** the count for X is 2

#### Scenario: Removing one effect keeps remaining tag contribution

- **GIVEN** two active effects on the same target both grant tag X
- **WHEN** one effect expires or is removed
- **AND** tag view rebuilds
- **THEN** the target still has tag X
- **AND** the count for X is 1

#### Scenario: Tag matching is exact in v0

- **GIVEN** a target owns tag `State.Rooted`
- **WHEN** v0 tag lookup checks `State`
- **THEN** it does not match through hierarchy
- **AND** hierarchy or query expression matching requires a future change

### Requirement: Gameplay Effect Modifiers

Gameplay Effect v0 SHALL support deterministic integer modifiers with Add and Override operations and SHALL expose target-owned derived modifier aggregates.

#### Scenario: Add modifiers sum by channel

- **GIVEN** a target has active effects with Add modifiers on channel C
- **WHEN** modifier view rebuilds
- **THEN** the aggregate for C contains the sum of those Add values

#### Scenario: Override modifier uses priority

- **GIVEN** a target has multiple active effects with Override modifiers on channel C
- **WHEN** modifier view rebuilds
- **THEN** the aggregate for C selects the Override value from the highest priority modifier

#### Scenario: Override tie break is deterministic

- **GIVEN** a target has multiple same-priority Override modifiers on channel C
- **WHEN** modifier view rebuilds
- **THEN** the selected Override value is chosen using stable spec id and active effect id ordering
- **AND** the result does not depend on ECS query order

#### Scenario: Modifier view is not full Attribute

- **WHEN** GE v0 modifier systems run
- **THEN** they do not create Attribute base/current values
- **AND** they do not apply clamp, damage, healing, cost, cooldown, or final Attribute commit

### Requirement: Gameplay Effect v0 Excludes Execution Features

Gameplay Effect v0 SHALL reserve periodic and triggered execution for future changes and SHALL NOT automatically create behavior requests.

#### Scenario: Active effect does not create behavior request

- **GIVEN** an active effect exists
- **WHEN** GE v0 lifecycle, tag, and modifier systems run
- **THEN** no `BehaviorRequest` is created by GE systems

#### Scenario: Periodic behavior requires future approval

- **WHEN** a future effect needs to deal damage, pulse movement, spawn entities, or trigger relation changes periodically
- **THEN** a future `PeriodicGameplayEffectExecutor` or equivalent shall be introduced by a separate OpenSpec change
- **AND** that executor shall create standard requests or approved typed facts through existing pipelines

### Requirement: Gameplay Effect Relationship To Behavior And Relation

Gameplay Effect v0 SHALL provide stable tag and modifier views that other systems may read without making those systems depend on concrete effect specs. Relation-related GE state SHALL only affect Relation by being read by approved adapters that submit Relation Protocol commands or scoped BodySource grant inputs.

#### Scenario: Behavior reads views instead of specs
- **GIVEN** a movement rule needs to know whether a target has movement tags or push modifiers
- **WHEN** the rule reads gameplay state
- **THEN** it reads owned tag or modifier aggregate views through an approved movement query
- **AND** it does not compare against concrete GE spec ids

#### Scenario: Relation adapter reads GE view
- **GIVEN** an effect grants relation-related port tags
- **WHEN** an approved Relation adapter handles that view
- **THEN** the adapter may submit Relation Protocol commands
- **AND** GE itself still does not create `GraphEdge`
- **AND** GE itself still does not write `BodyMember`

#### Scenario: Body relation adapter reads GE view
- **GIVEN** an effect grants `BodySource.Rigid`, `Port.*`, or `BodySource.Health`
- **WHEN** an approved gameplay body relation adapter handles that view
- **THEN** it may submit scoped BodySource grant or release inputs
- **AND** it may submit approved graph commands for rigid body port connectivity
- **AND** GE itself still does not write `BodySourceTag<TScope>`
- **AND** GE itself still does not write `BodyDirtyTag<TScope>`

### Requirement: Gameplay Effect Port Tag View

Gameplay Effect SHALL be allowed to express directional port state as granted gameplay tags on a target entity, while keeping relation creation outside GE lifecycle systems.

#### Scenario: Port GE grants direction tag
- **GIVEN** a GE spec grants a direction port tag such as `Port.Right`
- **AND** a `GameplayEffectApplyRequest` targets an available grid fixture
- **WHEN** an ActiveGameplay tick applies the effect and rebuilds the GE view
- **THEN** the target has an `OwnedGameplayTag` entry for that direction port
- **AND** the active effect records the target, source, instigator, spec, start tick, and duration using existing GE state

#### Scenario: Port GE does not create relation facts
- **GIVEN** a GE spec grants any direction port tag
- **WHEN** GE apply, lifecycle, and view rebuild systems process that effect
- **THEN** GE systems do not create `GraphCreateRequest`
- **AND** GE systems do not write `GraphEdge`
- **AND** GE systems do not write `BodyMember`
- **AND** GE systems do not create `BehaviorRequest`

### Requirement: Gameplay Effect Tag View Query

Gameplay Effect SHALL provide a small read-only tag view query helper for exact `OwnedGameplayTag` checks so bridges and rules can consume GE tag views without depending on concrete specs or active effect internals.

#### Scenario: Query reads owned tag view
- **GIVEN** a target has an `OwnedGameplayTag` entry for `Port.Right` with count greater than zero
- **WHEN** a caller checks the target for `Port.Right` through the tag view query helper
- **THEN** the query returns true
- **AND** it does not read `ActiveGameplayEffect`
- **AND** it does not compare concrete GE spec ids

#### Scenario: Query remains exact
- **GIVEN** a target has an `OwnedGameplayTag` entry for `Port.Right`
- **WHEN** a caller checks a different tag id
- **THEN** the query returns false
- **AND** it does not perform hierarchy or parent-prefix matching

#### Scenario: Query is read-only
- **WHEN** a caller checks any tag through the tag view query helper
- **THEN** the helper does not add, remove, or modify `OwnedGameplayTag`
- **AND** it does not add, remove, or modify `GameplayEffectViewDirty`

#### Scenario: Query remains gameplay-agnostic
- **WHEN** GE tag query helper source is inspected
- **THEN** it does not define Port, Rooted, Pushable, or other concrete gameplay tag semantics
- **AND** concrete gameplay modules define their own tag constants and GE specs outside GE core lifecycle

### Requirement: Gameplay Body Relation Tag Adapter

Gameplay Effect SHALL allow concrete gameplay relation adapters to translate exact owned gameplay tags into scoped BodySource grants or Relation Protocol graph commands while keeping GE core lifecycle systems generic and non-authoritative over Relation facts. Body source tags and upper-level port edge markers SHALL be handled by concrete body relation adapters rather than by a separate Port relation layer.

#### Scenario: Rigid source gameplay tag grants rigid source input
- **GIVEN** target entity E has `OwnedGameplayTag` for `BodySource.Rigid` with count greater than zero
- **WHEN** the Gameplay RigidBody relation adapter runs during ActiveGameplay
- **THEN** it submits or maintains a `BodySourceGrant<RigidBodyScopeTag>` input for E
- **AND** it does not directly add `BodySourceTag<RigidBodyScopeTag>`
- **AND** it does not write `BodyMember`

#### Scenario: Health source gameplay tag grants health source input
- **GIVEN** target entity E has `OwnedGameplayTag` for `BodySource.Health` with count greater than zero
- **WHEN** the Gameplay HealthBody relation adapter runs during ActiveGameplay
- **THEN** it submits or maintains a `BodySourceGrant<HealthBodyScopeTag>` input for E
- **AND** it does not infer `BodySourceGrant<RigidBodyScopeTag>`

#### Scenario: Missing tag releases only adapter grant
- **GIVEN** the Gameplay RigidBody relation adapter previously granted `BodySourceGrant<RigidBodyScopeTag>` for entity E from `BodySource.Rigid`
- **AND** E no longer has `OwnedGameplayTag` for `BodySource.Rigid`
- **WHEN** the RigidBody relation adapter runs during ActiveGameplay
- **THEN** it submits or performs release of that adapter-owned grant
- **AND** it does not remove other grant keys for E
- **AND** it does not directly remove `BodySourceTag<RigidBodyScopeTag>`

#### Scenario: Port marker creates hard edge intent
- **GIVEN** adjacent entities A and B have complementary owned gameplay tags such as `Port.Right` and `Port.Left`
- **WHEN** the Gameplay RigidBody relation adapter runs during ActiveGameplay
- **THEN** it submits `GraphCreateRequest` carrying `HardEdgeTag` through Relation Protocol
- **AND** it does not write `GraphEdge`
- **AND** it does not introduce a separate Port relation layer

#### Scenario: Adapter remains gameplay-specific
- **WHEN** GE lifecycle source files are inspected
- **THEN** GE core does not define `BodySource.Rigid`, `Port.*`, `BodySource.Health`, `RigidBodyScopeTag`, or `HealthBodyScopeTag`
- **AND** those mappings live in concrete gameplay relation adapter code

#### Scenario: GE uses shared tag abstraction
- **WHEN** GE systems write or rebuild gameplay tag views
- **THEN** they use shared gameplay tag abstractions from `Service/Gameplay/Tag`
- **AND** they do not own concrete marker catalogs

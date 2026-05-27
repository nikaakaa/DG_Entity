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

Gameplay Effect v0 SHALL provide stable tag and modifier views that other systems may read without making those systems depend on concrete effect specs.

#### Scenario: Behavior reads views instead of specs

- **GIVEN** a movement rule needs to know whether a target is rooted or has push weight modifiers
- **WHEN** the rule reads gameplay state
- **THEN** it reads owned tag or modifier aggregate views
- **AND** it does not compare against concrete GE spec ids

#### Scenario: Relation bridge is future work

- **GIVEN** an effect grants relation-related tags or modifiers
- **WHEN** GE v0 is implemented
- **THEN** no `GraphEdge` is created by GE itself
- **AND** a future Relation bridge may read GE views and submit Relation Protocol commands through a separate OpenSpec change


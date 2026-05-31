## ADDED Requirements

### Requirement: Gameplay Effect Static Config Tables
Gameplay Effect SHALL support Excel / Luban static configuration tables that generate runtime-consumable effect definition data. Runtime GE systems SHALL consume generated provider or catalog data and SHALL NOT parse Excel, Luban JSON, string ids, editor objects, or reflection metadata during normal gameplay ticks.

#### Scenario: GE tables generate runtime provider data
- **GIVEN** Excel tables define GE definitions, granted tags, and modifiers
- **WHEN** the GE static configuration generation pipeline runs
- **THEN** it produces runtime-consumable provider or catalog data for `GameplayEffectSpec`
- **AND** the generated data uses numeric ids resolved from explicit IdRegistry rows
- **AND** runtime GE apply systems can resolve duration, priority, granted tags, and modifiers from generated data

#### Scenario: GE table source avoids wide runtime-value columns
- **WHEN** GE table schemas are inspected
- **THEN** effect identity, duration, granted tags, modifiers, stack policy, and refresh policy are static fields
- **AND** runtime values such as target entity, current tick, movement direction, current cell, blocker, winner, correction vector, resolver output, and plan output are not table fields

#### Scenario: Runtime does not read GE source tables
- **WHEN** GE apply, lifecycle, view rebuild, or trigger adapter systems run during normal ticks
- **THEN** they do not read Excel files
- **AND** they do not read Luban JSON files
- **AND** they do not parse string business ids
- **AND** they consume generated numeric runtime data or already-created ECS state

### Requirement: Gameplay Effect Trigger Adapter
Gameplay Effect SHALL allow approved trigger adapters to translate configured GE lifecycle or state-view trigger candidates into standard `BehaviorStartRequest` entities after GE state and view rebuild have run. GE core lifecycle systems SHALL NOT create behavior starts directly, and trigger adapters SHALL aggregate candidates before applying starts.

#### Scenario: Trigger adapter creates standard behavior start
- **GIVEN** an active GE matches a configured trigger binding
- **AND** the trigger binding references a valid `BehaviorDefinitionId`
- **WHEN** the GE Trigger Adapter runs after GE state and view rebuild
- **THEN** it may create a standard `BehaviorStartRequest`
- **AND** the started behavior is executed by the existing Behavior VM
- **AND** downstream behavior requests still use the existing request, resolver, module, plan, commit, and result lifecycle path

#### Scenario: Trigger adapter is the aggregation point
- **GIVEN** multiple active effects produce trigger candidates for the same target in the same tick
- **WHEN** the GE Trigger Adapter collects those candidates
- **THEN** it reduces or deduplicates them using configured trigger policy and a deterministic key
- **AND** the first version key is `Target + TriggerEventId + BehaviorDefinitionId + Tick` unless an approved policy says otherwise
- **AND** behavior starts are not emitted directly from each active effect iteration

#### Scenario: Trigger adapter does not own authority facts
- **WHEN** a GE Trigger Adapter processes trigger candidates
- **THEN** it does not write `GridPosition`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `RopeEdgeTag`
- **AND** it does not write `BodyMember`
- **AND** it does not mutate `ActiveGameplayEffect`
- **AND** it does not create `BehaviorRequest` directly
- **AND** it does not write `BehaviorResult`

### Requirement: Gameplay Effect Trigger Static Config
Gameplay Effect trigger behavior SHALL be configured through static trigger binding data that references ids for effect, trigger event, behavior definition, target binding, and policy. Trigger configuration SHALL NOT carry runtime query results or module-specific execution payloads.

#### Scenario: Trigger binding references behavior definition by id
- **GIVEN** a trigger binding row references a GE id, trigger event id, and behavior definition id
- **WHEN** static configuration generation validates the row
- **THEN** the GE id resolves as a gameplay effect id
- **AND** the trigger event resolves as a trigger event id
- **AND** the behavior definition resolves as a behavior definition id
- **AND** invalid or mismatched id kinds fail generation

#### Scenario: Trigger binding does not carry runtime module payload
- **WHEN** trigger binding table fields are inspected
- **THEN** they may include period ticks, delay ticks, owner binding id, anchor binding id, target binding id, and policy id
- **AND** they do not include runtime movement direction
- **AND** they do not include target entity values
- **AND** they do not include rope endpoints
- **AND** they do not include resolver candidates, blockers, winners, or correction vectors

#### Scenario: Trigger timing uses simulation ticks
- **GIVEN** a trigger binding has period or delay data
- **WHEN** trigger scheduling is evaluated
- **THEN** it uses `SimulationTick`
- **AND** it does not use frame count, wall-clock time, or MonoBehaviour update timing

### Requirement: Ropeable As GE Granted Tag
Ropeable SHALL be expressed as a GE granted gameplay tag for formal data. RopeConstraint and other movement modules may read `OwnedGameplayTag(Ropeable)` through approved read-only semantic queries, but GE lifecycle SHALL NOT execute rope solving or movement contribution generation.

#### Scenario: Ropeable GE grants tag view
- **GIVEN** a GE spec grants the `Ropeable` gameplay tag
- **WHEN** the effect is applied to target E and GE view rebuild runs
- **THEN** E has an `OwnedGameplayTag(Ropeable)` view entry
- **AND** the source authority remains the active effect and static GE spec data

#### Scenario: RopeConstraint consumes Ropeable read-only
- **GIVEN** endpoint E has `OwnedGameplayTag(Ropeable)`
- **WHEN** RopeConstraint evaluates whether E may receive rope correction
- **THEN** it may read the tag through an approved read-only query
- **AND** it does not compare concrete GE spec ids
- **AND** it does not mutate `OwnedGameplayTag` or `ActiveGameplayEffect`

#### Scenario: GE does not solve rope
- **WHEN** GE apply, lifecycle, view rebuild, or trigger systems process an effect that grants `Ropeable`
- **THEN** GE systems do not traverse `RopeEdgeTag`
- **AND** they do not compute rope distance
- **AND** they do not write `BehaviorMovementContribution`
- **AND** they do not write `GridPosition`
- **AND** rope correction remains owned by the Movement RopeConstraint module

## MODIFIED Requirements

### Requirement: Gameplay Effect Static Spec Provider

Gameplay Effect SHALL use deterministic static spec data for runtime and tests while preserving an Excel / Luban-backed provider boundary. Generated table data SHALL be the formal production source once GE static configuration tables are introduced; any C# static registry that remains SHALL be treated as test or migration support and SHALL NOT create a second runtime semantics path.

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

#### Scenario: Generated provider replaces production registry path
- **GIVEN** GE static config tables have generated runtime provider data
- **WHEN** `GameplayEffectApplySystem` resolves a spec id during normal runtime
- **THEN** it resolves through generated provider or an approved provider interface
- **AND** C# registry data is not required for production configured effects
- **AND** tests may still register isolated specs without changing production provider semantics

### Requirement: Gameplay Effect v0 Excludes Execution Features

Gameplay Effect core lifecycle SHALL NOT automatically create behavior requests or execute gameplay consequences. Periodic or triggered execution MAY be introduced only through an approved GE Trigger Adapter that creates standard `BehaviorStartRequest` entities after aggregation and then lets the existing Behavior VM and behavior pipeline own execution.

#### Scenario: Active effect does not create behavior request

- **GIVEN** an active effect exists
- **WHEN** GE v0 lifecycle, tag, and modifier systems run
- **THEN** no `BehaviorRequest` is created by GE systems

#### Scenario: Periodic behavior requires future approval

- **WHEN** a future effect needs to deal damage, pulse movement, spawn entities, or trigger relation changes periodically
- **THEN** a future `PeriodicGameplayEffectExecutor` or equivalent shall be introduced by a separate OpenSpec change
- **AND** that executor shall create standard requests or approved typed facts through existing pipelines

#### Scenario: Trigger adapter starts behavior without bypassing VM
- **GIVEN** an approved GE Trigger Adapter exists
- **AND** a configured trigger binding matches an active effect or derived view
- **WHEN** the adapter emits execution intent
- **THEN** it creates `BehaviorStartRequest`
- **AND** it does not create `BehaviorRequest` directly
- **AND** it does not execute VM steps itself
- **AND** the created runtime follows existing Behavior Program Runtime semantics

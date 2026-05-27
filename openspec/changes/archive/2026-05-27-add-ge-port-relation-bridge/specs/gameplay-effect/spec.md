## ADDED Requirements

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

## MODIFIED Requirements

### Requirement: Gameplay Effect Relationship To Behavior And Relation

Gameplay Effect v0 SHALL provide stable tag and modifier views that other systems may read without making those systems depend on concrete effect specs. Relation-related GE state SHALL only affect Relation by being read by an approved bridge that submits Relation Protocol commands.

#### Scenario: Behavior reads views instead of specs
- **GIVEN** a movement rule needs to know whether a target is rooted or has push weight modifiers
- **WHEN** the rule reads gameplay state
- **THEN** it reads owned tag or modifier aggregate views
- **AND** it does not compare against concrete GE spec ids

#### Scenario: Relation bridge reads GE view
- **GIVEN** an effect grants relation-related port tags
- **WHEN** an approved Relation bridge handles that view
- **THEN** the bridge may submit Relation Protocol commands
- **AND** GE itself still does not create `GraphEdge`
- **AND** GE itself still does not write `BodyMember`

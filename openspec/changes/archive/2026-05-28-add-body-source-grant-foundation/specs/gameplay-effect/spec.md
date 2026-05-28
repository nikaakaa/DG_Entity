## ADDED Requirements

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

## MODIFIED Requirements

### Requirement: Gameplay Effect Relationship To Behavior And Relation

Gameplay Effect v0 SHALL provide stable tag and modifier views that other systems may read without making those systems depend on concrete effect specs. Relation-related GE state SHALL only affect Relation by being read by approved adapters that submit Relation Protocol commands or scoped BodySource grant inputs.

#### Scenario: Behavior reads views instead of specs
- **GIVEN** a movement rule needs to know whether a target has movement tags or push modifiers
- **WHEN** the rule reads gameplay state
- **THEN** it reads owned tag or modifier aggregate views through an approved movement query
- **AND** it does not compare against concrete GE spec ids

#### Scenario: Relation bridge reads GE view
- **GIVEN** an effect grants relation-related port tags
- **WHEN** an approved Relation bridge handles that view
- **THEN** the bridge may submit Relation Protocol commands
- **AND** GE itself still does not create `GraphEdge`
- **AND** GE itself still does not write `BodyMember`

#### Scenario: Body relation adapter reads GE view
- **GIVEN** an effect grants `BodySource.Rigid`, `Port.*`, or `BodySource.Health`
- **WHEN** an approved gameplay body relation adapter handles that view
- **THEN** it may submit scoped BodySource grant or release inputs
- **AND** it may submit approved graph commands for rigid body port connectivity
- **AND** GE itself still does not write `BodySourceTag<TScope>`
- **AND** GE itself still does not write `BodyDirtyTag<TScope>`

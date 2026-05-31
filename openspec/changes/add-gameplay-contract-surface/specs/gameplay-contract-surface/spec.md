## ADDED Requirements

### Requirement: Gameplay Contract Surface Boundary

Gameplay Contract Surface SHALL define the public semantic surface for gameplay code that needs to apply GE state, read GE-derived gameplay semantics, or translate gameplay semantics into approved adapters. It SHALL remain a thin contract layer and SHALL NOT introduce a new TickPipeline stage, EventBus, authority fact, persistent cache, or private behavior / relation / movement pipeline.

#### Scenario: Contract surface is a thin layer
- **WHEN** Gameplay Contract Surface runtime code is inspected
- **THEN** it exposes command helpers, semantic queries, marker catalogs, or adapter-facing contracts only
- **AND** it does not define a new ECS system group
- **AND** it does not create a new EventBus
- **AND** it does not own authoritative gameplay facts
- **AND** it does not cache cross-tick gameplay state

#### Scenario: Contract surface does not bypass existing owners
- **WHEN** a gameplay feature uses the contract surface
- **THEN** `ActiveGameplayEffect` remains owned by GE lifecycle
- **AND** Relation facts remain owned by Relation Protocol and Relation lifecycle systems
- **AND** Movement solving remains owned by Behavior Movement modules
- **AND** `GridPosition` remains owned by Commit
- **AND** Presentation state remains display-only

### Requirement: Gameplay Semantic Data Categories

Gameplay Contract Surface SHALL distinguish public semantic contracts, derived views, compatibility facts, and authoritative facts so gameplay modules do not mix GE tags, ECS component tags, and authority facts as interchangeable inputs.

#### Scenario: Public semantic contracts are the preferred dependency
- **WHEN** new gameplay code needs to apply an effect, read a gameplay tag, read a modifier, or ask whether an entity has a movement / rope / relation capability
- **THEN** it depends on an approved command helper, semantic query, capability query, marker catalog, or adapter contract
- **AND** it does not directly depend on GE lifecycle internals
- **AND** it does not directly depend on legacy compatibility ECS tags

#### Scenario: Derived views are read-only
- **GIVEN** a target has `OwnedGameplayTag` or `GameplayModifierAggregate`
- **WHEN** a contract query or approved adapter reads that data
- **THEN** the data is treated as a derived view
- **AND** the reader does not add, remove, or mutate the derived view
- **AND** the reader does not mutate `ActiveGameplayEffect` or provider data

#### Scenario: Compatibility facts are isolated
- **GIVEN** a legacy ECS compatibility fact such as `PushableTag`, `RopeableTag`, or a legacy Port alias exists
- **WHEN** gameplay code needs the corresponding semantic
- **THEN** only the approved compatibility query or adapter may read the legacy fact
- **AND** new gameplay modules do not directly read the legacy fact
- **AND** the long-term semantic remains represented by an approved marker id or generated GE state

#### Scenario: Authority facts keep their owners
- **WHEN** contract surface code or queries are inspected
- **THEN** they do not write `GridPosition`
- **AND** they do not write `GraphEdge`
- **AND** they do not write `BodySourceTag<TScope>`
- **AND** they do not write `BodyMember`
- **AND** they do not create `BehaviorRequest`
- **AND** they do not write Presentation authority state

### Requirement: Gameplay Effect Public Command Surface

Gameplay Contract Surface SHALL provide or reserve a public GE command surface that creates GE apply and remove requests without creating or mutating active effect authority directly.

#### Scenario: Apply command creates request only
- **WHEN** external gameplay code asks to apply GE spec S from source I to target T through the public command surface
- **THEN** a `GameplayEffectApplyRequest` or equivalent apply request is created
- **AND** no `ActiveGameplayEffect` is created by the command helper
- **AND** no `OwnedGameplayTag` or `GameplayModifierAggregate` is written by the command helper
- **AND** GE lifecycle remains responsible for consuming the request during an authorized ActiveGameplay tick

#### Scenario: Remove command creates request only
- **WHEN** external gameplay code asks to remove an active GE through the public command surface
- **THEN** a `GameplayEffectRemoveRequest` or equivalent remove request is created
- **AND** `ActiveGameplayEffect.State` is not changed by the command helper
- **AND** GE lifecycle remains responsible for removal during an authorized ActiveGameplay tick

#### Scenario: Command surface does not depend on static test registry
- **WHEN** production gameplay uses the public GE command surface
- **THEN** it does not require callers to register specs through `GameplayEffectStaticSpecRegistry`
- **AND** generated provider data remains the formal production spec source
- **AND** static registry usage remains test or migration support only

### Requirement: Gameplay Semantic Query Surface

Gameplay Contract Surface SHALL provide or reserve semantic query surfaces for exact gameplay tag and modifier reads so gameplay modules do not scan GE internals or compare concrete GE spec ids.

#### Scenario: Tag semantic query reads exact derived view
- **GIVEN** a target has `OwnedGameplayTag` for marker M with count greater than zero
- **WHEN** gameplay code checks marker M through the public semantic query
- **THEN** the query returns true
- **AND** it performs exact id matching only
- **AND** it does not compare concrete `GameplayEffectSpecId`
- **AND** it does not read `ActiveGameplayEffect`

#### Scenario: Modifier semantic query reads derived aggregate
- **GIVEN** a target has `GameplayModifierAggregate` for channel C
- **WHEN** gameplay code reads channel C through the public semantic query
- **THEN** the query returns the current add / override aggregate data
- **AND** it does not treat the aggregate as Attribute base or current authority
- **AND** it does not write Attribute, GE, Behavior, Relation, Grid, or Presentation facts

#### Scenario: New gameplay modules avoid direct GE buffer scans
- **WHEN** a new gameplay module needs gameplay state from GE
- **THEN** it reads through the semantic query surface or an approved capability query
- **AND** it does not directly scan `ActiveGameplayEffectGrantedTag`, `ActiveGameplayEffectModifier`, `OwnedGameplayTag`, or `GameplayModifierAggregate` unless it is implementing that query or an approved adapter

### Requirement: Concrete Marker Catalog Ownership

Gameplay Contract Surface SHALL assign concrete gameplay marker catalogs to the module that owns the semantic consumption boundary, while shared GameplayTag infrastructure remains marker-agnostic.

#### Scenario: GE core remains marker agnostic
- **WHEN** GE core lifecycle, provider, apply, remove, lifecycle, and view rebuild code is inspected
- **THEN** it does not define `BodySource.Rigid`, `BodySource.Health`, `Port.*`, `Movement.Pushable`, `Movement.TranslationLocked`, `Ropeable`, or other concrete gameplay marker meanings
- **AND** it only transports id-based granted tags and modifier channels from provider data into derived views

#### Scenario: Relation markers live with relation adapters
- **WHEN** relation source or port markers are defined
- **THEN** rigid-body relation markers live near the RigidBody gameplay relation adapter
- **AND** health-body relation markers live near the HealthBody gameplay relation adapter
- **AND** port markers do not create an independent Port relation layer

#### Scenario: Movement markers live with movement semantic queries
- **WHEN** movement capability markers such as pushable, translation locked, or ropeable are defined
- **THEN** they live near Movement semantic or RopeConstraint semantic query boundaries
- **AND** they are not defined by GE core lifecycle
- **AND** concrete movement modules consume them through capability queries rather than direct GE spec comparisons

### Requirement: Compatibility Marker Migration Boundary

Gameplay Contract Surface SHALL allow short-term compatibility markers only behind approved query or adapter boundaries and SHALL prevent new gameplay code from treating those markers as long-term public interfaces.

#### Scenario: Pushable compatibility stays inside movement query
- **GIVEN** legacy `PushableTag` remains available for migration
- **WHEN** Move / Push logic evaluates pushability
- **THEN** it may observe legacy `PushableTag` only through `MovementCapabilityQuery` or an equivalent approved query
- **AND** new Move / Push business systems do not directly read `PushableTag`
- **AND** long-term pushability may be expressed by `Movement.Pushable` gameplay marker id

#### Scenario: Ropeable compatibility stays inside rope query
- **GIVEN** legacy `RopeableTag` remains available for migration
- **WHEN** RopeConstraint logic evaluates ropeability
- **THEN** it may observe legacy `RopeableTag` only through `RopeConstraintCapabilityQuery` or an equivalent approved query
- **AND** new rope business systems do not directly read `RopeableTag`
- **AND** long-term ropeability may be expressed by a rope or movement gameplay marker id granted through GE data

#### Scenario: Port aliases remain compatibility only
- **GIVEN** legacy `GameplayPortTagIds`, `GameplayPortEffectSpecIds`, or `PortEffectSpecRegistration` aliases remain available
- **WHEN** runtime code applies or checks rigid port semantics
- **THEN** the formal owner remains the RigidBody relation marker catalog and adapter
- **AND** the aliases are not treated as a separate Port layer or separate production configuration source

### Requirement: Gameplay Contract Surface Regression Coverage

Gameplay Contract Surface SHALL include EditMode regression coverage proving the public surface is thin, read-only where appropriate, and unable to bypass authority owners.

#### Scenario: Public GE commands do not create authority state
- **WHEN** the GE apply or remove command helper is exercised in an EditMode test
- **THEN** it creates the corresponding request
- **AND** it does not create or mutate `ActiveGameplayEffect`
- **AND** it does not write `OwnedGameplayTag` or `GameplayModifierAggregate`

#### Scenario: Semantic queries are read-only
- **WHEN** tag, modifier, movement, rope, or relation semantic queries run in EditMode tests
- **THEN** they do not write GE, Grid, Graph, Body, Behavior, Destroy, or Presentation authority facts
- **AND** they do not mutate derived view buffers

#### Scenario: Compatibility markers are covered by query tests
- **WHEN** compatibility marker tests run
- **THEN** `PushableTag` and `RopeableTag` are observed only through approved capability queries
- **AND** equivalent gameplay marker ids are also covered as the long-term path

# relation-body Specification

## Purpose
Relation Body 璁板�?Relation 鍩熶笅鐨勪綔鐢ㄥ崟浣嶄簨瀹炪€傚綋鍓嶄簨瀹炴槸娉涘�?`Body<TScope>`锛歟ntity 閫氳�?`BodySourceTag<TScope>` 澹版槑鍙備笌鏌愪�?scope锛孏raph edge tag 澹版槑浼犳挱瑙勫垯锛孊ody lifecycle �?TickPipeline 鎺堟潈闃舵 materialize scoped Body entity �?`BodyMember`锛屽苟閫氳繃 transient event 鏆撮湶鍒涘缓銆佸悎骞躲€佹媶鍒嗐€佸彉鏇村拰閿€姣佺粨鏋溿€?
## Requirements
### Requirement: Relation Body Component Shape
Relation Body SHALL materialize behavior action units as ECS Body entities under the Relation domain, with Body membership expressed by entity members and Body scope expressed by compile-time generic components.

#### Scenario: Scoped body carries common and scoped tags
- **GIVEN** an available entity has `BodySourceTag<RigidBodyScopeTag>`
- **WHEN** the Relation Body lifecycle materializes a rigid body for that source
- **THEN** the body entity has `BodyTag`
- **AND** the body entity has `BodyTag<RigidBodyScopeTag>`
- **AND** the body entity has a non-generic `BodyMember` buffer containing that source entity

#### Scenario: BodyMember remains non-generic
- **GIVEN** a scoped Body entity exists
- **WHEN** its membership is inspected
- **THEN** members are stored in the shared `BodyMember` buffer
- **AND** the body scope is identified by the body entity's `BodyTag<TScope>` component

### Requirement: Relation Body Implementation Boundary
Relation Body SHALL be implemented as a Relation domain submodule and SHALL NOT create an independent authority path outside Relation Graph, TickPipeline, EntityLifecycle, or TransientEventWriter.

#### Scenario: Body module is located under Relation
- **GIVEN** Relation Body components and systems are implemented
- **WHEN** source paths are inspected
- **THEN** Body components are located under `Component/Domain/Relation/Body`
- **AND** Body systems are located under `System/Domain/Relation/Body`

#### Scenario: Body lifecycle does not write unrelated authority facts
- **GIVEN** a scoped Body lifecycle update occurs
- **WHEN** Body entities and members are reconciled
- **THEN** the system does not write `GridPosition`
- **AND** the system does not write `TreeChild`
- **AND** the system does not create or mutate `GraphEdge`

### Requirement: Body Lifecycle Tick Authorization
Relation Body lifecycle SHALL reconcile scoped Body entities only during authorized tick pipeline phases after that Body scope has been marked dirty.

#### Scenario: Active gameplay reconciles scoped Body
- **GIVEN** scoped body inputs changed
- **AND** `BodyDirtyTag<RigidBodyScopeTag>` exists
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the rigid Body lifecycle system updates
- **THEN** `Body<RigidBodyScopeTag>` entities are reconciled from current available rigid body inputs

#### Scenario: Cleanup reconciles scoped Body after destroy events
- **GIVEN** a scoped graph edge, source, endpoint, or Body entity becomes unavailable during cleanup
- **AND** the matching `BodyDirtyTag<TScope>` exists
- **AND** a tick pipeline event contains `Cleanup`
- **WHEN** the matching scoped Body lifecycle system updates
- **THEN** that Body scope is reconciled without the unavailable facts

#### Scenario: Unrelated phase does not reconcile scoped Body
- **GIVEN** scoped body inputs changed
- **AND** `BodyDirtyTag<RigidBodyScopeTag>` exists
- **AND** a tick pipeline event does not contain `ActiveGameplay` or `Cleanup`
- **WHEN** the rigid Body lifecycle updates
- **THEN** existing `Body<RigidBodyScopeTag>` membership is left unchanged

#### Scenario: Missing scoped dirty marker does not reconcile Body
- **GIVEN** rigid body inputs changed
- **AND** no `BodyDirtyTag<RigidBodyScopeTag>` exists
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the rigid Body lifecycle system updates
- **THEN** existing `Body<RigidBodyScopeTag>` membership is left unchanged

#### Scenario: Scoped source coverage mismatch marks scoped Body dirty
- **GIVEN** an available `BodySourceTag<RigidBodyScopeTag>` entity has no available `Body<RigidBodyScopeTag>` coverage
- **WHEN** the rigid Body source dirty system updates during an authorized tick phase
- **THEN** `BodyDirtyTag<RigidBodyScopeTag>` exists

### Requirement: Body Lifecycle Uses Available Relation Facts

Relation Body lifecycle SHALL derive each Body scope only from currently available scoped sources and currently available `GraphEdge` facts carrying that scope's declared edge tag.

#### Scenario: Rigid scope uses hard edges
- **GIVEN** available entities A and B both have `BodySourceTag<RigidBodyScopeTag>`
- **AND** an available `GraphEdge` connects A and B with `HardEdgeTag`
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** A and B are represented by one `Body<RigidBodyScopeTag>`

#### Scenario: Health scope uses health edges
- **GIVEN** available entities A and B both have `BodySourceTag<HealthBodyScopeTag>`
- **AND** an available `GraphEdge` connects A and B with `HealthEdgeTag`
- **WHEN** the health Body lifecycle reconciles
- **THEN** A and B are represented by one `Body<HealthBodyScopeTag>`

#### Scenario: Unrelated edge tag does not merge scope
- **GIVEN** available entities A and B both have `BodySourceTag<RigidBodyScopeTag>`
- **AND** A and B are connected only by an available `GraphEdge` with `HealthEdgeTag`
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** A and B are not merged into the same `Body<RigidBodyScopeTag>` through that edge

#### Scenario: Tree membership does not merge scope bodies
- **GIVEN** available entities A and B both have `BodySourceTag<RigidBodyScopeTag>`
- **AND** A is the Tree parent of B
- **AND** no available rigid propagation edge connects A and B
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** A and B remain represented by separate `Body<RigidBodyScopeTag>` entities

#### Scenario: Edge semantic remains independent from BodySource grant
- **GIVEN** entity A and B both have `BodySourceTag<RigidBodyScopeTag>`
- **AND** A and B both received those source facts through GE BodySource grants
- **AND** no available `GraphEdge` connects A and B with `HardEdgeTag`
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** A and B remain separate `Body<RigidBodyScopeTag>` entities
- **AND** BodySource grants alone do not create graph connectivity

### Requirement: Body Lifecycle Excludes Unavailable Inputs
Relation Body lifecycle SHALL use EntityLifecycle availability rules when reading scoped body sources, relation edges, relation endpoints, and existing Body entities.

#### Scenario: Pending destroy source is excluded
- **GIVEN** entity A has `BodySourceTag<RigidBodyScopeTag>`
- **AND** A has `PendingDestroy`
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** A is not included in ordinary `Body<RigidBodyScopeTag>` membership buffers

#### Scenario: Pending destroy edge is excluded
- **GIVEN** available entities A and B both have `BodySourceTag<RigidBodyScopeTag>`
- **AND** A and B are connected by a `HardEdgeTag` graph edge
- **AND** the graph edge has `PendingDestroy`
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** A and B are not merged through that edge

#### Scenario: Pending destroy endpoint is excluded
- **GIVEN** entity A has `BodySourceTag<RigidBodyScopeTag>` and `PendingDestroy`
- **AND** available entity B has `BodySourceTag<RigidBodyScopeTag>`
- **AND** an available `HardEdgeTag` graph edge connects A and B
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** A is not included in ordinary `Body<RigidBodyScopeTag>` membership buffers
- **AND** B can still be represented by a valid scoped Body if B remains available

#### Scenario: Missing endpoint is excluded
- **GIVEN** a `HardEdgeTag` graph edge references a missing endpoint
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** that edge is ignored
- **AND** no BodyMember buffer contains the missing endpoint

### Requirement: Body Split And Merge Results
Relation Body lifecycle SHALL make scoped body merge, split, change, create, and destroy outcomes observable through transient lifecycle events.

#### Scenario: Scoped body creation emits scoped event
- **GIVEN** an available rigid Body source has no rigid Body representation
- **WHEN** the rigid Body lifecycle creates a `Body<RigidBodyScopeTag>`
- **THEN** a `BodyCreatedEvent<RigidBodyScopeTag>` transient event is emitted through `TransientEventWriter`

#### Scenario: Scoped body merge emits scoped event
- **GIVEN** two separate rigid Body representations become connected by an available `HardEdgeTag` graph edge
- **WHEN** the rigid Body lifecycle reconciles bodies
- **THEN** a `BodyMergedEvent<RigidBodyScopeTag>` transient event is emitted through `TransientEventWriter`
- **AND** no `BodyMergedEvent<HealthBodyScopeTag>` is emitted for that rigid-only change

#### Scenario: Scoped body split emits scoped event
- **GIVEN** a `Body<RigidBodyScopeTag>` contains members A, B, and C
- **WHEN** a `HardEdgeTag` graph edge required for that connected component is removed, retagged, or becomes unavailable
- **THEN** the rigid Body lifecycle reconciles the remaining connected components
- **AND** a `BodySplitEvent<RigidBodyScopeTag>` transient event is emitted through `TransientEventWriter`
- **AND** BodyMember buffers reflect the split components

#### Scenario: Scoped body destroy emits scoped event
- **GIVEN** a `Body<HealthBodyScopeTag>` has no remaining available health members
- **WHEN** the health Body lifecycle reconciles bodies
- **THEN** a `BodyDestroyedEvent<HealthBodyScopeTag>` transient event is emitted through `TransientEventWriter`
- **AND** the obsolete Body no longer participates in ordinary Body queries

### Requirement: Body Does Not Replace Existing Request Or Presentation Layers
Relation Body SHALL provide a domain action unit for future resolver, motion, and presentation work, but SHALL NOT implement Behavior VM resolver, BodyMember displacement, Health commit, or Presentation cue migration in this change.

#### Scenario: Body lifecycle does not require derived graph cache authority
- **GIVEN** no derived graph group cache components or systems are present
- **WHEN** scoped Relation Body lifecycle reconciles bodies
- **THEN** Body membership is derived from `BodySourceTag<TScope>` and available scope edge facts
- **AND** Body lifecycle does not require any intermediate graph group cache as authority

#### Scenario: Scoped Body remains a domain fact, not a behavior resolver
- **GIVEN** scoped Body lifecycle is implemented
- **WHEN** behavior requests, displacement, or presentation cues are inspected
- **THEN** no Behavior VM resolver is required to consume Body in this change
- **AND** no Presentation system is required to consume Body in this change

### Requirement: Scoped Body Source Membership

Relation Body SHALL use scoped source components to decide which entities may participate in each Body scope. `BodySourceTag<TScope>` remains the final source membership fact read by Body lifecycle; scoped BodySource grants are upstream Relation Protocol inputs and are not read directly by Body lifecycle.

#### Scenario: Same entity can belong to different scopes
- **GIVEN** entity A has `BodySourceTag<RigidBodyScopeTag>`
- **AND** entity A has `BodySourceTag<HealthBodyScopeTag>`
- **WHEN** both scoped Body lifecycles reconcile
- **THEN** A may appear in one `Body<RigidBodyScopeTag>`
- **AND** A may appear in one `Body<HealthBodyScopeTag>`

#### Scenario: Same entity has one body per scope
- **GIVEN** entity A has `BodySourceTag<RigidBodyScopeTag>`
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** A appears in at most one `Body<RigidBodyScopeTag>` membership buffer

#### Scenario: Missing scoped source prevents membership
- **GIVEN** entity A lacks `BodySourceTag<HealthBodyScopeTag>`
- **WHEN** the health Body lifecycle reconciles
- **THEN** A is not included in any `Body<HealthBodyScopeTag>` membership buffer

#### Scenario: Edge without scoped source endpoint is cut
- **GIVEN** entity A has `BodySourceTag<RigidBodyScopeTag>`
- **AND** entity B lacks `BodySourceTag<RigidBodyScopeTag>`
- **AND** an available `GraphEdge` connects A and B with `HardEdgeTag`
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** B is not included in A's `Body<RigidBodyScopeTag>`
- **AND** rigid propagation does not continue through B

#### Scenario: Grants do not replace final scoped source
- **GIVEN** entity A has a `BodySourceGrant<RigidBodyScopeTag>` or equivalent upstream grant state
- **AND** entity A lacks `BodySourceTag<RigidBodyScopeTag>`
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** A is not included in any `Body<RigidBodyScopeTag>`
- **AND** Body lifecycle waits for Relation Protocol source command systems to materialize the final source fact

### Requirement: Legacy Single-Scope Body Removal
Relation Body SHALL replace the legacy non-generic single-scope lifecycle rather than keeping it as a parallel long-term Body path.

#### Scenario: Legacy source tag is not the scoped source authority
- **GIVEN** scoped Body lifecycle is implemented
- **WHEN** Body source components are inspected
- **THEN** scoped membership is driven by `BodySourceTag<TScope>`
- **AND** legacy non-generic `BodySourceTag` is not required as authority

#### Scenario: Legacy hard body tag is not the scope authority
- **GIVEN** scoped Body lifecycle is implemented
- **WHEN** rigid Body entities are inspected
- **THEN** rigid scope identity is represented by `BodyTag<RigidBodyScopeTag>`
- **AND** legacy `HardBodyTag` is not required as scope authority

#### Scenario: Legacy single body tag is removed
- **GIVEN** scoped Body lifecycle is implemented
- **WHEN** single-member Body entities are inspected
- **THEN** single-member Body state is determined from `BodyMember` length
- **AND** `SingleEntityBodyTag` is not present as a retained debug or classification component

### Requirement: Player Controller Source Does Not Replace Relation Body Source
Relation Body membership SHALL continue to be driven by scoped `BodySourceTag<TScope>` and approved Relation Protocol commands. `PlayerControllerBodySource` SHALL be treated only as ability/player input source data and SHALL NOT replace Relation Body membership facts or become a body source.

#### Scenario: Player source is not body membership
- **GIVEN** an entity has `PlayerControllerBodySource`
- **WHEN** Relation Body lifecycle reconciles scoped bodies
- **THEN** that component alone does not make the entity a `BodySourceTag<RigidBodyScopeTag>`
- **AND** it does not create or update `BodyMember`

#### Scenario: Body membership remains protocol controlled
- **WHEN** code needs to add or remove rigid body source membership
- **THEN** it still uses approved Relation Protocol body source commands or existing debug fixture creation paths
- **AND** it does not use `PlayerControllerBodySource` as a shortcut for relation authority

#### Scenario: Debug fixture repair stays scoped
- **GIVEN** Runtime World Editor repairs a selected debug Actor fixture before assigning `PlayerControllerBodySource`
- **WHEN** the Actor is missing minimal rigid body membership required by Move / Push debug verification
- **THEN** the editor may submit a `BodySourceDeclareRequest<RigidBodyScopeTag>` through Relation Protocol for that Actor fixture
- **AND** it may repair `BodyMemberOwner<RigidBodyScopeTag>` through its debug fixture path
- **AND** it still does not use `PlayerControllerBodySource` itself as the body source authority

### Requirement: Body Scope Semantics Remain Parallel

Relation Body SHALL keep each `Body<TScope>` as a parallel action-unit view rather than collapsing all Body source and edge semantics into one global Body.

#### Scenario: Rigid and health scopes can disagree
- **GIVEN** entity A and B both have `BodySourceTag<RigidBodyScopeTag>` and `BodySourceTag<HealthBodyScopeTag>`
- **AND** A and B are connected by `HardEdgeTag` but not by `HealthEdgeTag`
- **WHEN** both Body lifecycles reconcile
- **THEN** A and B are represented by one `Body<RigidBodyScopeTag>`
- **AND** A and B are represented by separate `Body<HealthBodyScopeTag>` entities

#### Scenario: Scope identity is not a gameplay tag
- **WHEN** Body scope components are inspected
- **THEN** `RigidBodyScopeTag` and `HealthBodyScopeTag` are ECS generic scope markers for Relation Body
- **AND** they are not represented as `GameplayTagId`
- **AND** GE core does not need to know Body scope component types

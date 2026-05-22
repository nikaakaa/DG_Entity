## ADDED Requirements

### Requirement: Relation Body Component Shape
Relation Body SHALL materialize Body as ECS entities under the Relation domain, with Body membership expressed by entity members rather than by Tree ownership or RelationGroup cache membership.

#### Scenario: Single entity body stores one member
- **GIVEN** an available entity has `BodySourceTag`
- **WHEN** the Relation Body lifecycle reconciles bodies
- **THEN** one Body entity exists for that source
- **AND** the Body entity has `BodyTag`
- **AND** the Body entity has `SingleEntityBodyTag`
- **AND** the Body entity has a `BodyMember` buffer containing that source entity

#### Scenario: Hard body stores connected members
- **GIVEN** available BodySource entities A, B, and C are connected by available `RelationEdge` entities carrying `HardRelationTag`
- **WHEN** the Relation Body lifecycle reconciles bodies
- **THEN** one Body entity exists for the connected component
- **AND** the Body entity has `BodyTag`
- **AND** the Body entity has `HardBodyTag`
- **AND** the Body entity has a `BodyMember` buffer containing A, B, and C

### Requirement: Relation Body Implementation Boundary
Relation Body SHALL be implemented as a Relation domain submodule and SHALL NOT create an independent authority path outside Relation Graph, TickPipeline, EntityLifecycle, or TransientEventWriter.

#### Scenario: Body module is located under Relation
- **GIVEN** Relation Body components and systems are implemented
- **WHEN** source paths are inspected
- **THEN** Body components are located under `Component/Domain/Relation/Body`
- **AND** Body systems are located under `System/Domain/Relation/Body`

#### Scenario: Body lifecycle does not write unrelated authority facts
- **GIVEN** a Body lifecycle update occurs
- **WHEN** Body entities and members are reconciled
- **THEN** the system does not write `GridPosition`
- **AND** the system does not write `TreeChild`
- **AND** the system does not create or mutate `RelationEdge`

### Requirement: Body Lifecycle Tick Authorization
Relation Body lifecycle SHALL reconcile Body entities only during authorized tick pipeline phases after body inputs have been marked dirty.

#### Scenario: Active gameplay reconciles Body
- **GIVEN** body inputs changed
- **AND** `BodyDirtyTag` exists
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the Relation Body lifecycle system updates
- **THEN** Body entities are reconciled from current available body inputs

#### Scenario: Cleanup reconciles Body after destroy events
- **GIVEN** a hard relation edge or endpoint becomes unavailable during cleanup
- **AND** `BodyDirtyTag` exists
- **AND** a tick pipeline event contains `Cleanup`
- **WHEN** the Relation Body lifecycle system updates
- **THEN** Body entities are reconciled without the unavailable graph facts

#### Scenario: Unrelated phase does not reconcile Body
- **GIVEN** body inputs changed
- **AND** `BodyDirtyTag` exists
- **AND** a tick pipeline event does not contain `ActiveGameplay` or `Cleanup`
- **WHEN** the Relation Body lifecycle system updates
- **THEN** existing Body entities and BodyMember buffers are left unchanged

#### Scenario: Missing dirty marker does not reconcile Body
- **GIVEN** body inputs changed
- **AND** no `BodyDirtyTag` exists
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the Relation Body lifecycle system updates
- **THEN** existing Body entities and BodyMember buffers are left unchanged

#### Scenario: BodySource coverage mismatch marks Body dirty
- **GIVEN** an available `BodySourceTag` entity has no available BodyMember coverage
- **WHEN** the Relation Body source dirty system updates during `ActiveGameplay`
- **THEN** `BodyDirtyTag` exists

### Requirement: Body Lifecycle Uses Available Relation Facts
Relation Body lifecycle SHALL derive HardBody membership only from currently available `RelationEdge` facts carrying `HardRelationTag`.

#### Scenario: Hard relation merges bodies
- **GIVEN** available BodySource entity A has a SingleEntityBody
- **AND** available BodySource entity B has a SingleEntityBody
- **AND** an available relation edge connects A and B with `HardRelationTag`
- **WHEN** the Relation Body lifecycle reconciles bodies
- **THEN** A and B are represented by one HardBody
- **AND** the HardBody members include A and B

#### Scenario: Non-hard relation does not merge bodies
- **GIVEN** available BodySource entity A and B are connected only by a relation edge without `HardRelationTag`
- **WHEN** the Relation Body lifecycle reconciles bodies
- **THEN** A and B remain represented by separate SingleEntityBody entities

#### Scenario: Tree membership does not merge bodies
- **GIVEN** available BodySource entity A is the Tree parent of available BodySource entity B
- **AND** no available hard relation edge connects A and B
- **WHEN** the Relation Body lifecycle reconciles bodies
- **THEN** A and B remain represented by separate SingleEntityBody entities

### Requirement: Body Lifecycle Excludes Unavailable Inputs
Relation Body lifecycle SHALL use EntityLifecycle availability rules when reading body sources, relation edges, and relation endpoints.

#### Scenario: Pending destroy edge is excluded
- **GIVEN** available BodySource entity A and B are connected by a `HardRelationTag` relation edge
- **AND** the relation edge has `PendingDestroy`
- **WHEN** the Relation Body lifecycle reconciles bodies
- **THEN** A and B are not merged through that edge

#### Scenario: Pending destroy endpoint is excluded
- **GIVEN** BodySource entity A has `PendingDestroy`
- **AND** available BodySource entity B is connected to A by a `HardRelationTag` relation edge
- **WHEN** the Relation Body lifecycle reconciles bodies
- **THEN** A is not included in ordinary BodyMember buffers
- **AND** B can still be represented by a valid Body if B remains available

#### Scenario: Missing endpoint is excluded
- **GIVEN** a `HardRelationTag` relation edge references a missing endpoint
- **WHEN** the Relation Body lifecycle reconciles bodies
- **THEN** that edge is ignored
- **AND** no BodyMember buffer contains the missing endpoint

### Requirement: Body Split And Merge Results
Relation Body lifecycle SHALL make body merge, split, change, create, and destroy outcomes observable through transient lifecycle events.

#### Scenario: Body creation emits event
- **GIVEN** an available BodySource entity has no Body representation
- **WHEN** the Relation Body lifecycle creates a Body entity for it
- **THEN** a `BodyCreatedEvent` transient event is emitted

#### Scenario: Hard relation merge emits event
- **GIVEN** two separate Body representations become connected by an available `HardRelationTag` relation edge
- **WHEN** the Relation Body lifecycle reconciles bodies
- **THEN** the resulting hard body membership contains both previous member sets
- **AND** a `BodyMergedEvent` transient event is emitted
- **AND** a `BodyChangedEvent` transient event is emitted for the changed body membership

#### Scenario: Hard relation removal emits split event
- **GIVEN** a HardBody contains members A, B, and C
- **WHEN** a hard relation edge required for that connected component is removed, retagged, or becomes unavailable
- **THEN** the Relation Body lifecycle reconciles the remaining connected components
- **AND** a `BodySplitEvent` transient event is emitted
- **AND** BodyMember buffers reflect the split components

#### Scenario: Body removal emits destroyed event
- **GIVEN** a Body has no remaining available members
- **WHEN** the Relation Body lifecycle reconciles bodies
- **THEN** a `BodyDestroyedEvent` transient event is emitted
- **AND** the obsolete Body no longer participates in ordinary Body queries

### Requirement: Body Does Not Replace Existing Request Or Presentation Layers
Relation Body SHALL provide a domain action unit for future resolver, motion, and presentation work, but SHALL NOT migrate Subject displacement, Behavior VM, or Presentation semantics in this change.

#### Scenario: RelationGroup remains available during Body lifecycle
- **GIVEN** existing rigid `RelationGroup` cache systems are present
- **WHEN** Relation Body lifecycle is added
- **THEN** existing `RelationGroup`, `RigidRelationGroupTag`, and `RelationGroupMember` components remain valid
- **AND** Body lifecycle does not consume RelationGroup as authority

#### Scenario: Subject result component remains available
- **GIVEN** `SubjectDisplacementResult` is used by existing presentation cue tests or systems
- **WHEN** Relation Body lifecycle is added
- **THEN** `SubjectDisplacementResult` remains available
- **AND** no Behavior VM or Presentation system is required to consume Body in this change

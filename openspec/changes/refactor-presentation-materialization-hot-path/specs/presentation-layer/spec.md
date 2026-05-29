## ADDED Requirements

### Requirement: Presentation Materialization Source Lookup Hot Path
Presentation materialization SHALL match presentation views to existing presentation entities through per-update temporary source indexes or an equivalent single-scan lookup strategy, rather than creating a fresh full presentation query for each individual view.

#### Scenario: Node views reuse indexed presentations
- **GIVEN** many `BehaviorPresentationNodeView` inputs exist
- **AND** matching `PresentationSource + PresentationNodeState` entities already exist
- **WHEN** `PresentationMaterializationSystem` updates
- **THEN** each node view is matched through the current update's source lookup
- **AND** the system does not perform a full presentation scan per node view
- **AND** no duplicate node presentation entity is created for the same source

#### Scenario: Newly created node presentation enters current update lookup
- **GIVEN** two node views in the same update refer to the same source
- **AND** no matching node presentation exists before materialization
- **WHEN** the first view creates a node presentation
- **THEN** that presentation is added to the current update's source lookup
- **AND** the second view reuses it instead of instantiating another presentation entity

#### Scenario: Relation and body debug views use scoped lookups
- **GIVEN** relation or scoped body debug presentation views exist
- **WHEN** `PresentationMaterializationSystem` updates
- **THEN** relation views match by source edge through a relation presentation lookup
- **AND** rigid body debug views match by source body through a rigid body debug lookup
- **AND** health body debug views match by source body through a health body debug lookup
- **AND** no lookup changes Relation, Body, or Behavior authority facts

### Requirement: Presentation Materialization Stale Cleanup Hot Path
Presentation materialization SHALL clean stale presentation entities using per-update view source sets or an equivalent single-scan strategy, preserving current lifecycle semantics without nested presentation-by-view scans.

#### Scenario: Stale node presentation is removed without nested scans
- **GIVEN** node presentation entities exist
- **AND** available node view sources have been collected for the current update
- **WHEN** stale node cleanup runs
- **THEN** a presentation whose source is missing, unavailable, or absent from the available node view source set is destroyed
- **AND** the system does not scan all node views for every presentation

#### Scenario: Available node presentation is retained
- **GIVEN** a node presentation source exists and `EntityLifecycle.CanUse` returns true for that source
- **AND** an available `BehaviorPresentationNodeView` points to that source
- **WHEN** stale node cleanup runs
- **THEN** the node presentation is retained

#### Scenario: Destroyed cue cleanup preserves source semantics
- **GIVEN** one or more `PresentationDestroyedCue` inputs exist
- **WHEN** destroyed cue cleanup runs
- **THEN** presentation entities with matching `PresentationSource.Source` are destroyed
- **AND** cleanup may use a shared current-update presentation source lookup
- **AND** cleanup does not write `DestroyRequest`, `PendingDestroy`, or Domain facts

### Requirement: Presentation Materialization Optimization Boundary
Presentation materialization hot-path optimization SHALL be an internal implementation detail of the approved Presentation Read stage. It SHALL NOT introduce a new presentation rendering path, long-lived authority cache, camera visibility rule, or screen-space interest set.

#### Scenario: Optimization does not change presentation input eligibility
- **GIVEN** an entity is eligible for `BehaviorPresentationNodeView` under the existing node emission contract
- **WHEN** presentation materialization hot-path optimization is applied
- **THEN** the entity remains eligible under the same emission contract
- **AND** no camera, viewport, distance, chunk, or screen-space filter is added by this change

#### Scenario: Temporary lookup is not authority
- **WHEN** `PresentationMaterializationSystem` builds a temporary source lookup during update
- **THEN** the lookup is disposed before the update completes
- **AND** no other system reads it as state
- **AND** it is not a Domain, Service, Relation, or Gameplay authority fact

#### Scenario: Runtime material resources remain shared
- **GIVEN** multiple presentation entities are materialized from the same prefab
- **WHEN** hot-path lookup optimization runs
- **THEN** the system still reuses baked prefab render resources
- **AND** it does not duplicate `Material` per presentation entity

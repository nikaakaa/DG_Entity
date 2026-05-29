## MODIFIED Requirements

### Requirement: Body Lifecycle Tick Authorization
Relation Body lifecycle SHALL reconcile scoped Body entities only during authorized tick pipeline phases after that Body scope has been marked dirty. Graph-related dirty marking SHALL be driven by explicit graph input changes, source command changes, or cleanup availability changes rather than by a full Graph/Body consistency audit on every stable tick or empty Cleanup pipeline.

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

#### Scenario: Scoped source command marks scoped Body dirty
- **GIVEN** an authorized Body source command successfully adds or removes `BodySourceTag<RigidBodyScopeTag>`
- **WHEN** the rigid Body source command system consumes the request
- **THEN** `BodyDirtyTag<RigidBodyScopeTag>` exists

#### Scenario: Scoped graph create request marks scoped Body dirty
- **GIVEN** a `GraphCreateRequest` carries `HardEdgeTag`
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the Relation Body graph dirty bridge updates before Graph lifecycle
- **THEN** `BodyDirtyTag<RigidBodyScopeTag>` exists
- **AND** the bridge does not write `GraphEdge` or `BodyMember`

#### Scenario: Scoped graph retag request marks old and new affected scopes dirty
- **GIVEN** a `GraphRetagRequest` targets an available edge
- **AND** the request adds or removes `HardEdgeTag` compared with the current edge tags
- **WHEN** the Relation Body graph dirty bridge updates before Graph lifecycle
- **THEN** `BodyDirtyTag<RigidBodyScopeTag>` exists
- **AND** Body lifecycle remains responsible for reconciling `Body<RigidBodyScopeTag>`

#### Scenario: Scoped graph destroy request marks affected scope dirty
- **GIVEN** a `GraphDestroyRequest` targets an available edge with `HardEdgeTag`
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the Relation Body graph dirty bridge updates before Graph lifecycle
- **THEN** `BodyDirtyTag<RigidBodyScopeTag>` exists
- **AND** Graph lifecycle remains responsible for enqueueing or processing graph destruction

#### Scenario: Empty Cleanup does not run full graph body audit
- **GIVEN** no `EntityDestroyingEvent` affects `RigidBodyScopeTag`
- **AND** no graph request or source command change affects `RigidBodyScopeTag`
- **AND** a tick pipeline event contains only `Cleanup`
- **WHEN** Relation Body dirty systems update
- **THEN** they do not create `BodyDirtyTag<RigidBodyScopeTag>` by scanning all `GraphEdge`, `BodySourceTag<RigidBodyScopeTag>`, and `BodyMember` facts for mismatch

#### Scenario: Stable ActiveGameplay does not run full graph body audit
- **GIVEN** no graph request, source command change, or cleanup destroy event affects `RigidBodyScopeTag`
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** Relation Body dirty systems update
- **THEN** they do not create `BodyDirtyTag<RigidBodyScopeTag>` by scanning all `GraphEdge`, `BodySourceTag<RigidBodyScopeTag>`, and `BodyMember` facts for mismatch

### Requirement: Body Member Owner Index Rebuild
Relation Body SHALL expose `BodyMemberOwner<TScope>` as a derived read index that is rebuilt only after the matching scoped Body lifecycle has reconciled Body membership.

#### Scenario: Body lifecycle reconciliation dirties owner index
- **GIVEN** `BodyDirtyTag<RigidBodyScopeTag>` exists
- **AND** the rigid Body lifecycle reconciles scoped bodies during an authorized tick
- **WHEN** the lifecycle update completes
- **THEN** the rigid Body owner index is marked dirty for rebuild

#### Scenario: Missing Body dirty does not rebuild owner index
- **GIVEN** no `BodyDirtyTag<RigidBodyScopeTag>` exists
- **AND** stable `BodyMemberOwner<RigidBodyScopeTag>` components already represent current Body membership
- **WHEN** an authorized tick runs
- **THEN** the rigid Body owner index system leaves existing owner index components unchanged

#### Scenario: Owner index rebuild remains derived state only
- **GIVEN** the rigid Body owner index is dirty
- **WHEN** the owner index system rebuilds `BodyMemberOwner<RigidBodyScopeTag>`
- **THEN** it may clear and recreate `BodyMemberOwner<RigidBodyScopeTag>`
- **AND** it clears the owner index dirty marker
- **AND** it does not write `BodyMember`, `BodyDirtyTag<RigidBodyScopeTag>`, `GraphEdge`, `GridPosition`, or Behavior facts

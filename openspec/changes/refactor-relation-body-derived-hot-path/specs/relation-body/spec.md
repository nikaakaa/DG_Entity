## MODIFIED Requirements
### Requirement: Body Lifecycle Tick Authorization
Relation Body lifecycle SHALL reconcile scoped Body entities only during authorized tick pipeline phases after that Body scope has been marked dirty. Dirty marking SHALL be driven by explicit source command changes, graph request changes, or cleanup availability changes rather than by automatic full source/body coverage audits on stable gameplay ticks.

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

#### Scenario: Source command marks scoped Body dirty
- **GIVEN** an authorized Body source command successfully adds or removes `BodySourceTag<RigidBodyScopeTag>`
- **WHEN** the rigid Body source command system consumes the request
- **THEN** `BodyDirtyTag<RigidBodyScopeTag>` exists
- **AND** the matching Body affected set records the changed source and old body when available

#### Scenario: Graph request marks scoped Body dirty
- **GIVEN** a graph create, retag, or destroy request changes whether `HardEdgeTag` participates in rigid Body connectivity
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the Relation Body graph dirty bridge updates before Graph lifecycle
- **THEN** `BodyDirtyTag<RigidBodyScopeTag>` exists
- **AND** the matching Body affected set records the affected endpoints, edge, or old body
- **AND** the bridge does not write `GraphEdge`, `BodyMember`, or `BodyMemberOwner<RigidBodyScopeTag>`

#### Scenario: Stable gameplay does not audit full source coverage
- **GIVEN** no source command, graph request, or cleanup destroy event affects `RigidBodyScopeTag`
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** Relation Body dirty systems update
- **THEN** they do not create `BodyDirtyTag<RigidBodyScopeTag>` by scanning all `BodySourceTag<RigidBodyScopeTag>` and `BodyMember` facts for coverage mismatch

#### Scenario: Empty cleanup does not audit full source coverage
- **GIVEN** no `EntityDestroyingEvent` affects `RigidBodyScopeTag`
- **AND** a tick pipeline event contains only `Cleanup`
- **WHEN** Relation Body dirty systems update
- **THEN** they do not create `BodyDirtyTag<RigidBodyScopeTag>` by scanning all `BodySourceTag<RigidBodyScopeTag>` and `BodyMember` facts for coverage mismatch

#### Scenario: Dirty-only fallback remains internal
- **GIVEN** `BodyDirtyTag<RigidBodyScopeTag>` exists without a Body affected set
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the rigid Body lifecycle system updates
- **THEN** it may perform full fallback reconcile
- **AND** no new runtime repair request path is required to reach that fallback

## ADDED Requirements
### Requirement: Body Reconcile Uses Incident Adjacency
Relation Body lifecycle SHALL build scoped Body connectivity from candidate sources by reading endpoint `GraphIncidentEdge` buffers and validating current `GraphEdge`, edge tag, source qualification, and EntityLifecycle availability. Body lifecycle SHALL NOT scan every graph edge in the scope as the normal connectivity path for affected local reconcile or full fallback reconcile.

#### Scenario: Same tick graph create can merge affected Body
- **GIVEN** available rigid sources A and B are separate bodies
- **AND** a `GraphCreateRequest(A, B)` carries `HardEdgeTag`
- **WHEN** a Full Tick runs the Body graph dirty bridge, Graph lifecycle, graph incident index rebuild, and rigid Body lifecycle in order
- **THEN** A and B are represented by one `Body<RigidBodyScopeTag>`
- **AND** the merge is discovered through `GraphIncidentEdge` adjacency after the edge fact is created

#### Scenario: Retag uses current edge tags through incident adjacency
- **GIVEN** available rigid sources A and B are connected by a `GraphEdge` with `HardEdgeTag`
- **AND** the graph incident index contains that edge on both endpoints
- **WHEN** a `GraphRetagRequest` removes `HardEdgeTag`
- **AND** the rigid Body lifecycle reconciles
- **THEN** Body lifecycle reads the incident edge but rejects it for rigid connectivity because the current edge no longer has `HardEdgeTag`
- **AND** A and B split if no other rigid path connects them

#### Scenario: Unavailable incident edge is ignored
- **GIVEN** a candidate source has a `GraphIncidentEdge` entry that points to a missing, pending destroy, or malformed edge
- **WHEN** Body lifecycle traverses incident adjacency
- **THEN** the edge is ignored
- **AND** no BodyMember buffer includes an unavailable endpoint through that edge

#### Scenario: Unrelated graph edges are not scanned for local reconcile
- **GIVEN** many graph edges exist outside the affected rigid old body and affected endpoints
- **WHEN** a single rigid source or local rigid edge change is reconciled
- **THEN** Body lifecycle expands only through incident adjacency reachable from candidate sources
- **AND** unrelated Body identities remain unchanged

### Requirement: Body Member Owner Index Local Patch
Relation Body SHALL expose `BodyMemberOwner<TScope>` as a derived read index that can be patched from Body lifecycle affected owner inputs. When owner index affected inputs are present, the owner index system SHALL update only affected members and affected bodies. A full owner index rebuild SHALL remain available only as a fallback when the dirty marker exists without affected owner inputs.

#### Scenario: Local patch updates new source owner
- **GIVEN** a rigid source declare creates a new `Body<RigidBodyScopeTag>`
- **AND** Body lifecycle records owner index affected body and member inputs
- **WHEN** the rigid owner index system updates
- **THEN** it writes `BodyMemberOwner<RigidBodyScopeTag>` for the new source
- **AND** it does not need to clear every unrelated rigid owner index component

#### Scenario: Local patch removes revoked source owner
- **GIVEN** a source is removed from rigid Body membership
- **AND** Body lifecycle records that member as affected
- **WHEN** the rigid owner index system updates
- **THEN** `BodyMemberOwner<RigidBodyScopeTag>` is removed from that member unless another affected rigid body currently contains it

#### Scenario: Local patch updates split membership
- **GIVEN** a rigid body splits into multiple bodies after an edge becomes unavailable
- **AND** Body lifecycle records old members, new bodies, and new members as owner index affected inputs
- **WHEN** the rigid owner index system updates
- **THEN** each available member points to the current `Body<RigidBodyScopeTag>` that contains it
- **AND** the old body is not retained as owner for split-away members

#### Scenario: Dirty without affected owner inputs falls back
- **GIVEN** `BodyMemberOwnerIndexDirtyTag<RigidBodyScopeTag>` exists
- **AND** no owner index affected input exists
- **WHEN** the rigid owner index system updates during an authorized tick
- **THEN** it may perform the existing full owner index rebuild
- **AND** it clears the owner index dirty marker when finished

#### Scenario: Owner index patch keeps authority boundaries
- **GIVEN** owner index affected inputs exist
- **WHEN** the owner index system patches `BodyMemberOwner<TScope>`
- **THEN** it does not write `BodyMember`
- **AND** it does not write `BodyDirtyTag<TScope>`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `GridPosition` or Behavior facts

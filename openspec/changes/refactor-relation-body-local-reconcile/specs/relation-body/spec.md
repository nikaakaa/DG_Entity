## ADDED Requirements

### Requirement: Body Local Reconcile
Relation Body SHALL support scoped local reconcile when a dirty source provides affected Body inputs. Local reconcile SHALL recompute Body membership only for affected old Body entities, affected sources, and affected graph endpoints, while retaining full-scope reconcile as a fallback when no affected set is available.

#### Scenario: Source declare locally creates body
- **GIVEN** an authorized source command adds `BodySourceTag<RigidBodyScopeTag>` to entity A
- **AND** no affected old rigid Body exists for A
- **WHEN** the rigid Body lifecycle reconciles with affected source A
- **THEN** it creates a `Body<RigidBodyScopeTag>` containing A
- **AND** it does not scan unrelated rigid Body sources as rebuild candidates

#### Scenario: Source revoke locally retires or patches old body
- **GIVEN** entity A belongs to an existing `Body<RigidBodyScopeTag>`
- **WHEN** an authorized source command removes `BodySourceTag<RigidBodyScopeTag>` from A
- **AND** the source command records A and A's old Body as affected
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** A is removed from rigid Body membership
- **AND** unrelated rigid Body entities outside the affected old Body are left unchanged

#### Scenario: Edge create locally merges affected bodies
- **GIVEN** A belongs to rigid Body X
- **AND** B belongs to rigid Body Y
- **AND** a valid `GraphCreateRequest(A, B)` carries `HardEdgeTag`
- **WHEN** the Relation Body graph dirty bridge records A, B, X, and Y as affected
- **AND** the rigid Body lifecycle reconciles
- **THEN** A and B are represented by one `Body<RigidBodyScopeTag>`
- **AND** the lifecycle reuses one affected old Body identity according to the approved reuse rule

#### Scenario: Edge destroy locally splits old body
- **GIVEN** one `Body<RigidBodyScopeTag>` contains A, B, and C
- **AND** the only hard edge connecting A to B becomes unavailable or is requested for destroy
- **WHEN** the dirty source records the old rigid Body as affected
- **AND** the rigid Body lifecycle reconciles
- **THEN** the lifecycle recomputes connected components within that old Body's members
- **AND** it emits the scoped split result
- **AND** BodyMember buffers reflect the split components

#### Scenario: Retag locally updates old and new affected scopes
- **GIVEN** a graph edge between A and B currently has `HardEdgeTag`
- **WHEN** a `GraphRetagRequest` removes `HardEdgeTag`
- **AND** the dirty bridge records A, B, and their old rigid Body as affected
- **WHEN** the rigid Body lifecycle reconciles
- **THEN** rigid Body membership is recomputed for the affected old Body
- **AND** unrelated rigid Body entities are left unchanged

#### Scenario: Endpoint destroy locally excludes unavailable endpoint
- **GIVEN** A and B are connected by a hard edge and belong to the same rigid Body
- **WHEN** A enters `PendingDestroy`
- **AND** cleanup dirty records A and A's old rigid Body as affected
- **WHEN** the next authorized rigid Body lifecycle reconciles
- **THEN** A is excluded from rigid Body membership
- **AND** B remains in a valid rigid Body if B is still an available source

#### Scenario: Missing affected set uses full fallback
- **GIVEN** `BodyDirtyTag<RigidBodyScopeTag>` exists
- **AND** no rigid Body affected set exists
- **WHEN** the rigid Body lifecycle reconciles during an authorized tick
- **THEN** it MAY run the existing full-scope reconcile path
- **AND** the final Body membership still matches current available sources and scope graph edges

#### Scenario: Local reconcile keeps authority boundaries
- **GIVEN** scoped Body local reconcile updates Body membership
- **WHEN** changed facts are inspected
- **THEN** Relation Body writes only Body facts, Body lifecycle events, and BodyMemberOwner index dirty state
- **AND** it does not write `GraphEdge`, edge semantic tags, `GridPosition`, Behavior facts, Presentation facts, or transient events outside the approved Body lifecycle events

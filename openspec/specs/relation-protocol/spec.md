# relation-protocol Specification

## Purpose
Relation Protocol 瀹氫箟 Relation 鍩熷澶?CRUD / Query 杈圭晫銆傚閮ㄩ€氳繃鍗忚鎻愪氦 Tree銆丟raph銆丅ody source 鍙樻洿锛涘崗璁彧鍒涘缓 request / command 鎴栧０鏄庡彧璇讳簨瀹炶竟鐣岋紝鏈€缁堟潈濞佷簨瀹炰粛鐢?Tree銆丟raph銆丅ody lifecycle 涓庢棦鏈?Infrastructure 绯荤粺鍐欏叆銆?

## Requirements
### Requirement: Relation Protocol Public Write Surface
Relation Protocol SHALL provide the external write surface for Relation Tree, Graph, and Body source changes, while preserving the existing Tree, Graph, and Body lifecycle systems as the only writers of their authoritative facts.

#### Scenario: Tree attach command creates request only
- **WHEN** external code submits a Relation Protocol attach command for parent P and child C
- **THEN** a `TreeAttachRequest` is created for P and C
- **AND** `TreeChild` is not written by the protocol command
- **AND** `TreeLifecycleSystem` remains responsible for writing Tree facts during an authorized tick

#### Scenario: Graph hard edge command creates request only
- **WHEN** external code submits `CreateEdge(A, B).WithEdgeTag<HardEdgeTag>()`
- **THEN** a `GraphCreateRequest` is created for A and B
- **AND** the request carries `HardEdgeTag`
- **AND** `GraphEdge` is not written by the protocol command
- **AND** `GraphLifecycleSystem` remains responsible for writing Graph facts during an authorized tick

#### Scenario: Body source command creates request only
- **WHEN** external code submits `DeclareBodySource<RigidBodyScopeTag>(E)`
- **THEN** a `BodySourceDeclareRequest<RigidBodyScopeTag>` is created for E
- **AND** `BodySourceTag<RigidBodyScopeTag>` is not written by the protocol command
- **AND** Relation Body source command systems remain responsible for writing source facts during an authorized tick

#### Scenario: Protocol uses generic public commands
- **WHEN** Relation Protocol public write commands are inspected
- **THEN** Body source declaration uses `DeclareBodySource<TScope>`
- **AND** Body source revocation uses `RevokeBodySource<TScope>`
- **AND** graph edge semantic declaration uses `WithEdgeTag<TEdgeTag>`
- **AND** concrete-only helpers are not the primary external protocol

#### Scenario: Protocol implementation stays under Relation
- **WHEN** Relation Protocol source files are inspected
- **THEN** protocol components are located under `Component/Domain/Relation`
- **AND** protocol systems are located under `System/Domain/Relation`
- **AND** no Relation Protocol implementation is introduced as a parallel Service or Infrastructure entry point

### Requirement: Body Source CRUD
Relation Protocol SHALL expose Body source declaration and revocation as CRUD commands so external callers do not directly add or remove `BodySourceTag<TScope>`.

#### Scenario: Declare source materializes scoped source fact
- **GIVEN** an available entity E
- **AND** a `BodySourceDeclareRequest<RigidBodyScopeTag>` targets E
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the rigid Body source command system updates
- **THEN** E has `BodySourceTag<RigidBodyScopeTag>`
- **AND** `BodyDirtyTag<RigidBodyScopeTag>` exists for Relation Body lifecycle reconciliation
- **AND** the declare request is consumed

#### Scenario: Declare source waits without active gameplay
- **GIVEN** a `BodySourceDeclareRequest<RigidBodyScopeTag>` targets entity E
- **AND** a tick pipeline event does not contain `ActiveGameplay`
- **WHEN** the rigid Body source command system updates
- **THEN** E does not receive `BodySourceTag<RigidBodyScopeTag>`
- **AND** the declare request remains available for a later authorized tick

#### Scenario: Pending source declaration is consumed
- **GIVEN** entity E has `PendingDestroy`
- **AND** a `BodySourceDeclareRequest<RigidBodyScopeTag>` targets E
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the rigid Body source command system updates
- **THEN** E does not receive `BodySourceTag<RigidBodyScopeTag>`
- **AND** the declare request is consumed

#### Scenario: Revoke source removes scoped source fact
- **GIVEN** an entity E has `BodySourceTag<RigidBodyScopeTag>`
- **AND** a `BodySourceRevokeRequest<RigidBodyScopeTag>` targets E
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the rigid Body source command system updates
- **THEN** E no longer has `BodySourceTag<RigidBodyScopeTag>`
- **AND** `BodyDirtyTag<RigidBodyScopeTag>` exists for Relation Body lifecycle reconciliation
- **AND** the revoke request is consumed

### Requirement: Generic Graph Edge Semantic Commands
Relation Protocol SHALL expose graph edge semantic commands through a generic `TEdgeTag` interface while keeping graph edge authority in `GraphEdge` plus approved edge semantic components.

#### Scenario: Generic create edge command carries semantic tag
- **WHEN** external code submits `CreateEdge(A, B).WithEdgeTag<HealthEdgeTag>()`
- **THEN** a `GraphCreateRequest` is created for A and B
- **AND** the request carries `HealthEdgeTag`
- **AND** the protocol command does not write `GraphEdge`

#### Scenario: Generic retag command declares full semantic set
- **GIVEN** an existing graph edge E has `HardEdgeTag` and `HealthEdgeTag`
- **WHEN** external code submits `RetagEdge(E).WithEdgeTag<HardEdgeTag>()`
- **THEN** a `GraphRetagRequest` is created for E
- **AND** the request carries `HardEdgeTag`
- **AND** the request does not carry `HealthEdgeTag`
- **AND** Graph lifecycle treats the request's Relation edge semantic components as the desired full semantic set

#### Scenario: Unknown runtime semantic registry is not required
- **WHEN** generic edge semantic commands are implemented
- **THEN** they use Relation-approved ECS edge semantic component types
- **AND** they do not require a runtime edge semantic registry
- **AND** they do not replace edge semantic components with enum or bitmask authority

### Requirement: Relation Protocol Read Boundary
Relation Protocol SHALL distinguish public read-only Relation facts from internal lifecycle implementation details.

#### Scenario: External resolver reads public Relation facts
- **WHEN** external resolver or behavior code needs Relation context
- **THEN** it may read `TreeFirstChild` and `TreeChild` as Tree facts
- **AND** it may read `GraphEdge`, edge semantic tags, and `GraphIncidentEdge` as Graph facts and derived index
- **AND** it may read `BodyTag`, `BodyTag<TScope>`, and `BodyMember` as Body facts
- **AND** it may read Tree and Body lifecycle transient events

#### Scenario: External resolver does not depend on internal details
- **WHEN** external resolver or behavior code is implemented
- **THEN** it does not write or depend on `TreeDirtyTag`
- **AND** it does not write or depend on `BodyDirtyTag<TScope>`
- **AND** it does not call `TransientEventWriter`
- **AND** it does not call `EntityLifecycle.TryRequestDestroy`
- **AND** it does not depend on concrete lifecycle system types as its protocol

#### Scenario: Incident index remains derived read-only state
- **WHEN** external resolver or behavior code reads `GraphIncidentEdge`
- **THEN** it treats the buffer as a derived index for lookup
- **AND** it treats `GraphEdge` plus edge semantic components as the authority for graph relations
- **AND** it does not write `GraphIncidentEdge`

### Requirement: Relation Protocol Does Not Create A Split Path
Relation Protocol SHALL NOT introduce a parallel authority, resolver, event dispatch, or cache path outside the existing Relation and Infrastructure systems.

#### Scenario: Protocol does not write authoritative relation facts
- **WHEN** Relation Protocol commands are submitted
- **THEN** the protocol command layer does not write `TreeChild`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write `PendingDestroy`
- **AND** it does not create transient events directly

#### Scenario: Protocol uses existing infrastructure boundaries
- **WHEN** Relation Protocol command systems consume requests
- **THEN** they require `TickPipelineEvent`
- **AND** they obey authorized tick flags for request consumption
- **AND** they use EntityLifecycle availability rules for target validation
- **AND** they do not bypass Deferred Destroy for destructive operations

#### Scenario: Protocol does not implement behavior resolver
- **WHEN** Relation Protocol is implemented
- **THEN** it does not resolve gameplay targets into claims
- **AND** it does not arbitrate behavior requests
- **AND** it does not solve motion plans
- **AND** it does not commit `GridPosition` or gameplay facts

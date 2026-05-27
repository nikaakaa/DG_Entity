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

### Requirement: Port Gameplay Catalog

Port gameplay SHALL define its directional tag ids and GE spec ids outside GE core lifecycle so Port remains a concrete gameplay effect rather than a built-in GE concept.

#### Scenario: Port ids are shared through concrete catalog
- **WHEN** Runtime World Editor, relation bridge, or tests apply or check directional port GE state
- **THEN** they use shared Port gameplay constants for `Port.Right`, `Port.Down`, `Port.Left`, and `Port.Up`
- **AND** they do not define those constants inside GE lifecycle systems

#### Scenario: Port spec ids grant port tags
- **WHEN** a port GE spec is registered for a direction
- **THEN** the spec id belongs to the Port gameplay catalog
- **AND** the spec grants the matching Port gameplay tag
- **AND** GE core lifecycle applies it as an ordinary GE spec

### Requirement: GE Port Relation Bridge

Relation Protocol SHALL support an approved bridge that reads GE directional port views and submits graph edge creation requests through the existing Relation Protocol write surface.

#### Scenario: Adjacent complementary ports submit hard edge request
- **GIVEN** entity A has `GridPosition(0,0)`, `GridPresenceTag`, `BodySourceTag<RigidBodyScopeTag>`, and GE owned tag `Port.Right`
- **AND** entity B has `GridPosition(1,0)`, `GridPresenceTag`, `BodySourceTag<RigidBodyScopeTag>`, and GE owned tag `Port.Left`
- **AND** no available hard graph edge already connects A and B
- **WHEN** the GE port relation bridge runs during an authorized ActiveGameplay tick
- **THEN** it submits `RelationCrud.CreateEdge(A, B).WithEdgeTag<HardEdgeTag>()`
- **AND** it does not write `GraphEdge` directly

#### Scenario: Bridge handles all cardinal complementary pairs
- **GIVEN** two available grid entities are adjacent on a cardinal axis
- **AND** their GE owned port tags face each other as Right/Left, Left/Right, Up/Down, or Down/Up
- **WHEN** the GE port relation bridge evaluates them
- **THEN** it may submit a hard edge create request for that pair

#### Scenario: Bridge ignores non-complementary ports
- **GIVEN** two available grid entities are adjacent
- **AND** their GE owned port tags do not face each other
- **WHEN** the GE port relation bridge evaluates them
- **THEN** it does not submit a graph edge create request for that pair

#### Scenario: Bridge ignores non-adjacent ports
- **GIVEN** two available grid entities have complementary GE owned port tags
- **AND** their grid positions are not adjacent in the matching cardinal direction
- **WHEN** the GE port relation bridge evaluates them
- **THEN** it does not submit a graph edge create request for that pair

### Requirement: GE Port Bridge Does Not Create A Split Path

The GE port relation bridge SHALL translate GE state views into Relation Protocol commands only, and SHALL NOT become a parallel relation, body, movement, or cache authority.

#### Scenario: Bridge writes only approved request
- **WHEN** the GE port relation bridge creates a connection intent
- **THEN** it creates a `GraphCreateRequest` through `RelationCrud`
- **AND** the request carries `HardEdgeTag`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write `BodyDirtyTag<RigidBodyScopeTag>`
- **AND** it does not write `GridPosition`
- **AND** it does not create `BehaviorRequest`

#### Scenario: Existing hard edge prevents duplicate request
- **GIVEN** an available `GraphEdge` with `HardEdgeTag` already connects A and B
- **AND** A and B still have complementary GE port tags
- **WHEN** the GE port relation bridge evaluates the pair
- **THEN** it does not submit another hard edge create request for the same unordered endpoints

#### Scenario: Bridge has no long-lived authority cache
- **WHEN** bridge source files are inspected
- **THEN** bridge state is derived from current GE owned tags, grid facts, and graph facts
- **AND** the bridge does not introduce a persistent port connection cache as authority


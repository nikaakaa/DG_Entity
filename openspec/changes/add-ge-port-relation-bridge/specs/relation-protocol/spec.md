## ADDED Requirements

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

## MODIFIED Requirements

### Requirement: Gameplay RigidBody Relation Adapter Port Edge

Relation Protocol SHALL support an approved Gameplay RigidBody relation adapter that reads GE directional port views and submits graph edge creation requests through the existing Relation Protocol write surface. The adapter SHALL evaluate port adjacency from current tick facts without requiring a persistent port connection cache or scanning every candidate pair when a grid-neighbor lookup is sufficient.

#### Scenario: Adjacent complementary ports submit hard edge request
- **GIVEN** entity A has `GridPosition(0,0)`, `GridPresenceTag`, `BodySourceTag<RigidBodyScopeTag>`, and GE owned tag `Port.Right`
- **AND** entity B has `GridPosition(1,0)`, `GridPresenceTag`, `BodySourceTag<RigidBodyScopeTag>`, and GE owned tag `Port.Left`
- **AND** no available hard graph edge already connects A and B
- **WHEN** the Gameplay RigidBody relation adapter runs during an authorized ActiveGameplay tick
- **THEN** it submits `RelationCrud.CreateEdge(A, B).WithEdgeTag<HardEdgeTag>()`
- **AND** it does not write `GraphEdge` directly

#### Scenario: Bridge handles all cardinal complementary pairs
- **GIVEN** two available grid entities are adjacent on a cardinal axis
- **AND** their GE owned port tags face each other as Right/Left, Left/Right, Up/Down, or Down/Up
- **WHEN** the Gameplay RigidBody relation adapter evaluates them
- **THEN** it may submit a hard edge create request for that pair

#### Scenario: Bridge ignores non-complementary ports
- **GIVEN** two available grid entities are adjacent
- **AND** their GE owned port tags do not face each other
- **WHEN** the Gameplay RigidBody relation adapter evaluates them
- **THEN** it does not submit a graph edge create request for that pair

#### Scenario: Bridge ignores non-adjacent ports
- **GIVEN** two available grid entities have complementary GE owned port tags
- **AND** their grid positions are not adjacent in the matching cardinal direction
- **WHEN** the Gameplay RigidBody relation adapter evaluates them
- **THEN** it does not submit a graph edge create request for that pair

#### Scenario: Adapter evaluates adjacency through current tick lookup
- **GIVEN** many available grid entities carry GE owned port tags in the same ActiveGameplay tick
- **WHEN** the Gameplay RigidBody relation adapter evaluates port connectivity
- **THEN** it derives candidate adjacency from current `GridPosition`, `GridPresenceTag`, `OwnedGameplayTag`, existing hard edges, and pending hard edge requests
- **AND** it can look up neighboring cells instead of scanning every candidate entity for every direction
- **AND** the lookup is discarded after the adapter update

#### Scenario: Same tick pair de-duplication
- **GIVEN** entities A and B have complementary port tags that could be discovered from both endpoint directions
- **WHEN** the Gameplay RigidBody relation adapter creates a hard edge request for A and B
- **THEN** it treats the unordered pair A/B as already pending for the rest of that adapter update
- **AND** it does not submit a second `GraphCreateRequest + HardEdgeTag` for the same unordered pair in the same tick

### Requirement: Gameplay RigidBody Relation Adapter Does Not Create A Split Path

The Gameplay RigidBody relation adapter SHALL translate GE state views into Relation Protocol commands and scoped BodySource grant inputs only, and SHALL NOT become a parallel relation, body, movement, or cache authority. Any temporary lookup used by the adapter SHALL be scoped to one update and SHALL NOT become a long-lived authority cache.

#### Scenario: Bridge writes only approved request
- **WHEN** the Gameplay RigidBody relation adapter creates a connection intent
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
- **WHEN** the Gameplay RigidBody relation adapter evaluates the pair
- **THEN** it does not submit another hard edge create request for the same unordered endpoints

#### Scenario: Adapter has no long-lived authority cache
- **WHEN** adapter source files are inspected
- **THEN** adapter state is derived from current GE owned tags, grid facts, graph facts, and scoped BodySource grant state
- **AND** the adapter does not introduce a persistent port connection cache as authority

#### Scenario: Temporary lookup is not authority
- **WHEN** the Gameplay RigidBody relation adapter builds lookup data during an ActiveGameplay update
- **THEN** that lookup is used only to avoid repeated scans in the current update
- **AND** it is not stored as a component, singleton, static authority state, or cross-tick cache
- **AND** Graph lifecycle and Body lifecycle remain responsible for materializing `GraphEdge` and `Body<RigidBodyScopeTag>`

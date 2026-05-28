## MODIFIED Requirements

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

## ADDED Requirements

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

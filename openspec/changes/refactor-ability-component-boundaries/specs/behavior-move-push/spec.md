## MODIFIED Requirements

### Requirement: Move Push Uses Domain Facts

Move / Push SHALL read grid occupancy and resolved Body facts from Domain, while reading pushability and movement lock semantics through an approved Movement semantic query. During migration the query MAY read legacy `PushableTag`, but long-term gameplay pushability SHOULD be expressed by gameplay tags such as `Movement.Pushable`. Legacy pushability SHALL NOT be treated as a generic Ability fact.

#### Scenario: Pushability is read through movement semantics
- **GIVEN** a blocker has either legacy `PushableTag` or owned gameplay tag `Movement.Pushable`
- **WHEN** move or push consequence resolve evaluates a blocked target cell
- **THEN** Movement semantic query may treat that blocker as a push entry
- **AND** MovePush systems do not compare concrete GE spec ids
- **AND** Grid and Relation modules do not decide push behavior

#### Scenario: Movement rules stay in Service Behavior
- **WHEN** move / push business logic determines blocked, downstream-request, or plan outcomes
- **THEN** that logic lives in Service / Behavior consequence or request stages
- **AND** Domain Grid remains responsible only for grid facts and spatial index data
- **AND** Commit remains responsible for authoritative `GridPosition` writes

#### Scenario: Translation lock blocks whole rigid body
- **GIVEN** a `Body<RigidBodyScopeTag>` contains members A and B
- **AND** member B has owned gameplay tag `Movement.TranslationLocked`
- **WHEN** Movement semantic query evaluates whether the body can translate
- **THEN** it returns blocked for the whole rigid body in v1
- **AND** it does not remove B from the Body
- **AND** it does not revoke `BodySourceTag<RigidBodyScopeTag>`

#### Scenario: PushableTag is compatibility only
- **WHEN** runtime files are inspected for direct `PushableTag` reads in Move / Push behavior
- **THEN** the compatibility read is localized to `MovementCapabilityQuery` or an equivalent Movement semantic query
- **AND** MovePush request declaration, reducer, solve, and handler systems do not each duplicate their own legacy pushable checks

### Requirement: MovePush Request Declaration Boundary

Move / Push request type identity, typed move direction input, typed push request input, downstream push dedupe metadata, causality metadata, and request declaration systems SHALL be implemented as MovePush-specific request modules, not as Behavior Request Core contracts or catch-all Ability contracts.

#### Scenario: MovePush request contracts are concrete
- **WHEN** MovePush request type ids, `MoveDirection`, `GridDirection`, or push propagation input components are implemented
- **THEN** they live under `Service/Behavior/Modules/Movement/MovePush/Request` or an equivalent MovePush request module
- **AND** `Service/Behavior/Pipeline/Request/Core` remains limited to generic request envelope and request-stage filter contracts
- **AND** `Domain/Ability` is not the owner of MovePush request input data

#### Scenario: MovePush declaration remains request-stage only
- **WHEN** Move / Push declaration systems process an eligible request
- **THEN** they may add `BehaviorRequestDeclaration`, typed movement input, resolver declarations, and request policy data
- **AND** they do not create Movement contributions
- **AND** they do not create final consequence plans
- **AND** they do not create downstream push requests
- **AND** they do not write authoritative world facts

### Requirement: Movement Semantic Query Boundary

Move / Push SHALL centralize movement gameplay tag, legacy trait, and modifier reads behind a Movement semantic query so Movement Solve and MovePush handlers do not each duplicate GE view or legacy component checks.

#### Scenario: Query reads gameplay tags without owning them
- **GIVEN** an entity has `OwnedGameplayTag` for `Movement.Pushable`
- **WHEN** Movement semantic query checks pushability
- **THEN** it may return pushable
- **AND** it does not add, remove, or modify `OwnedGameplayTag`
- **AND** it does not add, remove, or modify `ActiveGameplayEffect`

#### Scenario: Query preserves legacy compatibility
- **GIVEN** an entity has legacy `PushableTag`
- **AND** it does not have `OwnedGameplayTag` for `Movement.Pushable`
- **WHEN** Movement semantic query checks pushability during the migration period
- **THEN** it may return pushable
- **AND** the compatibility read is localized to the query

#### Scenario: Solve uses query result
- **WHEN** Movement Solve distinguishes `BlockedByObstacle` from `BlockedByPushable`
- **THEN** it uses the approved Movement semantic query result
- **AND** it does not directly compare concrete GE spec ids
- **AND** it does not become a GE aggregator

#### Scenario: Future push parameters require separate owner
- **WHEN** future `PushWeight`, `PushPower`, or equivalent movement parameters are introduced
- **THEN** they are defined by an approved movement parameter or GE modifier boundary
- **AND** this change does not make Movement semantic query a full Attribute or push-force solver

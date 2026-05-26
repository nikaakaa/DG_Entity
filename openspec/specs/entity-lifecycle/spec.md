# entity-lifecycle Specification

## Purpose
瀹氫箟 ECS 瀹炰綋鐢熷懡鍛ㄦ湡鐨勫簳灞傚閮ㄦ帴鍙ｏ細缁熶竴鍒ゆ柇瀹炰綋鏄惁鍙鏅€氭搷浣滀娇鐢紝骞剁粺涓€鎻愪氦寤惰繜鍒犻櫎璇锋眰銆?

## Requirements
### Requirement: Entity Operation Availability
The ECS infrastructure SHALL provide a single bottom-level API for determining whether an entity can be used by ordinary external operations.

#### Scenario: Existing non-pending entity is usable
- **GIVEN** an entity exists
- **AND** the entity does not have `PendingDestroy`
- **WHEN** external code checks operation availability through the infrastructure API
- **THEN** the entity is reported usable

#### Scenario: Pending destroy entity is not usable
- **GIVEN** an entity exists
- **AND** the entity has `PendingDestroy`
- **WHEN** external code checks operation availability through the infrastructure API
- **THEN** the entity is reported not usable

#### Scenario: Missing entity is not usable
- **GIVEN** an entity does not exist
- **WHEN** external code checks operation availability through the infrastructure API
- **THEN** the entity is reported not usable

### Requirement: Entity Destroy Request Submission
The ECS infrastructure SHALL provide a single bottom-level API for submitting deferred entity destroy requests.

#### Scenario: Usable entity receives destroy request
- **GIVEN** an entity is usable
- **WHEN** external code submits a destroy request through the infrastructure API
- **THEN** a `DestroyRequest` entity is created for the target
- **AND** the destroy reason is stored on the request

#### Scenario: Pending destroy entity does not receive duplicate destroy request
- **GIVEN** an entity has `PendingDestroy`
- **WHEN** external code submits a destroy request through the infrastructure API
- **THEN** no `DestroyRequest` entity is created

### Requirement: Domain Systems Use Entity Lifecycle Infrastructure
Request-consuming domain systems SHALL use the entity lifecycle infrastructure for lifecycle availability and destroy request submission.

#### Scenario: Domain request targets pending entity
- **GIVEN** a domain request targets an entity with `PendingDestroy`
- **WHEN** the domain lifecycle system consumes the request
- **THEN** the request is consumed
- **AND** the domain authoritative facts are not modified by that request

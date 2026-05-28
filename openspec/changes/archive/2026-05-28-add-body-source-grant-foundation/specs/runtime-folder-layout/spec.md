## ADDED Requirements

### Requirement: Gameplay Tag Abstraction Folder Layout

Runtime folder layout SHALL separate shared GameplayTag abstractions from concrete gameplay marker catalogs and their consuming systems.

#### Scenario: Shared gameplay tag abstractions are central
- **WHEN** developers inspect shared gameplay tag runtime code
- **THEN** `GameplayTagId`, owned tag view components, and exact tag query helpers are located under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Tag`
- **AND** this folder does not define concrete gameplay markers such as `BodySource.Rigid`, `Port.Right`, or `Movement.Pushable`

#### Scenario: Concrete marker catalogs live near consumers
- **WHEN** a concrete gameplay marker is defined
- **THEN** its catalog lives near the adapter or query that consumes it
- **AND** relation markers are not placed in GE core lifecycle folders
- **AND** movement markers are not placed in Relation folders

### Requirement: Gameplay Relation Adapter Folder Layout

Runtime folder layout SHALL place concrete gameplay-to-relation adapters under `Service/Gameplay/Relation` while keeping GE core lifecycle under `Service/Gameplay/Effect` and Relation authority under `Domain/Relation`.

#### Scenario: RigidBody relation adapter consumes source and edge markers
- **WHEN** developers inspect AOT runtime gameplay relation adapter files
- **THEN** rigid body source grant and upper-level edge marker consumer files are located under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/RigidBody`
- **AND** they are not placed under `Domain/Relation/Body`
- **AND** they are not placed inside GE core lifecycle folders

#### Scenario: Port is not a separate relation layer
- **WHEN** port marker handling is organized
- **THEN** it remains inside the RigidBody relation adapter folder
- **AND** no parallel `Service/Gameplay/Relation/PortBridge` module is introduced
- **AND** port marker handling still submits Relation Protocol graph commands rather than writing Relation authority facts

#### Scenario: HealthBody relation adapter has its own scope folder
- **WHEN** health body source gameplay tags are organized
- **THEN** they are located under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/HealthBody`
- **AND** they do not share the rigid body port catalog

#### Scenario: Movement semantics stay in Behavior Movement module
- **WHEN** movement gameplay tag and modifier reads are implemented
- **THEN** Movement semantic query files are located under `Service/Behavior/Modules/Movement/Semantics` or an equivalent Movement module subfolder
- **AND** concrete movement marker catalogs are located under that Movement semantics folder
- **AND** they are not placed under GE core lifecycle or Domain Relation folders

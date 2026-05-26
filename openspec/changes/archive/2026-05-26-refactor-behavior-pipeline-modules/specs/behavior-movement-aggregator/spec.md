## MODIFIED Requirements
### Requirement: Movement Module Folder Boundary
Movement Aggregator SHALL live under the Behavior Modules folder as a Movement behavior family. Shared movement contribution and aggregation contracts SHALL live under `Modules/Movement/Core`, grid-body movement solve and plan build implementation SHALL live under `Modules/Movement/Grid`, and concrete Move / Push adapters SHALL live under `Modules/Movement/MovePush`.

#### Scenario: Movement files are under Behavior Modules
- **WHEN** Movement Aggregator code is inspected
- **THEN** shared movement code is placed under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core`
- **AND** grid-body movement solve and plan build code is placed under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid`
- **AND** Move / Push adapter code is placed under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush`

#### Scenario: Core owns movement abstraction contracts
- **WHEN** movement contribution or aggregation contracts are implemented
- **THEN** contribution, aggregate, aggregator, and abstract outcome contracts live in `Modules/Movement/Core`
- **AND** Core does not depend on MovePush request type ids, PushRequest input, dedupe, causality, or `PushRequestCreated`

#### Scenario: Grid owns grid movement implementation
- **WHEN** movement solve reads `BodyMember`, `GridPosition`, or `GridSpatialIndex`
- **THEN** that solve / plan build implementation lives under `Modules/Movement/Grid`
- **AND** it is not presented as a universal behavior abstraction

#### Scenario: MovePush owns concrete producer behavior
- **WHEN** Move / Push request setup, contribution production, or pushable outcome handling is implemented
- **THEN** the implementation lives under `Modules/Movement/MovePush`
- **AND** it may depend on Movement Core contracts and shared Pipeline contracts
- **AND** it does not create a private pipeline, private Commit, or private ResultLifecycle

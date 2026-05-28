## MODIFIED Requirements

### Requirement: Behavior Pipeline Modules Folder Layout
Behavior Service runtime code SHALL distinguish stable pipeline code from concrete behavior modules in folder layout. Stable behavior stage contracts and systems SHALL live under `Service/Behavior/Pipeline`, while concrete behavior-family adapters SHALL live under `Service/Behavior/Modules`. Concrete module adapters may use local subfolders such as `Request`, `Consequence`, `Presentation`, or `Debug` to describe the shared stage they plug into, but those subfolders SHALL NOT become private pipelines.

#### Scenario: Behavior folder exposes Pipeline and Modules
- **WHEN** developers inspect `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
- **THEN** they can identify `Pipeline` as the stable Behavior Service execution path
- **AND** they can identify `Modules` as the location for concrete behavior-family adapters

#### Scenario: Folder refactor preserves runtime semantics
- **WHEN** Behavior files are moved under `Pipeline` and `Modules`
- **THEN** ECS system order, TickPipeline authorization, component shape, assembly identity, and authority boundaries remain unchanged
- **AND** no new request entry, EventBus, Motion queue, Commit path, or ResultLifecycle path is introduced

#### Scenario: Modules do not fork the pipeline
- **WHEN** a concrete behavior module needs request declaration, consequence production, or presentation helper code
- **THEN** it may place adapter systems under its module folder
- **AND** those systems still run in the shared Behavior Pipeline system groups
- **AND** the module does not create private Commit, private ResultLifecycle, or private TickPipeline groups

#### Scenario: Pipeline folder does not host concrete request adapters
- **WHEN** a concrete request family such as MovePush, future Rotate, or future Rope defines request ids and typed inputs
- **THEN** those files live under `Service/Behavior/Modules/<Family>` or an approved concrete module subfolder
- **AND** they do not live under `Service/Behavior/Pipeline/Request/Core`

#### Scenario: Shared resolver helpers remain under Pipeline Resolver
- **WHEN** a helper only writes generic resolver marker / scope / edge filter contract components
- **THEN** it may live under `Service/Behavior/Pipeline/Resolver`
- **AND** it remains business agnostic and non-authoritative

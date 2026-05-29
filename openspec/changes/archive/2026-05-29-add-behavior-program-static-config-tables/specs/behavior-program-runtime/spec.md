## ADDED Requirements

### Requirement: Behavior Program Tables Produce Runtime Definitions
Behavior Program Runtime SHALL support Excel / Luban static configuration tables that generate runtime-consumable behavior definitions. The runtime execution loop SHALL consume generated runtime definition data and SHALL NOT parse table source formats during normal advancement.

#### Scenario: Tables generate definition runtime data
- **GIVEN** Excel tables define a behavior definition, program steps, and result transitions
- **WHEN** the behavior static configuration generation pipeline runs
- **THEN** it produces generated runtime catalog data for `BehaviorDefinition`
- **AND** it produces generated runtime catalog data for `BehaviorStep`
- **AND** it produces generated runtime catalog data for `BehaviorResultTransition`
- **AND** the generated data uses numeric ids resolved from `IdRegistry`

#### Scenario: Runtime does not read source tables
- **WHEN** `BehaviorProgramRuntimeAdvanceSystem` advances a runtime
- **THEN** it reads `BehaviorDefinition`, `BehaviorStep`, `BehaviorResultTransition`, or approved equivalent runtime data
- **AND** it does not read Excel files
- **AND** it does not read Luban JSON files
- **AND** it does not parse string business ids
- **AND** it does not use reflection metadata or editor objects to discover behavior definitions

### Requirement: Behavior Starts Use Definition Ids
Behavior Program Runtime SHALL start configured behaviors through stable `BehaviorDefinitionId` values rather than requiring external callers to provide a runtime `BehaviorDefinition` entity.

#### Scenario: Start request resolves definition id
- **GIVEN** a generated static configuration bootstrap has created a `BehaviorDefinition` entity for definition id X
- **AND** a `BehaviorStartRequest` carries definition id X
- **WHEN** the start request system processes the request
- **THEN** it creates a behavior runtime
- **AND** the runtime stores a `BehaviorDefinitionRef` pointing to the pre-created definition entity
- **AND** the caller does not need to know the definition entity

#### Scenario: Unknown definition id fails deterministically
- **GIVEN** a `BehaviorStartRequest` carries definition id X
- **AND** no generated definition entity exists for X
- **WHEN** the start request system processes the request
- **THEN** it does not create a behavior runtime
- **AND** it reports a deterministic failure or diagnostic through the approved runtime-control path
- **AND** it does not create behavior requests
- **AND** it does not write authoritative world facts

### Requirement: Static Config Bootstrap Owns Definition Entity Creation
Behavior Program Runtime SHALL let the static configuration layer create generated `BehaviorDefinition` entities before normal runtime start processing. Runtime program systems SHALL NOT instantiate definitions from raw table rows on demand.

#### Scenario: Bootstrap pre-creates definitions
- **GIVEN** generated definition catalog data exists
- **WHEN** the static configuration bootstrap runs
- **THEN** it creates one runtime definition entity per enabled behavior definition
- **AND** each entity has `BehaviorDefinition`
- **AND** each entity has a `BehaviorStep` buffer
- **AND** each entity has a `BehaviorResultTransition` buffer when transitions are configured
- **AND** each entity can be looked up by `BehaviorDefinitionId`

#### Scenario: Pipeline folder does not host generated definition catalog
- **WHEN** generated behavior program catalog code is inspected
- **THEN** generated definition catalog files live under `Service/Behavior/StaticConfig`
- **AND** generated definition catalog files do not live under `Service/Behavior/Pipeline`

### Requirement: Program Step Table Uses Numeric Step Indexes
Behavior program step tables SHALL identify step positions with numeric `stepIndex` values that are converted directly to runtime step indexes. Step tables SHALL NOT require a separate string step id for runtime branch targets.

#### Scenario: Step indexes are continuous
- **GIVEN** a behavior definition has configured program steps
- **WHEN** the table generation validation runs
- **THEN** step indexes for that definition start at 0
- **AND** step indexes are continuous
- **AND** duplicate step indexes fail validation

#### Scenario: Branch and jump targets use step indexes
- **GIVEN** a configured jump or branch transition targets a step
- **WHEN** the table generation validation runs
- **THEN** the target is expressed as a numeric step index
- **AND** the target step index must exist in the same behavior definition
- **AND** the generated runtime data uses the existing `StepIndex`, `FromStepIndex`, and `NextStepIndex` fields

### Requirement: Program Tables Preserve VM Instruction Boundary
Behavior program tables SHALL use the existing stable VM instruction enums for step operations and branch fallback shape, while using ids for extendable behavior concepts.

#### Scenario: Stable VM ops use enum values
- **GIVEN** a configured step has an operation
- **WHEN** table data is generated for runtime
- **THEN** the operation maps to an existing `BehaviorStepAdvanceMode`
- **AND** unknown operation names or values fail generation
- **AND** the generated runtime data does not create a new module-specific VM operation

#### Scenario: Extendable concepts use ids
- **GIVEN** a configured request step references a request type
- **WHEN** table data is generated for runtime
- **THEN** the request reference resolves through `IdRegistry` as a `RequestType`
- **AND** result transition reasons resolve through `IdRegistry` as `ResultReason`
- **AND** behavior definitions resolve through `IdRegistry` as `BehaviorDefinition`
- **AND** the runtime hot path consumes numeric ids only

### Requirement: Program Table Validation Rejects Invalid Control Flow
Behavior program table generation SHALL validate control-flow shape before runtime execution so invalid definitions are rejected or reported before normal behavior advancement.

#### Scenario: Invalid request step fails validation
- **GIVEN** a configured `WaitRequest` step has no request id
- **WHEN** table generation validation runs
- **THEN** validation fails

#### Scenario: Invalid non-request step fails validation
- **GIVEN** a configured `Finish`, `Fail`, `Jump`, `BranchOnLastResult`, `SameTick`, `NextTick`, or `WaitTicks` step carries a request id
- **WHEN** table generation validation runs
- **THEN** validation fails

#### Scenario: Invalid transition source fails validation
- **GIVEN** a configured result transition references a `fromStepIndex`
- **AND** that step is not `BranchOnLastResult`
- **WHEN** table generation validation runs
- **THEN** validation fails

#### Scenario: Duplicate transitions fail validation
- **GIVEN** two configured transitions for the same behavior definition, same from step, same result class, and same exact reason id
- **WHEN** table generation validation runs
- **THEN** validation fails
- **AND** two any-reason transitions for the same behavior definition, same from step, and same result class also fail validation

### Requirement: Program Config Does Not Bypass Behavior Aggregation Points
Behavior program configuration SHALL only decide runtime control flow. It SHALL NOT bypass request declaration, resolver, module reducer or solver, plan arbitration, commit, or result lifecycle.

#### Scenario: Configured request enters existing pipeline
- **GIVEN** a generated behavior definition contains a `WaitRequest` step for a request type
- **WHEN** runtime advances that step
- **THEN** it creates a standard `BehaviorRequest` envelope
- **AND** that request still goes through request declaration
- **AND** it still goes through resolver
- **AND** it still goes through approved module reducer or solver stages when applicable
- **AND** it still goes through plan arbitration and commit when applicable
- **AND** request completion still reaches runtime through the request-result lifecycle

#### Scenario: Config does not write authority
- **WHEN** generated program configuration is bootstrapped or executed
- **THEN** it does not write `GridPosition`
- **AND** it does not write `TreeChild`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write authoritative gameplay tag facts
- **AND** it does not create transient gameplay events

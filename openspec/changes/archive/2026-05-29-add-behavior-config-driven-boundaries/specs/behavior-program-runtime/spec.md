## ADDED Requirements

### Requirement: Behavior Config Owns Program Flow Only
Behavior Program Runtime SHALL treat behavior configuration as program flow data for runtime advancement, request emission, waits, branches, jumps, finish, and fail states. Behavior configuration SHALL NOT directly perform resolver work, consequence solving, plan arbitration, commit, result lifecycle, or authoritative world fact writes.

#### Scenario: Configured program emits request envelope only
- **GIVEN** a configured behavior definition contains a request step with a `RequestTypeId`
- **WHEN** Program Runtime advances that step
- **THEN** it creates a standard `BehaviorRequest` envelope
- **AND** it records runtime wait state according to the configured step
- **AND** it does not add concrete resolver output
- **AND** it does not add movement contribution
- **AND** it does not add consequence plan data
- **AND** it does not write authoritative world facts

#### Scenario: Configured branch uses result register only
- **GIVEN** a configured behavior definition contains `BranchOnLastResult`
- **AND** the runtime has a matching `BehaviorLastResult`
- **WHEN** Program Runtime advances the branch
- **THEN** it selects the next step from configured result transitions
- **AND** it does not inspect Movement reducer output
- **AND** it does not inspect Plan Arbitration decisions directly
- **AND** it does not inspect Commit internals directly

#### Scenario: VM core remains concrete module agnostic
- **WHEN** Program Runtime creates or advances configured steps
- **THEN** Runtime core does not reference MovePush request type helpers, MoveDirection, BehaviorPushRequestInput, Movement contribution components, plan effect components, or concrete Commit systems

### Requirement: Behavior Config Source Produces Validated Definitions
Behavior configuration sources SHALL be converted into validated runtime definition data before normal runtime execution. The runtime execution loop SHALL consume `BehaviorDefinition`, `BehaviorStep`, `BehaviorResultTransition`, and approved equivalent definition data rather than parsing editor, table, or authoring formats directly on the hot path.

#### Scenario: Config source is converted before execution
- **GIVEN** a Luban-like behavior configuration source describes steps and result transitions
- **WHEN** the configuration is prepared for runtime
- **THEN** it produces `BehaviorDefinition`, `BehaviorStep`, `BehaviorResultTransition`, or approved equivalent runtime data
- **AND** Program Runtime advances only the runtime data
- **AND** Program Runtime does not parse raw table rows, text, editor objects, or reflection metadata during normal advancement

#### Scenario: Test builder is not production source
- **GIVEN** EditMode tests use a builder to create behavior definition data
- **WHEN** the production behavior configuration path is inspected
- **THEN** the test builder is not treated as the runtime configuration source
- **AND** the production path remains oriented toward Luban-generated data, baked ECS entities, or approved equivalent runtime data

#### Scenario: Invalid configured definition is reported before runtime
- **GIVEN** a behavior configuration source contains an out-of-range branch target or duplicate transition
- **WHEN** the definition validation path runs
- **THEN** validation reports diagnostics before normal runtime execution
- **AND** validation does not create behavior requests
- **AND** validation does not write authoritative world facts

#### Scenario: Runtime keeps safe failure path
- **GIVEN** invalid definition data reaches Program Runtime despite validation
- **WHEN** the runtime attempts an invalid jump or branch
- **THEN** it fails deterministically using existing runtime safety behavior
- **AND** it does not write authoritative world facts

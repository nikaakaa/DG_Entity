## MODIFIED Requirements

### Requirement: Runtime Request Input Transfer
Behavior Program Runtime SHALL transfer approved runtime input from a behavior start request to behavior requests emitted by configured request steps without reading static Excel/Luban data, without referencing concrete behavior-family typed inputs in Program Runtime core, and without writing authoritative world facts.

#### Scenario: Command binding remains outside VM hot path
- **GIVEN** static command bindings are generated from Excel / Luban data
- **WHEN** Behavior Program Runtime advances a behavior runtime
- **THEN** Program Runtime does not read the command binding catalog directly
- **AND** Program Runtime only consumes the already-created `BehaviorStartRequest` and runtime input components
- **AND** command binding generated code stays under `Service/Behavior/StaticConfig/Generated`

#### Scenario: Move runtime input is transferred by module adapter
- **GIVEN** a behavior start request starts the configured `尝试移动` behavior for actor A
- **AND** the start request carries MovePush direction input D as runtime data
- **WHEN** Program Runtime executes the configured `WaitRequest(移动请求)` step
- **THEN** it creates a standard `BehaviorRequest(Move)` for actor A
- **AND** an approved MovePush input transfer adapter or generated input transfer adapter attaches direction input D to the emitted request
- **AND** the emitted request uses A as the Move target
- **AND** direction D is not read from the behavior definition table
- **AND** Program Runtime core does not directly reference `MoveDirection`

#### Scenario: Input transfer does not write facts
- **WHEN** runtime input is transferred to an emitted request
- **THEN** it does not write `GridPosition`
- **AND** it does not write resolver output
- **AND** it does not write movement contribution
- **AND** it does not write consequence plan
- **AND** it does not create downstream requests
- **AND** it does not commit authoritative world facts

#### Scenario: Non-move requests do not receive Move input by default
- **GIVEN** a runtime has MovePush direction input
- **WHEN** Program Runtime emits a configured request whose request type is not `移动请求`
- **THEN** the emitted request does not receive MovePush direction input solely because the runtime has it

#### Scenario: Program Runtime remains typed-input agnostic
- **WHEN** Program Runtime input transfer code is inspected
- **THEN** it does not reference `MoveDirection`
- **AND** it does not reference `BehaviorPushRequestInput`
- **AND** it does not reference future concrete behavior-family typed input components
- **AND** concrete typed input copying is owned by module adapters or approved generated adapters

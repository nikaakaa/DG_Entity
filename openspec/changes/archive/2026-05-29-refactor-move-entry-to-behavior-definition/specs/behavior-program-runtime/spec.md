## ADDED Requirements

### Requirement: Runtime Request Input Transfer
Behavior Program Runtime SHALL transfer approved runtime input from a behavior start request to behavior requests emitted by configured request steps without reading static Excel/Luban data or writing authoritative world facts.

#### Scenario: Command binding remains outside VM hot path
- **GIVEN** static command bindings are generated from Excel / Luban data
- **WHEN** Behavior Program Runtime advances a behavior runtime
- **THEN** Program Runtime does not read the command binding catalog directly
- **AND** Program Runtime only consumes the already-created `BehaviorStartRequest` and runtime input components
- **AND** command binding generated code stays under `Service/Behavior/StaticConfig/Generated`

#### Scenario: Move runtime input is transferred to emitted request
- **GIVEN** a behavior start request starts the configured `尝试移动` behavior for actor A
- **AND** the start request carries MovePush direction input D as runtime data
- **WHEN** Program Runtime executes the configured `WaitRequest(移动请求)` step
- **THEN** it creates a standard `BehaviorRequest(Move)` for actor A
- **AND** the emitted request carries MovePush direction input D
- **AND** the emitted request uses A as the Move target
- **AND** direction D is not read from the behavior definition table

#### Scenario: Input transfer does not write facts
- **WHEN** Program Runtime transfers runtime input to an emitted request
- **THEN** it does not write `GridPosition`
- **AND** it does not write resolver output
- **AND** it does not write movement contribution
- **AND** it does not write consequence plan
- **AND** it does not commit authoritative world facts

#### Scenario: Non-move requests do not receive Move input by default
- **GIVEN** a runtime has MovePush direction input
- **WHEN** Program Runtime emits a configured request whose request type is not `移动请求`
- **THEN** the emitted request does not receive MovePush direction input solely because the runtime has it

### Requirement: Configured Move Request Equivalence
Behavior Program Runtime SHALL emit the configured first Move request of `尝试移动` with request data equivalent to the previous approved Move entry, before Runtime World Editor or Debug PlayerControl migrate to behavior start requests.

#### Scenario: Configured first Move request matches old entry semantics
- **GIVEN** the configured `尝试移动` behavior is started for actor A with direction Right
- **WHEN** the VM emits its first Move request
- **THEN** the request has `Actor = A`
- **AND** the request has `Target = A`
- **AND** the request has request type `移动请求`
- **AND** the request carries direction Right
- **AND** the request has priority 1
- **AND** the request continues through the existing behavior request pipeline

## MODIFIED Requirements

### Requirement: Request Yield And Result Resume
Behavior Program Runtime SHALL let configured request steps yield to behavior requests and resume from behavior results according to configured continuation policy.

#### Scenario: Request step yields runtime
- **GIVEN** a running runtime executes a request step
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** the advancement system applies the step
- **THEN** it creates a behavior request with a deterministic request id
- **AND** it records `BehaviorWaitRequest` on the runtime
- **AND** the runtime enters `WaitingForRequest`

#### Scenario: Result recovery can continue according to strategy
- **GIVEN** a runtime is waiting for request id R
- **AND** a matching `BehaviorResult` exists for R
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** result recovery runs
- **THEN** the runtime may return to `Running`
- **AND** same-tick continuation is allowed only when the configured strategy and deterministic budget allow it

#### Scenario: Same tick does not recursively re-enter VM
- **GIVEN** a behavior request is created during the current simulation tick
- **WHEN** its downstream result is emitted in that same tick
- **THEN** the runtime does not re-enter the next VM advancement cycle recursively in the same tick
- **AND** the result remains valid for the next authorized VM cycle

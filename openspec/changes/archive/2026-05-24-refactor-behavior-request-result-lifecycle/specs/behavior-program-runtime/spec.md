## MODIFIED Requirements

### Requirement: Request Yield And Result Resume
Behavior Program Runtime SHALL let configured request steps yield to behavior requests and resume from behavior results according to configured continuation policy, while preserving a deterministic tick boundary between new request emission and result-driven runtime re-entry.

#### Scenario: Request step yields runtime
- **GIVEN** a running runtime executes a request step
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** the advancement system applies the step
- **THEN** it creates a behavior request with a deterministic request id
- **AND** it records `BehaviorWaitRequest` on the runtime
- **AND** the runtime enters `WaitingForRequest`

#### Scenario: Current tick request can enter downstream service phases
- **GIVEN** a runtime creates a behavior request during simulation tick T
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** the service phase continues after runtime advancement
- **THEN** approved resolver and request lifecycle systems may process that request during tick T
- **AND** the request does not need to wait until tick T+1 merely because it was created by runtime advancement

#### Scenario: Current tick result does not recursively re-enter runtime
- **GIVEN** a behavior request is created during simulation tick T
- **AND** resolver or lifecycle emits a matching `BehaviorResult` during tick T
- **WHEN** the service phase continues during tick T
- **THEN** the same runtime is not resumed from that result again during tick T
- **AND** the result remains eligible for the next authorized behavior VM result recovery phase according to `ReadyTick`

#### Scenario: Result recovery can continue according to strategy
- **GIVEN** a runtime is waiting for request id R
- **AND** a matching ready `BehaviorResult` exists for R
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** result recovery runs before runtime advancement
- **THEN** the runtime may return to `Running`
- **AND** same-tick continuation after recovery is allowed only when the configured strategy and deterministic budget allow it

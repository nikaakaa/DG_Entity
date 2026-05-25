## MODIFIED Requirements

### Requirement: Result Correlation
Behavior Runtime Kernel SHALL resume waiting runtimes only when a BehaviorResult carries the RequestId that the runtime is waiting for.

#### Scenario: Matching result resumes waiting runtime
- **GIVEN** a behavior runtime is waiting for RequestId R
- **AND** a `BehaviorResult` exists for RequestId R
- **AND** a `TickPipelineEvent` exists with `BehaviorVm`
- **WHEN** the kernel processes behavior results
- **THEN** the runtime consumes or records that matching result
- **AND** the runtime leaves `WaitingForRequest`

#### Scenario: Different result is ignored
- **GIVEN** a behavior runtime is waiting for RequestId R1
- **AND** a `BehaviorResult` exists for RequestId R2
- **AND** R1 and R2 are different
- **AND** a `TickPipelineEvent` exists with `BehaviorVm`
- **WHEN** the kernel processes behavior results
- **THEN** the runtime remains waiting for R1
- **AND** the R2 result does not resume that runtime

#### Scenario: Failed result wakes runtime into failed state
- **GIVEN** a behavior runtime is waiting for RequestId R
- **AND** a failed, blocked, or rejected `BehaviorResult` exists for RequestId R
- **AND** a `TickPipelineEvent` exists with `BehaviorVm`
- **WHEN** the kernel processes behavior results
- **THEN** the runtime is not left waiting
- **AND** the runtime state becomes `Failed`

#### Scenario: Stale result is ignored after terminal state
- **GIVEN** a behavior runtime is `Finished`, `Failed`, or `Interrupted`
- **AND** a `BehaviorResult` exists for a RequestId previously associated with that runtime
- **AND** a `TickPipelineEvent` exists with `BehaviorVm`
- **WHEN** the kernel processes behavior results
- **THEN** the runtime remains in its terminal state

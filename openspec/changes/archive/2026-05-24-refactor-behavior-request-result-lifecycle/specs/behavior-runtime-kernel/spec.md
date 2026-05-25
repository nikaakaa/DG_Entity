## MODIFIED Requirements

### Requirement: Result Correlation
Behavior Runtime Kernel SHALL process only ready `BehaviorResult` entities, resume waiting runtimes only when a result carries the RequestId that the runtime is waiting for, and mark non-resumable ready results with an explicit terminal handling state so they do not leak.

#### Scenario: Matching ready result resumes waiting runtime
- **GIVEN** a behavior runtime is waiting for RequestId R
- **AND** a ready `BehaviorResult` exists for RequestId R
- **AND** a `TickPipelineEvent` exists with `BehaviorVm`
- **WHEN** the kernel processes behavior results
- **THEN** the runtime consumes or records that matching result
- **AND** the runtime leaves `WaitingForRequest`

#### Scenario: Not-ready result is deferred
- **GIVEN** a behavior runtime is waiting for RequestId R
- **AND** a `BehaviorResult` exists for RequestId R
- **AND** the result `ReadyTick` is greater than the current `SimulationTick`
- **AND** a `TickPipelineEvent` exists with `BehaviorVm`
- **WHEN** the kernel processes behavior results
- **THEN** the runtime remains waiting for R
- **AND** the result is not consumed or closed

#### Scenario: Different result is ignored for the waiting runtime
- **GIVEN** a behavior runtime is waiting for RequestId R1
- **AND** a ready `BehaviorResult` exists for RequestId R2
- **AND** R1 and R2 are different
- **AND** a `TickPipelineEvent` exists with `BehaviorVm`
- **WHEN** the kernel processes behavior results
- **THEN** the runtime remains waiting for R1
- **AND** the R2 result does not resume that runtime

#### Scenario: Failed result wakes runtime into failed state
- **GIVEN** a behavior runtime is waiting for RequestId R
- **AND** a ready failed, blocked, or rejected `BehaviorResult` exists for RequestId R
- **AND** a `TickPipelineEvent` exists with `BehaviorVm`
- **WHEN** the kernel processes behavior results
- **THEN** the runtime is not left waiting
- **AND** the runtime state becomes `Failed`

#### Scenario: Terminal runtime does not leak stale result
- **GIVEN** a behavior runtime is `Finished`, `Failed`, or `Interrupted`
- **AND** a ready `BehaviorResult` exists for a RequestId previously associated with that runtime
- **AND** a `TickPipelineEvent` exists with `BehaviorVm`
- **WHEN** the kernel processes behavior results
- **THEN** the runtime remains in its terminal state
- **AND** the stale result is marked as closed or otherwise made eligible for cleanup

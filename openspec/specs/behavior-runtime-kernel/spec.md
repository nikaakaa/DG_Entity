# behavior-runtime-kernel Specification

## Purpose
TBD - created by archiving change add-behavior-runtime-kernel. Update Purpose after archive.
## Requirements
### Requirement: Minimal Runtime State
Behavior Runtime Kernel SHALL provide a minimal behavior runtime entity state model that can represent running, waiting, finished, failed, and interrupted runtimes without writing authoritative world facts.

#### Scenario: Runtime starts running
- **WHEN** a behavior runtime is created with valid owner context
- **THEN** it has a runtime state equivalent to `Running`
- **AND** it does not write `GridPosition`, `TreeChild`, `GraphEdge`, or `BodyMember`

#### Scenario: Runtime can wait for request result
- **GIVEN** a behavior runtime has emitted or been associated with RequestId R
- **WHEN** the runtime waits for R
- **THEN** the runtime state is `WaitingForRequest`
- **AND** the runtime records RequestId R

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

### Requirement: Behavior Tick Authorization
Behavior Runtime Kernel SHALL process behavior result recovery only when the current TickPipelineEvent authorizes behavior VM work.

#### Scenario: BehaviorVm flag allows result recovery
- **GIVEN** a behavior runtime is waiting for RequestId R
- **AND** a matching `BehaviorResult` exists
- **AND** a `TickPipelineEvent` exists with `BehaviorVm`
- **WHEN** the kernel updates
- **THEN** the runtime may recover from the waiting state

#### Scenario: Missing BehaviorVm flag keeps runtime waiting
- **GIVEN** a behavior runtime is waiting for RequestId R
- **AND** a matching `BehaviorResult` exists
- **AND** a `TickPipelineEvent` exists without `BehaviorVm`
- **WHEN** the kernel updates
- **THEN** the runtime remains `WaitingForRequest`

#### Scenario: Cleanup does not recover behavior runtime
- **GIVEN** a behavior runtime is waiting for RequestId R
- **AND** a matching `BehaviorResult` exists
- **AND** the only current tick authorization is cleanup
- **WHEN** the kernel updates
- **THEN** the runtime remains `WaitingForRequest`

### Requirement: Stale Result Handling
Behavior Runtime Kernel SHALL ignore stale results for runtimes that are already finished, failed, or interrupted.

#### Scenario: Finished runtime ignores stale result
- **GIVEN** a behavior runtime is `Finished`
- **AND** a `BehaviorResult` exists for a RequestId previously associated with that runtime
- **AND** a `TickPipelineEvent` exists with `BehaviorVm`
- **WHEN** the kernel processes behavior results
- **THEN** the runtime remains `Finished`

#### Scenario: Interrupted runtime ignores stale result
- **GIVEN** a behavior runtime is `Interrupted`
- **AND** a `BehaviorResult` exists for a RequestId previously associated with that runtime
- **AND** a `TickPipelineEvent` exists with `BehaviorVm`
- **WHEN** the kernel processes behavior results
- **THEN** the runtime remains `Interrupted`

### Requirement: Kernel Does Not Create Authority Split Path
Behavior Runtime Kernel SHALL NOT bypass existing Domain, Infrastructure, Relation Protocol, Behavior consequence resolve, or Commit boundaries.

#### Scenario: Kernel does not write authoritative facts
- **WHEN** the kernel processes behavior runtimes or results
- **THEN** it does not write `GridPosition`
- **AND** it does not write `TreeChild`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write `PendingDestroy`

#### Scenario: Kernel does not implement request, resolver, or motion
- **WHEN** the kernel is implemented
- **THEN** it does not allocate RequestId values
- **AND** it does not emit behavior requests
- **AND** it does not resolve targets into Body motion plans
- **AND** it does not arbitrate behavior claims
- **AND** it does not commit gameplay fact changes


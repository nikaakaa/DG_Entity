# behavior-request-lifecycle Specification

## Purpose
TBD - created by archiving change add-behavior-request-result-lifecycle. Update Purpose after archive.
## Requirements
### Requirement: Behavior Request Result Lifecycle Boundary
Behavior request lifecycle SHALL convert terminal request states into final `BehaviorResult` entities and SHALL keep result consumption separate from request emission.

#### Scenario: Terminal request emits final result
- **GIVEN** a behavior request is marked terminal by resolver, claim, arbitration, or commit handling
- **WHEN** the lifecycle layer runs
- **THEN** it emits a final `BehaviorResult` for the original `RequestId`
- **AND** it does not require upper layers to each create their own final result shape

#### Scenario: Successful request does not emit duplicate results
- **GIVEN** a behavior request already has a successful downstream outcome
- **WHEN** the lifecycle layer runs
- **THEN** it does not emit a duplicate `BehaviorResult`

#### Scenario: Same tick does not recursively resume the same runtime
- **GIVEN** a behavior request and its final result are produced during the same simulation tick
- **WHEN** the lifecycle layer makes the result available
- **THEN** the runtime does not recursively re-enter a second VM advancement cycle in that same tick

### Requirement: Behavior Request Result Cleanup
Behavior request lifecycle SHALL clean up consumed request and result entities only after they are no longer needed by runtime/kernel processing.

#### Scenario: Consumed result can be cleaned up
- **GIVEN** a `BehaviorResult` has already been consumed by runtime/kernel processing
- **WHEN** cleanup runs
- **THEN** the consumed result can be removed

#### Scenario: Consumed request can be cleaned up
- **GIVEN** a `BehaviorRequest` has already produced its final lifecycle outcome and no further layers need it
- **WHEN** cleanup runs
- **THEN** the consumed request can be removed

#### Scenario: Cleanup does not change authority
- **WHEN** the request-result lifecycle cleans request or result entities
- **THEN** it does not write `GridPosition`, `TreeChild`, `GraphEdge`, or `BodyMember`

### Requirement: Behavior Request Lifecycle Runs After Runtime Request Emission
Behavior request lifecycle SHALL run in the service phase after runtime advancement and approved request downstream processing, so current tick requests can be finalized without allowing same-tick result recursion. Its ordering constraints SHALL be expressed with valid DOTS system group relationships and SHALL NOT rely on invalid or ignored `UpdateBefore` / `UpdateAfter` attributes.

#### Scenario: Current tick request can produce final result
- **GIVEN** runtime advancement creates a `BehaviorRequest` during simulation tick T
- **AND** resolver marks that request terminal during tick T
- **WHEN** request lifecycle runs during tick T
- **THEN** it may emit the final `BehaviorResult` for the request
- **AND** that result is not consumed by the same runtime during tick T

#### Scenario: Real system group order is validated
- **WHEN** behavior VM lifecycle tests verify request/result flow
- **THEN** at least one test uses the real `TickServiceSystemGroup` order or an equivalent group-order harness
- **AND** the test does not rely only on manually calling systems in an impossible order

#### Scenario: Ordering attributes are valid
- **WHEN** Unity builds the Behavior Service system ordering
- **THEN** lifecycle and runtime ordering declarations do not produce invalid `UpdateBefore` or `UpdateAfter` warnings for `BehaviorRequestResultLifecycleSystem`, `BehaviorRequestResultCleanupSystem`, `BehaviorProgramRuntimeAdvanceSystem`, or `BehaviorResultResolveSystem`
- **AND** Commit still precedes request-result lifecycle
- **AND** result resolve still precedes runtime advancement in the next authorized VM phase

### Requirement: Behavior Result Retirement
Behavior request lifecycle and runtime kernel SHALL ensure ready results that can no longer resume a runtime are explicitly closed or otherwise made eligible for cleanup. Close-marking and orphan retirement SHALL share a single decision function with result resolve so that runtime-state classification is expressed exactly once.

#### Scenario: Stale result is retired
- **GIVEN** a ready `BehaviorResult` targets a runtime that is already `Finished`, `Failed`, or `Interrupted`
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** runtime kernel or lifecycle handling processes the result
- **THEN** the runtime remains terminal
- **AND** the result is marked closed or otherwise made eligible for cleanup

#### Scenario: Orphan result is retired
- **GIVEN** a ready `BehaviorResult` has no existing runtime or no matching waiting request
- **AND** `TickPipelineEvent` contains `BehaviorVm` or `Cleanup`
- **WHEN** result lifecycle or retirement handling runs
- **THEN** the result is marked closed or removed through the approved cleanup path
- **AND** no runtime is resumed

#### Scenario: Cleanup removes retired result
- **GIVEN** a `BehaviorResult` has been consumed or closed
- **AND** `TickPipelineEvent` contains `Cleanup`
- **WHEN** request/result retirement runs
- **THEN** the result entity can be removed

#### Scenario: Retirement consults shared decision function
- **WHEN** result retirement evaluates an unresolved ready result
- **THEN** it determines whether to skip, mark closed, or treat as a diagnostic case using the shared runtime-state decision function
- **AND** it does not duplicate the runtime, wait, or request-match classification logic

### Requirement: Behavior Request Lifecycle Conflict Handling
Behavior request lifecycle SHALL treat duplicate final results for the same RequestId as either idempotent or conflicting, and SHALL NOT silently hide conflicting outcomes.

#### Scenario: Idempotent duplicate is accepted
- **GIVEN** a terminal `BehaviorRequest` would emit final outcome X
- **AND** an existing `BehaviorResult` for the same RequestId already represents outcome X
- **WHEN** request lifecycle runs
- **THEN** it may mark the request final outcome as emitted
- **AND** it does not create a duplicate result

#### Scenario: Conflicting duplicate is explicit
- **GIVEN** a terminal `BehaviorRequest` would emit final outcome X
- **AND** an existing `BehaviorResult` for the same RequestId represents a different outcome Y
- **WHEN** request lifecycle runs
- **THEN** it marks an explicit lifecycle conflict or equivalent observable error state
- **AND** it does not silently treat the terminal request as successfully emitted
- **AND** it does not recover the runtime from the conflicting result

### Requirement: Behavior Request Terminal Detail
Behavior request lifecycle SHALL preserve layer-level terminal reason and concrete failure detail when converting terminal requests to final results.

#### Scenario: Resolver failure detail is preserved
- **GIVEN** resolver marks a request terminal because of a concrete resolve status such as `MissingTarget`, `MissingScopeBody`, or `NoCandidate`
- **WHEN** request lifecycle emits the final `BehaviorResult`
- **THEN** the result identifies the failure as resolver-originated
- **AND** the concrete resolve status remains visible in the result reason, detail, or equivalent lifecycle diagnostic data

#### Scenario: Lifecycle still owns final result emission
- **GIVEN** resolver marks a request terminal
- **WHEN** resolver output is written
- **THEN** resolver does not directly create `BehaviorResult`
- **AND** final result creation remains owned by request lifecycle

### Requirement: Behavior Request Component Ownership
Behavior request and result lifecycle components SHALL be organized as Service Behavior request contracts rather than Runtime internals or Resolver-owned components.

#### Scenario: Request envelope lives outside Runtime internals
- **GIVEN** `BehaviorRequest`, `BehaviorRequestId`, and `BehaviorRequestTypeId` are used by runtime, resolver, lifecycle, and future claim or arbitration stages
- **WHEN** component files are organized
- **THEN** those request envelope components live under a Request-oriented component path
- **AND** they are not treated as private runtime execution state

#### Scenario: Request contracts do not live under Resolver
- **GIVEN** resolver reads `BehaviorRequest` but does not own the behavior request contract
- **WHEN** component files are organized
- **THEN** resolver directories contain resolver declarations, resolver candidates, and resolver output components only
- **AND** `BehaviorRequest` and `BehaviorResult` are not placed in the Resolver private component directory

#### Scenario: Result and lifecycle components stay with request lifecycle until they need a separate boundary
- **GIVEN** `BehaviorResult` is the return path for a behavior request
- **AND** terminal, consumed, closed, or conflict lifecycle components describe request/result lifecycle state
- **WHEN** component files are organized in this change
- **THEN** result and lifecycle components may live under the Request component path
- **AND** a separate Result directory is not required until result semantics outgrow the request lifecycle boundary

### Requirement: Behavior Result Runtime Policy Single Source
Behavior request lifecycle SHALL provide a single shared decision function that classifies, for a given `BehaviorResult` and current simulation tick, whether the result is too early to act on, can be delivered to a waiting runtime, or must be closed with a specific `BehaviorResultCloseReason`. Both result resolve and result retirement SHALL consult this shared decision function and SHALL NOT maintain a parallel runtime-state classification of their own.

#### Scenario: Decision function classifies all runtime states
- **GIVEN** a `BehaviorResult` and a simulation tick
- **WHEN** the shared decision function inspects the runtime referenced by `RequestId.RuntimeId`
- **THEN** it returns `TooEarly` when `result.ReadyTick` is greater than the current tick
- **AND** it returns `Close(RuntimeMissing)` when no runtime exists for the runtime id
- **AND** it returns `Close(RuntimeTerminal)` when the runtime is `Finished`, `Failed`, or `Interrupted`
- **AND** it returns `Close(RuntimeNotWaiting)` when the runtime is not `WaitingForRequest` or has no `BehaviorWaitRequest`
- **AND** it returns `Close(RequestMismatch)` when the runtime is `WaitingForRequest` but its wait `RequestId` does not match the result `RequestId`
- **AND** it returns `Deliver` together with the matched runtime entity and wait data otherwise

#### Scenario: Decision function does not mutate state
- **WHEN** the shared decision function runs
- **THEN** it does not write any component, buffer, or tag
- **AND** it does not change runtime state, wait state, or result lifecycle markers
- **AND** it does not destroy any entity

#### Scenario: Resolve and retirement reuse the same decision
- **WHEN** behavior result resolve runs in the `BehaviorVm` phase
- **THEN** it classifies each ready `BehaviorResult` exclusively through the shared decision function
- **AND** it does not embed an independent copy of the runtime-state classification

- **WHEN** behavior result retirement runs in the `Cleanup` phase
- **THEN** it classifies each unresolved `BehaviorResult` exclusively through the shared decision function
- **AND** it does not embed an independent copy of the runtime-state classification

### Requirement: Behavior Request Result Retirement System Naming
Behavior request lifecycle SHALL expose result close-marking and consumed/closed entity destruction as a single retirement system whose name reflects both responsibilities, and SHALL NOT keep a "cleanup" name that hides the close-marking responsibility.

#### Scenario: Retirement system name covers both responsibilities
- **WHEN** the system that retires orphan results and destroys consumed/closed request and result entities is referenced in code, tests, or docs
- **THEN** it is named `BehaviorRequestResultRetirementSystem`
- **AND** the prior name `BehaviorRequestResultCleanupSystem` is no longer used

#### Scenario: Retirement still runs only in cleanup phase
- **GIVEN** `TickPipelineEvent.Flags` contains `Cleanup`
- **WHEN** behavior request result retirement runs
- **THEN** it processes orphan result close marking and consumed/closed destruction together
- **AND** it does not write any authoritative world facts
- **AND** it does not create any `BehaviorResult` entity


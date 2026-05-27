## ADDED Requirements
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

## MODIFIED Requirements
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

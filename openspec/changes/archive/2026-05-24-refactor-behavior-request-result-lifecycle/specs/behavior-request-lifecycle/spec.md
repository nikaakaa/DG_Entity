## ADDED Requirements

### Requirement: Behavior Request Lifecycle Runs After Runtime Request Emission
Behavior request lifecycle SHALL run in the service phase after runtime advancement and approved request downstream processing, so current tick requests can be finalized without allowing same-tick result recursion.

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

### Requirement: Behavior Result Retirement
Behavior request lifecycle and runtime kernel SHALL ensure ready results that can no longer resume a runtime are explicitly closed or otherwise made eligible for cleanup.

#### Scenario: Stale result is retired
- **GIVEN** a ready `BehaviorResult` targets a runtime that is already `Finished`, `Failed`, or `Interrupted`
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** runtime kernel or lifecycle handling processes the result
- **THEN** the runtime remains terminal
- **AND** the result is marked closed or otherwise made eligible for cleanup

#### Scenario: Orphan result is retired
- **GIVEN** a ready `BehaviorResult` has no existing runtime or no matching waiting request
- **AND** `TickPipelineEvent` contains `BehaviorVm` or `Cleanup`
- **WHEN** result lifecycle or cleanup handling runs
- **THEN** the result is marked closed or removed through the approved cleanup path
- **AND** no runtime is resumed

#### Scenario: Cleanup removes retired result
- **GIVEN** a `BehaviorResult` has been consumed or closed
- **AND** `TickPipelineEvent` contains `Cleanup`
- **WHEN** request/result cleanup runs
- **THEN** the result entity can be removed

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

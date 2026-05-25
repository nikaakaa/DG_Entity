## ADDED Requirements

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

## MODIFIED Requirements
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

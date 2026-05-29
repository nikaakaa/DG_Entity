## MODIFIED Requirements
### Requirement: Behavior Request Terminal Detail
Behavior request lifecycle SHALL preserve layer-level terminal reason and concrete failure detail when converting terminal requests to final results. Lifecycle components SHALL carry numeric `BehaviorResultReasonId` values without requiring Pipeline common code to know every module-owned reason name.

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

#### Scenario: Module-owned reason passes through lifecycle
- **GIVEN** a module marks a request terminal with a module-owned `BehaviorResultReasonId`
- **WHEN** request lifecycle emits the final `BehaviorResult`
- **THEN** the emitted result preserves the same numeric reason id
- **AND** lifecycle does not require a shared `BehaviorResultReasons` constant for that module-owned reason
- **AND** lifecycle does not create a second result path for module-owned reasons

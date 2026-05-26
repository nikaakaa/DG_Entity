## MODIFIED Requirements
### Requirement: Behavior Consequence Plan Boundary
Behavior Consequence Plan SHALL be a Service / Behavior stage before commit that turns valid current-tick behavior requests into non-authoritative consequence plans. A concrete consequence rule MAY require explicit claim success when that behavior declares claim resources, but accepted claim intent SHALL NOT be the universal precondition for every consequence plan.

#### Scenario: Valid request can enter consequence planning without claim work
- **GIVEN** a `BehaviorRequest` has passed request gate
- **AND** resolver output required by the concrete consequence rule is available
- **AND** the request has no explicit claim requirement
- **WHEN** consequence resolve systems update
- **THEN** the concrete rule may create a consequence plan for that request

#### Scenario: Rejected claim does not enter consequence planning
- **GIVEN** a `BehaviorRequest` has been marked terminal by claim arbitration
- **WHEN** consequence resolve systems update
- **THEN** no consequence plan is created for that request

#### Scenario: Consequence planning does not write authority facts
- **GIVEN** a valid current-tick request is processed by consequence resolve
- **WHEN** consequence resolve systems produce a plan
- **THEN** the systems do not write `GridPosition`
- **AND** the systems do not write `TreeChild`
- **AND** the systems do not write `GraphEdge`
- **AND** the systems do not write `BodyMember`
- **AND** the systems do not write `PendingDestroy`

#### Scenario: Consequence planning may mark terminal failure
- **GIVEN** a request cannot be resolved into a valid plan
- **WHEN** consequence resolve systems update
- **THEN** the original request may receive `BehaviorRequestTerminal`
- **AND** final `BehaviorResult` creation remains the responsibility of request-result lifecycle

### Requirement: Rigid Body Grid Displacement Validation Rule
Behavior Consequence Plan v0 SHALL include a narrow Move / Push rigid body grid displacement rule only to validate the general plan layer. The rule SHALL require explicit `BehaviorGridDisplacementInput` on the request and SHALL NOT derive movement direction from legacy `BehaviorRequest.Payload`. The rule SHALL NOT require default `MotionSlot` or `CurrentGridCell` claim winners.

#### Scenario: Rigid body displacement creates one effect per member
- **GIVEN** a current-tick request resolved a `Body<RigidBodyScopeTag>`
- **AND** all resolved members have `GridPosition`
- **AND** the request has `BehaviorGridDisplacementInput` with a non-zero direction
- **WHEN** the rigid body grid displacement rule runs
- **THEN** it creates one consequence plan
- **AND** it creates one grid displacement effect for each resolved member

#### Scenario: Missing explicit direction fails planning
- **GIVEN** a current-tick request resolved a `Body<RigidBodyScopeTag>`
- **AND** the request has no `BehaviorGridDisplacementInput`
- **AND** the request has a legacy `BehaviorRequest.Payload` value
- **WHEN** the rigid body grid displacement rule runs
- **THEN** no consequence plan is created
- **AND** the request receives `BehaviorRequestTerminal` with detail `MissingDirection`

#### Scenario: Default motion claim is not required
- **GIVEN** a current-tick Move or Push request has resolved rigid body output
- **AND** the request has no `BehaviorAcceptedClaimIntent` for `MotionSlot`
- **WHEN** the rigid body grid displacement rule runs
- **THEN** absence of that default motion claim does not by itself prevent plan generation

#### Scenario: Own old cells do not block rigid displacement
- **GIVEN** a rigid body displacement target cell is currently occupied by another member of the same resolved body
- **WHEN** the rigid body grid displacement rule checks blockers
- **THEN** that old cell occupancy does not block the plan

#### Scenario: External blocker blocks rigid displacement
- **GIVEN** a rigid body displacement target cell contains an available external blocker
- **WHEN** the rigid body grid displacement rule checks blockers
- **THEN** no displacement plan is accepted for commit
- **AND** the request receives `BehaviorRequestTerminal` with blocked result kind

#### Scenario: Validation rule does not include advanced movement
- **WHEN** rigid body grid displacement v0 is implemented
- **THEN** it does not implement same-tick force aggregation
- **AND** it does not implement rebound
- **AND** it does not implement rope constraints
- **AND** it does not implement rotate


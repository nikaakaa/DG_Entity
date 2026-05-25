## MODIFIED Requirements

### Requirement: Rigid Body Grid Displacement Validation Rule
Behavior Consequence Plan v0 SHALL include a narrow rigid body grid displacement rule only to validate the general plan layer. The rule SHALL require explicit `BehaviorGridDisplacementInput` on the request and SHALL NOT derive movement direction from legacy `BehaviorRequest.Payload`.

#### Scenario: Rigid body displacement creates one effect per member
- **GIVEN** an accepted request resolved a `Body<RigidBodyScopeTag>`
- **AND** all resolved members have `GridPosition`
- **AND** the request has `BehaviorGridDisplacementInput` with a non-zero direction
- **WHEN** the rigid body grid displacement rule runs
- **THEN** it creates one consequence plan
- **AND** it creates one grid displacement effect for each resolved member

#### Scenario: Missing explicit direction fails planning
- **GIVEN** an accepted request resolved a `Body<RigidBodyScopeTag>`
- **AND** the request has no `BehaviorGridDisplacementInput`
- **AND** the request has a legacy `BehaviorRequest.Payload` value
- **WHEN** the rigid body grid displacement rule runs
- **THEN** no consequence plan is created
- **AND** the request receives `BehaviorRequestTerminal` with detail `MissingDirection`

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
- **THEN** it does not implement push
- **AND** it does not implement rebound
- **AND** it does not implement rope constraints
- **AND** it does not implement rotate

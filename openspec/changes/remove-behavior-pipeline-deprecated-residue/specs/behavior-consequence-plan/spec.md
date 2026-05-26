## MODIFIED Requirements
### Requirement: Rigid Body Grid Displacement Validation Rule
Behavior Consequence Plan v0 SHALL include a narrow rigid body grid displacement output path only to validate the general plan layer. Movement-capable Move / Push requests SHALL produce Movement contributions first; Movement Core solve SHALL produce abstract movement outcomes; only `CanMove` outcomes SHALL become final grid displacement plans. The output path SHALL require explicit typed direction input and SHALL NOT derive movement direction from the request envelope or any legacy untyped integer payload. The output path SHALL NOT require default `MotionSlot` or `CurrentGridCell` claim winners.

#### Scenario: Rigid body displacement creates one effect per member
- **GIVEN** Movement Core has produced a `CanMove` outcome for a `Body<RigidBodyScopeTag>`
- **AND** all resolved members have `GridPosition`
- **AND** the reduction has a supported non-zero cardinal direction
- **WHEN** Movement plan build runs
- **THEN** it creates one consequence plan
- **AND** it creates one grid displacement effect for each resolved member

#### Scenario: Missing typed direction fails planning
- **GIVEN** a current-tick request resolved a `Body<RigidBodyScopeTag>`
- **AND** the request has no `BehaviorGridDisplacementInput` or approved typed movement input
- **WHEN** movement contribution production runs
- **THEN** no movement contribution or consequence plan is created
- **AND** the request receives `BehaviorRequestTerminal` with detail `MissingDirection` or equivalent explicit detail

#### Scenario: Request envelope cannot provide direction
- **GIVEN** a current-tick request resolved a `Body<RigidBodyScopeTag>`
- **WHEN** movement contribution production needs a direction
- **THEN** it reads only approved typed movement input components
- **AND** it does not read `BehaviorRequest.Payload`, `BehaviorStep.Payload`, `Param0`, or any equivalent legacy integer request field

#### Scenario: Default motion claim is not required
- **GIVEN** a current-tick Move or Push request has resolved rigid body output
- **AND** the request has no `BehaviorAcceptedClaimIntent` for `MotionSlot`
- **WHEN** movement contribution production and Movement Contribution Reducer run
- **THEN** absence of that default motion claim does not by itself prevent movement contribution or reduction generation

#### Scenario: Own old cells do not block rigid displacement
- **GIVEN** a Movement reduction target cell is currently occupied by another member of the same resolved body
- **WHEN** Movement Core solve checks blockers
- **THEN** that old cell occupancy does not block the plan

#### Scenario: External blocker blocks rigid displacement
- **GIVEN** a Movement reduction target cell contains an available external non-pushable blocker
- **WHEN** Movement Core solve checks blockers
- **THEN** no displacement plan is accepted for commit
- **AND** affected source requests receive `BehaviorRequestTerminal` with blocked result kind

#### Scenario: Validation rule does not include advanced movement
- **WHEN** Movement Contribution Reducer v0 is implemented
- **THEN** it does not implement AtomicPushChain
- **AND** it does not implement rebound
- **AND** it does not implement rope constraints
- **AND** it does not implement rotate
- **AND** it does not implement GameplayEffect, Attribute, Tag, or ActiveEffect systems

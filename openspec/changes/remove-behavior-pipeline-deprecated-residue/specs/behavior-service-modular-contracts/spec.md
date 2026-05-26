## MODIFIED Requirements
### Requirement: Runtime Depends Only On BehaviorRequest Envelope
Behavior Runtime SHALL create and wait on `BehaviorRequest` envelopes without depending on concrete resolver strategies, claim mappers, arbitration implementations, rule resolve systems, or legacy untyped request payload fields.

#### Scenario: Runtime emits request envelope
- **WHEN** a running behavior runtime yields a request step
- **THEN** it creates a `BehaviorRequest` carrying `RequestId`, `Runtime`, `Owner`, `Anchor`, `Actor`, `Target`, `RequestTypeId`, `Priority`, and tick metadata
- **AND** it records `BehaviorWaitRequest` for that `RequestId`
- **AND** it does not copy or expose a legacy `Payload` integer on the request envelope

#### Scenario: Request declaration handles concrete behavior setup
- **GIVEN** a behavior request has a `RequestTypeId`
- **WHEN** request declaration systems process the request
- **THEN** resolver strategy, scope / group / cache, edge filter, claim mapping, priority, policy data, and typed request input components may be added by declaration modules
- **AND** Runtime does not need to know those concrete declarations

#### Scenario: Priority is explicit
- **WHEN** claim mapping or arbitration needs request priority
- **THEN** it reads an explicit `Priority` or `RequestPriority` contract
- **AND** it does not interpret any untyped payload or behavior parameter as priority

#### Scenario: Request envelope has no legacy payload
- **WHEN** request declaration systems process a `BehaviorRequest`
- **THEN** `BehaviorRequestDeclaration` records only declaration identity data such as `RequestTypeId` and `SourceId`
- **AND** no `Payload`, `Param0`, or equivalent legacy integer parameter field is exposed through the request envelope or declaration contract
- **AND** behavior-specific data is expressed by typed components such as `BehaviorGridDisplacementInput` or `BehaviorPushRequestInput`

#### Scenario: Test-only request type does not modify runtime
- **WHEN** a test-only request type is added for contract verification
- **THEN** it can be declared and processed without changing Runtime core systems

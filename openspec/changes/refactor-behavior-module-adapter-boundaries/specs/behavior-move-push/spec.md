## MODIFIED Requirements

### Requirement: MovePush Request Declaration Boundary
Move / Push request type identity, typed push request input, downstream push dedupe metadata, causality metadata, and request declaration systems SHALL be implemented as MovePush-specific request modules, not as Behavior Request Core contracts. MovePush declaration MAY use shared non-authoritative resolver contract writers for common resolver marker setup, but concrete MovePush request ids and typed movement input SHALL remain in the MovePush module.

#### Scenario: MovePush request contracts are concrete
- **WHEN** MovePush request type ids or push propagation input components are implemented
- **THEN** they live under `Service/Behavior/Modules/Movement/MovePush/Request` or an approved MovePush module request folder
- **AND** `Service/Behavior/Pipeline/Request/Core` remains limited to generic request envelope and request-stage filter contracts

#### Scenario: MovePush declaration remains request-stage only
- **WHEN** Move / Push declaration systems process an eligible request
- **THEN** they may add `BehaviorRequestDeclaration`, typed movement input, resolver declarations, and request policy data
- **AND** they do not create Movement contributions
- **AND** they do not create final consequence plans
- **AND** they do not create downstream push requests
- **AND** they do not write authoritative world facts

#### Scenario: MovePush declaration uses shared resolver contract writer
- **WHEN** Move / Push declaration needs target-scoped rigid body resolution
- **THEN** it may call a shared resolver contract writer to add `BehaviorResolveWithTargetScopedBody` and `BehaviorResolveScope<RigidBodyScopeTag>`
- **AND** that writer does not know whether the request is Move, Push, Rotate, Rope, or another concrete request type

#### Scenario: MovePush remains replaceable by another module
- **WHEN** a future Rotate or Rope module needs the same target-scoped body resolver contract
- **THEN** it can use the same resolver contract writer without modifying MovePush declaration systems
- **AND** MovePush does not become the template owner for unrelated modules

## ADDED Requirements

### Requirement: Resolver Consumes BehaviorRequest
Behavior Propagation Resolver SHALL consume `BehaviorRequest` as its only request input and SHALL NOT require a separate propagation resolve request entity.

#### Scenario: BehaviorRequest is the resolver input
- **GIVEN** a `BehaviorRequest` has Actor, Target, RequestId, RequestTypeId, resolver strategy marker, and resolver scope marker
- **AND** the request is eligible for the current simulation tick
- **WHEN** the propagation resolver runs
- **THEN** it resolves that request directly
- **AND** it does not require `BehaviorPropagationResolveRequest`

#### Scenario: Separate resolve request is not consumed
- **GIVEN** an entity only carries a legacy propagation resolve request shape
- **WHEN** the propagation resolver runs
- **THEN** that entity is not treated as a supported resolver input
- **AND** behavior request processing still depends on `BehaviorRequest`

### Requirement: BehaviorRequest Envelope Fields
`BehaviorRequest` SHALL carry the cross-layer envelope fields needed to correlate runtime, actor, target, request type, and tick boundary without becoming an authority fact.

#### Scenario: Request carries actor and target
- **WHEN** a behavior runtime creates a behavior request
- **THEN** the request records the acting entity as Actor
- **AND** it records the intended target entity as Target, or `Entity.Null` when the request has no target
- **AND** Actor and Target do not replace Domain Body, Tree, or Graph facts

#### Scenario: Request type uses stable id
- **WHEN** a behavior request expresses a concrete gameplay request type
- **THEN** it uses a stable request type id
- **AND** it does not require adding a new C# enum member for every gameplay request type

### Requirement: Resolver Strategy Is ECS Marker Based
Behavior Propagation Resolver SHALL select resolver strategy from ECS marker or data components on the `BehaviorRequest` entity instead of a resolver strategy enum.

#### Scenario: Target scoped body marker selects strategy
- **GIVEN** a behavior request has the target-scoped-body resolver marker
- **WHEN** the resolver runs
- **THEN** it resolves the request through the selected scoped Body view
- **AND** it does not traverse Graph incident edges for that strategy

#### Scenario: Incident edge marker selects strategy
- **GIVEN** a behavior request has the incident-edge-scoped-body resolver marker
- **WHEN** the resolver runs
- **THEN** it reads Graph incident edges from the selected origin body members
- **AND** it filters those edges by the request's selected edge filter marker

#### Scenario: Missing strategy fails deterministically
- **GIVEN** a behavior request has no supported resolver strategy marker
- **WHEN** the resolver runs
- **THEN** it records a deterministic failed resolve status on the request
- **AND** it does not fall back to a default propagation strategy

#### Scenario: Ambiguous strategy fails deterministically
- **GIVEN** a behavior request has multiple mutually exclusive resolver strategy markers
- **WHEN** the resolver runs
- **THEN** it records a deterministic failed resolve status on the request
- **AND** it does not choose one by ECS query order

### Requirement: Resolver Scope Uses Domain Scope Tags
Behavior Propagation Resolver SHALL select Body scope using already-approved Domain scope tags or generic scope markers and SHALL NOT introduce a parallel scope enum.

#### Scenario: Rigid body scope resolves through Domain scope
- **GIVEN** a behavior request selects `RigidBodyScopeTag` through an approved scope marker
- **WHEN** resolver searches for a scoped body
- **THEN** it reads `BodyTag<RigidBodyScopeTag>` and `BodyMember`
- **AND** it does not read a behavior-specific scope enum

#### Scenario: Unknown scope fails deterministically
- **GIVEN** a behavior request does not declare an approved resolver scope
- **WHEN** the resolver runs
- **THEN** it records a deterministic failed resolve status on the request
- **AND** it does not infer a scope from request type or edge filter

### Requirement: Scope And Edge Filter Are Separate
Behavior Propagation Resolver SHALL keep Body scope selection separate from Graph edge filtering.

#### Scenario: Scope does not imply edge filter
- **GIVEN** a behavior request selects `RigidBodyScopeTag`
- **AND** Graph edges with multiple edge semantic tags exist
- **WHEN** incident edge resolution runs
- **THEN** only edges matching the request's explicit edge filter marker are considered

#### Scenario: Edge filter does not imply scope
- **GIVEN** a behavior request selects `HardEdgeTag` as edge filter
- **AND** the request does not select a Body scope
- **WHEN** the resolver runs
- **THEN** it records a missing-scope failure

### Requirement: Target Scoped Body Resolution
Behavior Propagation Resolver SHALL support resolving a request target entity to the scoped Body that currently contains it.

#### Scenario: Target resolves to scoped body
- **GIVEN** target entity T is a member of Body B
- **AND** B has `BodyTag<RigidBodyScopeTag>`
- **AND** a behavior request selects target-scoped-body strategy and `RigidBodyScopeTag`
- **WHEN** the resolver runs
- **THEN** it records B as a resolved body candidate on the request
- **AND** it records B's `BodyMember` entries as resolved members on the request

#### Scenario: Target missing selected scope fails
- **GIVEN** target entity T is not represented by any Body with the selected scope
- **AND** a behavior request selects target-scoped-body strategy
- **WHEN** the resolver runs
- **THEN** it records a failed resolve status on the request
- **AND** it does not create a final `BehaviorResult`

### Requirement: Incident Edge Scoped Body Resolution
Behavior Propagation Resolver SHALL support resolving one-hop scoped body candidates through selected Graph incident edges.

#### Scenario: One-hop incident edge resolves neighbor body
- **GIVEN** origin body O contains member A
- **AND** Graph edge E connects A to B
- **AND** E has the selected edge filter
- **AND** B belongs to scoped body N under the selected scope
- **AND** a behavior request selects incident-edge-scoped-body strategy
- **WHEN** the resolver runs
- **THEN** it records N as a resolved body candidate on the request
- **AND** it records E as a resolved edge candidate on the request

#### Scenario: First version does not traverse beyond one hop
- **GIVEN** A connects to B through selected edge E1
- **AND** B connects to C through selected edge E2
- **AND** a behavior request selects incident-edge-scoped-body strategy
- **WHEN** the resolver runs
- **THEN** candidates reachable only through E2 are not required to be output by this change

### Requirement: Resolver Output Stays On Request
Behavior Propagation Resolver SHALL append resolve status and candidate buffers to the original `BehaviorRequest` entity.

#### Scenario: Successful resolution appends candidates
- **GIVEN** a behavior request can be resolved successfully
- **WHEN** the resolver runs
- **THEN** the same request entity receives a successful resolve result
- **AND** the same request entity receives resolved body, member, or edge candidate buffers
- **AND** no separate resolver output entity is required

#### Scenario: Failed resolution marks request terminal
- **GIVEN** a behavior request cannot be resolved
- **WHEN** the resolver runs
- **THEN** the same request entity receives a failed resolve result
- **AND** the request is marked terminal for later result emission
- **AND** the resolver does not create `BehaviorResult`

### Requirement: Resolver Layer Boundary
Behavior Propagation Resolver SHALL resolve behavior requests into candidates without writing authoritative world facts.

#### Scenario: Resolver reads Relation public facts only
- **WHEN** a propagation resolver processes a behavior request
- **THEN** it may read Tree public facts, Graph public facts, Graph incident index, edge semantic tags, scoped Body tags, and `BodyMember`
- **AND** it does not write `TreeChild`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write `PendingDestroy` or `DestroyRequest`

#### Scenario: Resolver does not perform motion or commit
- **WHEN** a behavior request needs movement or push consequences
- **THEN** the resolver outputs candidates for later Claim / Arbitration / Motion Resolve
- **AND** it does not write `GridPosition`
- **AND** it does not decide final movement success

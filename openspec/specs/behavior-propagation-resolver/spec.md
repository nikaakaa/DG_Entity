# behavior-propagation-resolver Specification

## Purpose
TBD - created by archiving change add-behavior-propagation-resolver. Update Purpose after archive.
## Requirements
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

### Requirement: Resolver Strategies Are Split Into Extensible Systems
Behavior Propagation Resolver SHALL keep concrete resolver strategy logic in independent strategy systems or equivalent concrete strategy units, rather than accumulating all strategy branches inside one central resolver class.

#### Scenario: Existing target scoped strategy remains behaviorally equivalent
- **GIVEN** a `BehaviorRequest` selects target-scoped-body strategy and an approved Body scope
- **WHEN** the target scoped body resolver strategy system runs
- **THEN** it records the same resolved body and member candidates as the previous central resolver implementation
- **AND** it does not require adding strategy-specific branches to a central resolver class

#### Scenario: Existing incident edge strategy remains behaviorally equivalent
- **GIVEN** a `BehaviorRequest` selects incident-edge-scoped-body strategy, an approved Body scope, and an approved edge filter
- **WHEN** the incident edge scoped body resolver strategy system runs
- **THEN** it records the same one-hop body, member, and edge candidates as the previous central resolver implementation
- **AND** it does not require adding strategy-specific branches to a central resolver class

#### Scenario: New strategy extends by adding a strategy system
- **GIVEN** a future resolver strategy is approved by OpenSpec
- **WHEN** that strategy is implemented
- **THEN** it is added as a new strategy system or equivalent concrete strategy unit
- **AND** existing strategy systems are not modified to host unrelated strategy branches

### Requirement: Resolver Declaration Validation Is Deterministic
Behavior Propagation Resolver SHALL validate strategy and scope declarations before concrete strategy execution can silently choose an arbitrary branch.

#### Scenario: Missing strategy fails before concrete strategy execution
- **GIVEN** a `BehaviorRequest` has no supported resolver strategy marker
- **WHEN** resolver declaration validation runs
- **THEN** it records a deterministic failed resolve status on the request
- **AND** no concrete strategy system resolves that request

#### Scenario: Ambiguous strategy fails before concrete strategy execution
- **GIVEN** a `BehaviorRequest` has multiple mutually exclusive resolver strategy markers
- **WHEN** resolver declaration validation runs
- **THEN** it records a deterministic failed resolve status on the request
- **AND** no concrete strategy system chooses one by system order

#### Scenario: Missing scope fails before concrete strategy execution
- **GIVEN** a `BehaviorRequest` has a supported resolver strategy marker but no approved resolver scope marker
- **WHEN** resolver declaration validation runs
- **THEN** it records a deterministic failed resolve status on the request
- **AND** no concrete strategy system infers a scope from request type, strategy, or edge filter

#### Scenario: Ambiguous scope fails before concrete strategy execution
- **GIVEN** a `BehaviorRequest` has multiple mutually exclusive resolver scope markers
- **WHEN** resolver declaration validation runs
- **THEN** it records a deterministic failed resolve status on the request
- **AND** no concrete strategy system chooses one by hard-coded scope order

### Requirement: Resolver Output Is Shared And Bounded
Behavior Propagation Resolver SHALL use a shared output path for resolver status and candidate buffers, and that output path SHALL remain limited to resolver-owned components on the original request entity.

#### Scenario: Strategy systems share resolver output
- **GIVEN** any concrete resolver strategy successfully resolves candidates
- **WHEN** it writes resolver output
- **THEN** it uses the shared output path to add `BehaviorResolveResult`, `BehaviorResolvedBody`, `BehaviorResolvedMember`, or `BehaviorResolvedEdge`
- **AND** the output is attached to the original `BehaviorRequest` entity

#### Scenario: Shared output does not write authoritative facts
- **WHEN** shared resolver output writes status or candidates
- **THEN** it does not write `TreeChild`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write `GridPosition`
- **AND** it does not write `PendingDestroy` or `DestroyRequest`
- **AND** it does not create `BehaviorResult`

### Requirement: Concrete Scope And Edge Support Remains Explicit
Behavior Propagation Resolver SHALL keep approved scope and edge filter support explicit through concrete systems and generic component registration, without introducing an unapproved dynamic registry.

#### Scenario: Approved concrete scope is handled explicitly
- **GIVEN** a `BehaviorRequest` selects an approved scope marker such as `BehaviorResolveScope<RigidBodyScopeTag>`
- **WHEN** the matching concrete strategy system runs
- **THEN** it reads the corresponding `BodyTag<TScope>` and `BodyMember` facts
- **AND** it does not rely on a behavior-specific scope enum

#### Scenario: Approved concrete edge filter is handled explicitly
- **GIVEN** a `BehaviorRequest` selects an approved edge filter marker such as `BehaviorResolveEdgeFilter<HardEdgeTag>`
- **WHEN** the matching incident edge concrete strategy system runs
- **THEN** it accepts only `GraphEdge` entities with the corresponding edge tag
- **AND** it does not rely on an edge enum or dynamic reflection registry

### Requirement: Resolver Contract Writer
Behavior Resolver SHALL provide optional reusable non-authoritative contract writer helpers for common resolver declaration patterns. These helpers SHALL only add resolver marker / scope / edge filter declaration components and SHALL NOT perform resolution, terminal failure, plan creation, authority writes, or concrete business branching.

#### Scenario: Target scoped body contract helper writes markers only
- **WHEN** a module requests target-scoped body resolution for an approved scope
- **THEN** the helper may add `BehaviorResolveWithTargetScopedBody`
- **AND** it may add `BehaviorResolveScope<TScope>`
- **AND** it does not add `BehaviorResolveResult`
- **AND** it does not add `BehaviorResolvedBody`, `BehaviorResolvedMember`, or `BehaviorResolvedEdge`

#### Scenario: Contract helper is business agnostic
- **WHEN** MovePush, future Rotate, or future Rope modules use the helper
- **THEN** the helper does not inspect `BehaviorRequestTypeId`
- **AND** it does not reference concrete request type catalogs
- **AND** it does not read typed business input components

#### Scenario: Contract helper does not bypass resolver validation
- **WHEN** a helper writes resolver declaration markers
- **THEN** resolver declaration count / validation systems still validate strategy, scope, and edge filter counts
- **AND** concrete resolver strategy systems still own resolver output

#### Scenario: Contract helper does not write authority facts
- **WHEN** a helper is executed by a request declaration module
- **THEN** it does not write `GridPosition`, `TreeChild`, `GraphEdge`, `BodyMember`, `BodySourceTag<TScope>`, `PendingDestroy`, `DestroyRequest`, `BehaviorResult`, or GE authority facts


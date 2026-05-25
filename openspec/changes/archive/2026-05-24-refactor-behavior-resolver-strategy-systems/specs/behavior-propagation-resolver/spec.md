## ADDED Requirements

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

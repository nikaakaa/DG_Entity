## ADDED Requirements

### Requirement: DOTS Modular Interface Boundary
Behavior Service SHALL express modular interfaces through ECS component contracts, system group stages, generic constraints, and closed generic systems rather than requiring runtime C# interface dispatch as the primary boundary.

#### Scenario: Module depends on component contract
- **WHEN** a Behavior Service module consumes upstream data
- **THEN** it reads the upstream output components defined for that stage
- **AND** it does not call the upstream concrete system implementation

#### Scenario: Extension uses concrete system
- **WHEN** a new behavior resolver strategy, scope / group declaration, or claim mapper is added
- **THEN** it is introduced through a concrete ECS system or closed generic system
- **AND** existing Runtime, Lifecycle, and Arbitration systems do not need to know its concrete type

#### Scenario: Helper does not become registry
- **WHEN** static or generic helpers are used to share module code
- **THEN** they do not store authoritative state
- **AND** they do not introduce a runtime registry, reflection scan, event bus, or parallel request entry

### Requirement: Behavior Service Stage Contract
Behavior Service SHALL expose explicit stage boundaries for request build / declaration, resolver declaration, resolver strategy, claim mapping, claim arbitration, result lifecycle, and cleanup.

#### Scenario: Stage order remains explicit
- **WHEN** Behavior Service systems are inspected
- **THEN** request build / declaration runs before resolver declaration
- **AND** resolver declaration runs before resolver strategy
- **AND** resolver strategy runs before claim mapping
- **AND** claim mapping runs before claim arbitration
- **AND** claim arbitration runs before result lifecycle
- **AND** cleanup does not recover behavior runtimes

#### Scenario: Behavior authorization is required
- **WHEN** a Behavior Service stage processes behavior work
- **THEN** it requires an authorized `TickPipelineEvent`
- **AND** it does not process gameplay requests outside the approved tick pipeline

#### Scenario: Current tick flag remains BehaviorVm
- **WHEN** this modular contract change is implemented
- **THEN** `TickPipelineFlags.BehaviorVm` remains the authorization flag for the whole Behavior Service stage
- **AND** the change does not rename the flag to `BehaviorService`
- **AND** documentation and tests describe the current broader stage meaning

### Requirement: Runtime Depends Only On BehaviorRequest Envelope
Behavior Runtime SHALL create and wait on `BehaviorRequest` envelopes without depending on concrete resolver strategies, claim mappers, arbitration implementations, or rule resolve systems.

#### Scenario: Runtime emits request envelope
- **WHEN** a running behavior runtime yields a request step
- **THEN** it creates a `BehaviorRequest` carrying `RequestId`, `Runtime`, `Owner`, `Anchor`, `Actor`, `Target`, `RequestTypeId`, and tick metadata
- **AND** it records `BehaviorWaitRequest` for that `RequestId`

#### Scenario: Request declaration handles concrete behavior setup
- **GIVEN** a behavior request has a `RequestTypeId`
- **WHEN** request declaration systems process the request
- **THEN** resolver strategy, scope / group / cache, edge filter, claim mapping, priority, and parameter declarations may be added by declaration modules
- **AND** Runtime does not need to know those concrete declarations

#### Scenario: Priority is explicit
- **WHEN** claim mapping or arbitration needs request priority
- **THEN** it reads an explicit `Priority` or `RequestPriority` contract
- **AND** it does not interpret legacy `Payload` as priority

#### Scenario: Test-only request type does not modify runtime
- **WHEN** a test-only request type is added for contract verification
- **THEN** it can be declared and processed without changing Runtime core systems

### Requirement: Resolver Strategy Extension Contract
Behavior Resolver SHALL allow new resolver strategies and scope / group / cache declarations without modifying Runtime, Claim Candidate, Claim Arbitration, or center validation logic.

#### Scenario: Center validation reads declaration counts
- **WHEN** resolver center validation runs
- **THEN** it validates strategy count, scope / group / cache declaration count, and edge filter count
- **AND** it does not hard-code concrete business types such as `RigidBodyScopeTag`, `HealthBodyScopeTag`, `HardEdgeTag`, or `HealthEdgeTag`

#### Scenario: New resolver strategy outputs standard components
- **WHEN** a new resolver strategy succeeds
- **THEN** it writes `BehaviorResolveResult(Succeeded)` on the original request entity
- **AND** it writes candidate data through `BehaviorResolvedBody`, `BehaviorResolvedMember`, `BehaviorResolvedEdge`, or approved future resolver output components
- **AND** it does not create `BehaviorResult`

#### Scenario: Resolver failure uses lifecycle path
- **WHEN** resolver declaration or strategy fails
- **THEN** it marks the original request with `BehaviorRequestTerminal`
- **AND** final result emission remains owned by request-result lifecycle

#### Scenario: Resolver rename is out of scope
- **WHEN** this modular contract change is implemented
- **THEN** existing `BehaviorPropagationResolver` type, file, and test names may remain
- **AND** the change focuses on declaration validation and strategy extension contracts instead of broad rename churn

### Requirement: Scope Group Cache Semantics
Behavior scope declarations SHALL represent selectable resolver context such as Body scope, precomputed group, derived cache, spatial index, or custom strategy context without turning derived views into authoritative facts.

#### Scenario: Precomputed group is read-only input
- **GIVEN** a request declares a precomputed group or cache
- **WHEN** resolver strategy reads it
- **THEN** the group or cache is treated as derived read-only input
- **AND** it is not treated as an authoritative world fact

#### Scenario: Strategy may resolve without precomputed group
- **GIVEN** a request uses a resolver strategy that computes candidates directly from public facts
- **WHEN** the strategy runs
- **THEN** it may resolve candidates without requiring a precomputed Body or group cache
- **AND** it still writes only standard resolver output components

### Requirement: Claim Mapping Contract
Behavior Claim Mapping SHALL translate resolver output and request declarations into claim candidates without choosing winners, creating final results, or writing authoritative facts.

#### Scenario: Claim mapper writes candidates only
- **WHEN** a claim mapper processes a resolved request
- **THEN** it may add `BehaviorClaimCandidate` entries to the request entity
- **AND** it does not add `BehaviorAcceptedClaimIntent`
- **AND** it does not add `BehaviorResult`
- **AND** it does not write Grid, Tree, Graph, Body, Destroy, or tag authority facts

#### Scenario: New claim mapper does not modify arbitration
- **WHEN** a new claim mapper emits valid `BehaviorClaimCandidate` entries
- **THEN** existing claim arbitration can evaluate those candidates through the claim candidate contract
- **AND** arbitration does not need to know which mapper created them

#### Scenario: Claim resources are configured by request semantics
- **GIVEN** a request type needs current cells, target cells, tag writes, attributes, or structure writes
- **WHEN** claim mapping runs
- **THEN** the request's declaration or configuration determines which resources are claimed
- **AND** resolver output alone does not force a single hard-coded resource set for every behavior

#### Scenario: Resource kind enum remains v0 contract
- **WHEN** this modular contract change is implemented
- **THEN** existing `BehaviorClaimResourceKind` values may remain the v0 claim resource representation
- **AND** migration to `ResourceTypeId` or configurable resource keys is left to a future resource lock model change

### Requirement: Claim Arbitration Contract
Behavior Claim Arbitration SHALL arbitrate only `BehaviorClaimCandidate` resource conflicts and SHALL NOT depend on resolver concrete output or write authoritative world facts.

#### Scenario: Arbitration consumes candidates
- **WHEN** claim arbitration processes a tick
- **THEN** it reads `BehaviorClaimCandidate` entries
- **AND** it selects winners by deterministic resource conflict rules
- **AND** it does not inspect which resolver strategy or claim mapper produced the candidate

#### Scenario: Winner receives accepted intent only
- **WHEN** a request wins all required exclusive claims
- **THEN** it receives `BehaviorAcceptedClaimIntent`
- **AND** it does not receive a successful `BehaviorResult` from arbitration
- **AND** no authoritative world facts are written

#### Scenario: Loser uses request-result lifecycle
- **WHEN** a request loses any required exclusive claim
- **THEN** it is marked with `BehaviorRequestTerminal(ArbitrationFailed)`
- **AND** final result emission remains owned by request-result lifecycle

### Requirement: Accepted Intent Lifecycle Boundary
Behavior accepted intent SHALL be a pending downstream input for future rule resolve or commit systems, not a final result or presentation fact.

#### Scenario: Accepted request remains pending downstream
- **GIVEN** a request has `BehaviorAcceptedClaimIntent`
- **WHEN** no downstream rule resolve or commit system has finalized it
- **THEN** the request is not cleaned up as a successful final result
- **AND** it is not presented as an authoritative behavior success

#### Scenario: Accepted intent does not write facts
- **WHEN** accepted intent is produced
- **THEN** it does not write `GridPosition`
- **AND** it does not write `TreeChild`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write `PendingDestroy`

### Requirement: Modular Contract Regression Tests
Behavior Service modularization SHALL include EditMode tests that prove new modules can be added without cross-layer modifications.

#### Scenario: Test resolver strategy extension
- **WHEN** a test-only resolver strategy and scope / group declaration are added
- **THEN** the test proves Runtime, Claim Mapping, and Claim Arbitration do not require changes to consume its standard resolver output

#### Scenario: Test claim mapper extension
- **WHEN** a test-only claim mapper emits a candidate
- **THEN** the test proves existing arbitration can select winners and losers from that candidate

#### Scenario: Test request type declaration extension
- **WHEN** a test-only request type is declared
- **THEN** the test proves request declaration can attach resolver and claim declarations without modifying Runtime core systems

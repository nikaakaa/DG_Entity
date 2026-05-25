# behavior-service-modular-contracts Specification

## Purpose
TBD - created by archiving change refactor-behavior-service-modular-contracts. Update Purpose after archive.
## Requirements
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
Behavior Service SHALL expose seven primary behavior stages: Runtime / Request, Resolver, Claim Arbitration, Consequence Resolve, Plan Arbitration, Commit, and Result Lifecycle. DOTS system groups may further split these stages into internal ordering stages, but those internal stages SHALL NOT become separate authority paths or separate behavior entry points.

#### Scenario: Primary stage order remains explicit
- **WHEN** Behavior Service systems are inspected
- **THEN** Runtime / Request runs before Resolver
- **AND** Resolver runs before Claim Arbitration
- **AND** Claim Arbitration runs before Consequence Resolve
- **AND** Consequence Resolve runs before Plan Arbitration
- **AND** Plan Arbitration runs before Commit
- **AND** Commit runs before Result Lifecycle

#### Scenario: Request declaration is internal to Runtime Request
- **WHEN** request build / declaration systems process a `BehaviorRequest`
- **THEN** they are treated as an internal Runtime / Request stage
- **AND** they may add resolver declarations, request parameters, policy data, or claim mapping declarations
- **AND** they do not resolve targets, create claim candidates, choose claim winners, produce plans, write authoritative facts, or create `BehaviorResult`

#### Scenario: Resolver declaration is internal to Resolver
- **WHEN** resolver declaration, declaration count, or count reset systems run
- **THEN** they are treated as Resolver internal validation
- **AND** they do not become a separate behavior layer
- **AND** they do not write authoritative facts or create `BehaviorResult`

#### Scenario: Claim mapping is internal to Claim Arbitration
- **WHEN** claim mapping systems translate resolver output into `BehaviorClaimCandidate`
- **THEN** they are treated as the candidate build stage inside Claim Arbitration
- **AND** they do not add `BehaviorAcceptedClaimIntent`
- **AND** they do not reject losers, produce consequence plans, write authoritative facts, or create `BehaviorResult`

#### Scenario: Behavior authorization is required
- **WHEN** a Behavior Service stage processes behavior work
- **THEN** it requires an authorized `TickPipelineEvent`
- **AND** it does not process gameplay requests outside the approved tick pipeline

#### Scenario: Current tick flag remains BehaviorVm
- **WHEN** this stage boundary refactor is implemented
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
Behavior Claim Mapping SHALL be the candidate build stage inside Claim Arbitration. It SHALL translate resolver output and request declarations into claim candidates without choosing winners, creating final results, producing consequence plans, or writing authoritative facts.

#### Scenario: Claim mapper writes candidates only
- **WHEN** a claim mapper processes a resolved request
- **THEN** it may add `BehaviorClaimCandidate` entries to the request entity
- **AND** it does not add `BehaviorAcceptedClaimIntent`
- **AND** it does not add `BehaviorResult`
- **AND** it does not write Grid, Tree, Graph, Body, Destroy, tag authority facts, or consequence plans

#### Scenario: New claim mapper does not modify arbitration
- **WHEN** a new claim mapper emits valid `BehaviorClaimCandidate` entries
- **THEN** existing claim arbitration can evaluate those candidates through the claim candidate contract
- **AND** arbitration does not need to know which mapper created them

#### Scenario: Claim resources are configured by request semantics
- **GIVEN** a request type needs action slots, motion slots, tag writes, attributes, structure writes, current cells, target cells, or affected cells
- **WHEN** claim mapping runs
- **THEN** the request's declaration or configuration determines which execution resources are claimed
- **AND** resolver output alone does not force a single hard-coded resource set for every behavior

#### Scenario: Target cell conflicts are not claim mapping output
- **GIVEN** a request will move, push, pull, rotate, or otherwise affect target cells
- **WHEN** claim mapping runs
- **THEN** target cell write or occupancy conflicts are not finalized by claim mapping
- **AND** those conflicts are expressed later by consequence plan conflict keys after the consequence is resolved

#### Scenario: Resource kind enum remains v0 contract
- **WHEN** this stage boundary refactor is implemented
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


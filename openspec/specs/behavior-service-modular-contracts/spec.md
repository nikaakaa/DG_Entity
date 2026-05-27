# behavior-service-modular-contracts Specification

## Purpose
TBD - created by archiving change refactor-behavior-service-modular-contracts. Update Purpose after archive.
## Requirements
### Requirement: DOTS Modular Interface Boundary
Behavior Service SHALL express modular interfaces through ECS component contracts, system group stages, generic constraints, and closed generic systems rather than requiring runtime C# interface dispatch as the primary boundary. Module names SHALL describe their approved domain role and SHALL NOT reuse broader architecture terms when that would reserve unimplemented concepts such as GE Aggregator.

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

#### Scenario: Movement reduction uses reducer naming
- **WHEN** the movement module reduces `BehaviorMovementContribution` inputs
- **THEN** the primary system and docs use Movement Contribution Reducer naming
- **AND** Aggregator naming is not used to imply a generic GE / Attribute / Tag aggregation framework

### Requirement: Behavior Service Stage Contract
Behavior Service SHALL expose primary behavior stages as Runtime / Request, Request Gate / Declaration, Resolver, Claim, Rule / Consequence Resolve, Plan Arbitration, Commit, and Result Lifecycle. DOTS system groups may further split these stages into internal ordering stages, but those internal stages SHALL NOT become separate authority paths or separate behavior entry points.

#### Scenario: Primary stage order remains explicit
- **WHEN** Behavior Service systems are inspected
- **THEN** Runtime / Request runs before Request Gate / Declaration
- **AND** Request Gate / Declaration runs before Resolver
- **AND** Resolver runs before Claim
- **AND** Claim runs before Rule / Consequence Resolve
- **AND** Rule / Consequence Resolve runs before Plan Arbitration
- **AND** Plan Arbitration runs before Commit
- **AND** Commit runs before Result Lifecycle

#### Scenario: Request declaration is internal to Runtime Request
- **WHEN** request build / declaration systems process a `BehaviorRequest`
- **THEN** they are treated as an internal Runtime / Request stage
- **AND** they may add resolver declarations, request parameters, policy data, or claim mapping declarations
- **AND** they do not resolve targets, create claim candidates, choose claim winners, produce plans, write authoritative facts, or create `BehaviorResult`

#### Scenario: Request gate rejects only approved eligibility failures
- **WHEN** request gate systems process behavior work
- **THEN** they may mark requests terminal for approved eligibility failures such as ready tick, tag policy, cooldown, cost, or interrupt policy
- **AND** they do not infer target cell conflicts, plan conflicts, effect outcomes, or commit success

#### Scenario: Resolver declaration is internal to Resolver
- **WHEN** resolver declaration, declaration count, or count reset systems run
- **THEN** they are treated as Resolver internal validation
- **AND** they do not become a separate behavior layer
- **AND** they do not write authoritative facts or create `BehaviorResult`

#### Scenario: Claim mapping is internal to Claim
- **WHEN** claim mapping systems translate resolver output into `BehaviorClaimCandidate`
- **THEN** they are treated as the candidate build stage inside Claim
- **AND** they do not add `BehaviorAcceptedClaimIntent`
- **AND** they do not reject losers, produce consequence plans, write authoritative facts, or create `BehaviorResult`

#### Scenario: Plan arbitration is separate from Rule resolve
- **WHEN** a rule resolves a request into proposed plan data
- **THEN** plan conflict selection is handled by Plan Arbitration
- **AND** the rule does not choose plan winners by ECS query order

#### Scenario: Behavior authorization is required
- **WHEN** a Behavior Service stage processes behavior work
- **THEN** it requires an authorized `TickPipelineEvent`
- **AND** it does not process gameplay requests outside the approved tick pipeline

#### Scenario: Current tick flag remains BehaviorVm
- **WHEN** this module boundary refactor is implemented
- **THEN** `TickPipelineFlags.BehaviorVm` remains the authorization flag for the whole Behavior Service stage
- **AND** the change does not rename the flag to `BehaviorService`
- **AND** documentation and tests describe the current broader stage meaning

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
Behavior Claim Mapping SHALL be the candidate build stage inside Claim Arbitration. It SHALL translate explicit claim requirements and resolver output into claim candidates without choosing winners, creating final results, producing movement contributions, producing consequence plans, or writing authoritative facts. Resolver output alone SHALL NOT impose a hard-coded claim set for every behavior.

#### Scenario: Claim mapper writes candidates only
- **WHEN** a claim mapper processes a resolved request with explicit claim requirements
- **THEN** it may add `BehaviorClaimCandidate` entries to the request entity
- **AND** it does not add `BehaviorAcceptedClaimIntent`
- **AND** it does not add movement contributions
- **AND** it does not add `BehaviorResult`
- **AND** it does not write Grid, Tree, Graph, Body, Destroy, tag authority facts, or consequence plans

#### Scenario: New claim mapper does not modify arbitration
- **WHEN** a new claim mapper emits valid `BehaviorClaimCandidate` entries
- **THEN** existing claim arbitration can evaluate those candidates through the claim candidate contract
- **AND** arbitration does not need to know which mapper created them

#### Scenario: Claim resources are configured by request semantics
- **GIVEN** a request type needs action slots, cast slots, weapon slots, interaction slots, rotation slots, tag writes, attributes, structure writes, or other explicit execution resources
- **WHEN** claim mapping runs
- **THEN** the request's declaration or configuration determines which execution resources are claimed
- **AND** resolver output alone does not force a single hard-coded resource set for every behavior

#### Scenario: Request without claim resources skips claim mapping
- **GIVEN** a request type does not declare claim resources
- **WHEN** claim mapping runs
- **THEN** no default claim candidates are created from resolver output
- **AND** the request is not rejected solely by claim mapping

#### Scenario: Target cell conflicts are not claim mapping output
- **GIVEN** a request will move, push, pull, rotate, or otherwise affect target cells
- **WHEN** claim mapping runs
- **THEN** target cell write or occupancy conflicts are not finalized by claim mapping
- **AND** those conflicts are expressed later by Movement Contribution Reducer and consequence plan conflict keys after the consequence is resolved

#### Scenario: Resource kind enum remains v0 contract
- **WHEN** Movement Contribution Reducer is implemented
- **THEN** existing `BehaviorClaimResourceKind` values may remain the v0 claim resource representation
- **AND** `MotionSlot` does not become the default aggregation point for Move / Push movement sources
- **AND** migration to `ResourceTypeId` or configurable resource keys is left to a future resource lock model change

### Requirement: Claim Arbitration Contract
Behavior Claim Arbitration SHALL arbitrate only explicit `BehaviorClaimCandidate` resource conflicts and SHALL NOT depend on resolver concrete output, merge Movement contributions, or write authoritative world facts.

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

#### Scenario: Request without candidates is ignored by claim arbitration
- **WHEN** a request has no claim candidates because it has no claim requirement
- **THEN** claim arbitration does not add accepted intent
- **AND** claim arbitration does not mark the request as a loser

#### Scenario: Loser uses request-result lifecycle
- **WHEN** a request loses any required exclusive claim
- **THEN** it is marked with `BehaviorRequestTerminal(ArbitrationFailed)`
- **AND** final result emission remains owned by request-result lifecycle

#### Scenario: Movement merge is not claim arbitration
- **GIVEN** multiple movement-capable requests have no explicit exclusive claim conflict
- **WHEN** claim arbitration runs
- **THEN** it does not merge, cancel, clamp, or choose movement vectors
- **AND** those same-type movement inputs are handled later by Movement Contribution Reducer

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

### Requirement: Behavior Request Core Boundary
Behavior Request Core SHALL contain only generic request envelope, request declaration identity, ready tick gate, and request-stage filter contracts. Concrete behavior request type ids, typed behavior inputs, dedupe / causality metadata, and behavior-specific declaration systems SHALL live in concrete request modules instead of `Request/Core`.

#### Scenario: Request Core does not know MovePush
- **WHEN** `Service/Behavior/Request/Core` code is inspected
- **THEN** it does not declare `BehaviorMovePushRequestTypes`
- **AND** it does not declare `BehaviorPushRequestInput`
- **AND** it does not declare `BehaviorPushRequestDedupeKey`
- **AND** it does not declare `BehaviorPushCausalitySample`
- **AND** it does not run Move / Push request declaration systems

#### Scenario: MovePush request setup is a concrete request module
- **WHEN** Move / Push request declaration code is implemented
- **THEN** MovePush request type ids, typed push input, downstream push dedupe, causality metadata, and Move / Push declaration systems live under `Service/Behavior/Request/MovePush`
- **AND** those declaration systems still run in the approved Runtime / Request declaration stage

#### Scenario: Request Core stays consequence-agnostic
- **WHEN** Request Core code is inspected
- **THEN** it does not reference movement-specific rule input such as `BehaviorGridDisplacementInput`
- **AND** it does not reference `MoveDirection`
- **AND** it does not reference `RigidBodyScopeTag`
- **AND** it does not produce movement contributions, consequence plans, request results, or authoritative facts

### Requirement: Behavior Pipeline And Module Ownership
Behavior Service SHALL use `Pipeline` folders for stable stage contracts and `Modules` folders for concrete behavior-family adapters. Concrete modules may attach systems to approved pipeline stages, but they SHALL NOT own private behavior pipelines or bypass shared authority boundaries.

#### Scenario: Pipeline owns stable stage contracts
- **WHEN** code defines standard runtime, request, resolver, claim, plan, commit, or result lifecycle contracts
- **THEN** it lives under `Service/Behavior/Pipeline`
- **AND** it does not depend on concrete module types such as MovePush request ids

#### Scenario: Modules own concrete adapters
- **WHEN** a concrete behavior family defines behavior-specific request ids, typed request inputs, contribution producers, outcome handlers, or debug helpers
- **THEN** that code lives under `Service/Behavior/Modules/<Family>`
- **AND** it connects to the shared pipeline through approved component contracts and system groups

#### Scenario: Module stage folders are local adapters
- **WHEN** a module contains subfolders named `Request`, `Consequence`, `Presentation`, or similar
- **THEN** those folders describe which shared pipeline stage the module adapter plugs into
- **AND** they do not define a new top-level execution path

#### Scenario: Commit and ResultLifecycle remain shared
- **WHEN** a module produces an accepted plan or terminal request
- **THEN** shared Commit and request-result lifecycle systems process the final authority write and result emission
- **AND** the module does not create `BehaviorResult` directly

### Requirement: Consequence Modules Use ECS Data Contracts
Concrete Behavior modules SHALL attach to Consequence Resolve through ECS component and buffer contracts, concrete systems, closed generic systems, approved system groups, and optional compile-time generated static catalogs rather than through runtime mutable handler registries, runtime reflection scans, hidden queues, or object references.

#### Scenario: Module extension uses concrete ECS system
- **WHEN** a new concrete behavior-family module is added to Consequence Resolve
- **THEN** it is implemented as a concrete ECS system or closed generic ECS system in the approved stage
- **AND** shared Runtime, Resolver, Claim, Plan Arbitration, Commit, and Result Lifecycle systems do not need runtime knowledge of that module type

#### Scenario: No runtime mutable handler registry is introduced
- **WHEN** Consequence module contracts are implemented
- **THEN** there is no runtime mutable `IConsequenceHandler<T>` registry
- **AND** there is no runtime reflection-based module discovery
- **AND** there is no hidden singleton queue that bypasses `BehaviorRequest`

#### Scenario: Compile-time generated catalog stays metadata-only
- **GIVEN** editor or build-time reflection generates a static Consequence module catalog
- **WHEN** runtime systems consume that catalog
- **THEN** the catalog is used only for stable ids, request type metadata, effect kind metadata, or configuration lookup
- **AND** module execution still occurs through approved ECS systems and system groups
- **AND** the catalog does not execute private commit, result, or authority write paths

#### Scenario: Module folders remain adapters
- **WHEN** a concrete module contains folders such as `Request`, `Consequence`, or `Presentation`
- **THEN** those folders describe adapters into shared pipeline stages
- **AND** they do not define a private behavior pipeline or private commit path

### Requirement: Consequence Module Contract Regression Tests
Behavior Service modularization SHALL include EditMode regression tests that prove Consequence modules can extend behavior through approved inputs and outputs without bypassing shared authority boundaries.

#### Scenario: Test module emits approved plan
- **WHEN** a test or concrete module emits a consequence plan from a valid request
- **THEN** the test verifies the plan reaches Plan Arbitration through `BehaviorConsequencePlan` and conflict keys
- **AND** the module does not write authority facts directly

#### Scenario: Test module terminal uses lifecycle path
- **WHEN** a test or concrete module fails a request during Consequence Resolve
- **THEN** the test verifies it writes `BehaviorRequestTerminal`
- **AND** final `BehaviorResult` is produced only by request-result lifecycle

#### Scenario: GE is not required for contract tests
- **WHEN** Consequence module contract tests run
- **THEN** they do not require `ActiveGameplayEffect`, `OwnedGameplayTag`, `GameplayModifierAggregate`, or GE lifecycle systems
- **AND** future GE consumption remains a separate approved change

### Requirement: Behavior Module Naming Contract
Behavior Service folders and Path documents SHALL name modules by their approved stage responsibility rather than by broad or overloaded terms that hide multiple stages.

#### Scenario: Claim folder owns claim concepts
- **WHEN** behavior claim candidate or claim arbitration code is inspected
- **THEN** it is located under a Claim module or documented as pending migration to Claim
- **AND** it is not described as the generic home for all arbitration

#### Scenario: Plan folder owns plan arbitration concepts
- **WHEN** behavior consequence plan, plan conflict key, or plan arbitration code is inspected
- **THEN** it is located under a Plan module or documented as pending migration to Plan
- **AND** Rule / Consequence modules do not own plan winner selection

#### Scenario: GE reservation is non-authoritative
- **WHEN** future GE / Effect support is reserved in documentation
- **THEN** the reservation does not create runtime effect facts, modifier application, duration ticking, empty Effect module folders, or authoritative tag / attribute writes
- **AND** implementation of GE behavior requires a separate approved OpenSpec change


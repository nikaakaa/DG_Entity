## MODIFIED Requirements
### Requirement: Behavior Service Stage Contract
Behavior Service SHALL expose seven primary behavior stages: Runtime / Request, Resolver, Claim Arbitration, Consequence Resolve, Plan Arbitration, Commit, and Result Lifecycle. DOTS system groups may further split these stages into internal ordering stages, including typed aggregators such as Movement Aggregator inside Consequence Resolve, but those internal stages SHALL NOT become separate authority paths or separate behavior entry points.

#### Scenario: Primary stage order remains explicit
- **WHEN** Behavior Service systems are inspected
- **THEN** Runtime / Request runs before Resolver
- **AND** Resolver runs before Claim Arbitration
- **AND** Claim Arbitration runs before Consequence Resolve
- **AND** typed aggregators such as Movement Aggregator run inside Consequence Resolve before final plan arbitration
- **AND** Consequence Resolve runs before Plan Arbitration
- **AND** Plan Arbitration runs before Commit
- **AND** Commit runs before Result Lifecycle

#### Scenario: Request declaration is internal to Runtime Request
- **WHEN** request build / declaration systems process a `BehaviorRequest`
- **THEN** they are treated as an internal Runtime / Request stage
- **AND** they may add resolver declarations, request parameters, policy data, or claim mapping declarations
- **AND** they do not resolve targets, create claim candidates, choose claim winners, produce movement contributions, produce plans, write authoritative facts, or create `BehaviorResult`

#### Scenario: Resolver declaration is internal to Resolver
- **WHEN** resolver declaration, declaration count, or count reset systems run
- **THEN** they are treated as Resolver internal validation
- **AND** they do not become a separate behavior layer
- **AND** they do not write authoritative facts or create `BehaviorResult`

#### Scenario: Claim mapping is internal to Claim Arbitration
- **WHEN** claim mapping systems translate resolver output into `BehaviorClaimCandidate`
- **THEN** they are treated as the candidate build stage inside Claim Arbitration
- **AND** they do not add `BehaviorAcceptedClaimIntent`
- **AND** they do not reject losers, produce movement contributions, produce consequence plans, write authoritative facts, or create `BehaviorResult`

#### Scenario: Behavior authorization is required
- **WHEN** a Behavior Service stage processes behavior work
- **THEN** it requires an authorized `TickPipelineEvent`
- **AND** it does not process gameplay requests outside the approved tick pipeline

#### Scenario: Current tick flag remains BehaviorVm
- **WHEN** Movement Aggregator is implemented inside Behavior Service
- **THEN** `TickPipelineFlags.BehaviorVm` remains the authorization flag for Behavior Service stages before Commit
- **AND** the change does not rename the flag to `BehaviorService`
- **AND** documentation and tests describe the current broader stage meaning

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
- **AND** those conflicts are expressed later by Movement Aggregator and consequence plan conflict keys after the consequence is resolved

#### Scenario: Resource kind enum remains v0 contract
- **WHEN** Movement Aggregator is implemented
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
- **AND** those same-type movement inputs are handled later by Movement Aggregator

## ADDED Requirements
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

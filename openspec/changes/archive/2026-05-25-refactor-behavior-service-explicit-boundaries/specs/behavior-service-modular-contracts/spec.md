## MODIFIED Requirements

### Requirement: Behavior Service Stage Contract
Behavior Service SHALL expose seven primary behavior stages: Runtime / Request, Resolver, Claim Arbitration, Consequence Resolve, Plan Arbitration, Commit, and Result Lifecycle. DOTS system groups may further split these stages into internal ordering stages, but those internal stages SHALL use names that show their owning primary stage and SHALL NOT become separate authority paths or separate behavior entry points.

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
- **AND** their system group name shows Runtime / Request ownership
- **AND** they may add resolver declarations, request parameters, policy data, or claim candidate declarations
- **AND** they do not resolve targets, create claim candidates, choose claim winners, produce plans, write authoritative facts, or create `BehaviorResult`

#### Scenario: Request gate is internal to Runtime Request
- **WHEN** tag policy or execution policy gate systems process a `BehaviorRequest`
- **THEN** they are treated as an internal Runtime / Request gate stage
- **AND** their system group name shows request gate or execution policy ownership
- **AND** they may mark the request terminal or create approved control requests
- **AND** they do not become a GameplayTag authority layer, produce consequence plans, write authoritative facts, or create `BehaviorResult`

#### Scenario: Resolver declaration is internal to Resolver
- **WHEN** resolver declaration, declaration count, or count reset systems run
- **THEN** they are treated as Resolver internal validation
- **AND** their system group name shows Resolver ownership
- **AND** they do not become a separate behavior layer
- **AND** they do not write authoritative facts or create `BehaviorResult`

#### Scenario: Claim candidate build is internal to Claim Arbitration
- **WHEN** claim candidate systems translate resolver output into `BehaviorClaimCandidate`
- **THEN** they are treated as the candidate build stage inside Claim Arbitration
- **AND** their system group name shows Claim Candidate or Claim Arbitration ownership
- **AND** they do not add `BehaviorAcceptedClaimIntent`
- **AND** they do not reject losers, produce consequence plans, write authoritative facts, or create `BehaviorResult`

#### Scenario: Behavior authorization is required
- **WHEN** a Behavior Service stage processes behavior work
- **THEN** it requires an authorized `TickPipelineEvent`
- **AND** it does not process gameplay requests outside the approved tick pipeline

#### Scenario: Current tick flag remains BehaviorVm
- **WHEN** this explicit boundary refactor is implemented
- **THEN** `TickPipelineFlags.BehaviorVm` remains the authorization flag for the whole Behavior Service stage
- **AND** the change does not rename the flag to `BehaviorService`
- **AND** documentation and tests describe the current broader stage meaning

### Requirement: Claim Mapping Contract
Behavior Claim Mapping SHALL be the candidate build stage inside Claim Arbitration. It SHALL translate resolver output and request declarations into claim candidates without choosing winners, creating final results, producing consequence plans, or writing authoritative facts. The stage and resource names SHALL distinguish current execution locks from resolved consequence conflicts.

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

#### Scenario: Current cell claim is explicit
- **GIVEN** claim mapping locks a member's existing grid position
- **WHEN** it writes a claim candidate
- **THEN** the resource kind name identifies it as a current-cell execution lock
- **AND** consumers do not interpret it as a target cell occupancy conflict

#### Scenario: Target cell conflicts are not claim mapping output
- **GIVEN** a request will move, push, pull, rotate, or otherwise affect target cells
- **WHEN** claim mapping runs
- **THEN** target cell write or occupancy conflicts are not finalized by claim mapping
- **AND** those conflicts are expressed later by consequence plan conflict keys after the consequence is resolved

#### Scenario: Resource kind enum remains v0 contract
- **WHEN** this explicit boundary refactor is implemented
- **THEN** existing `BehaviorClaimResourceKind` remains the v0 claim resource representation
- **AND** migration to `ResourceTypeId` or configurable resource keys is left to a future resource lock model change

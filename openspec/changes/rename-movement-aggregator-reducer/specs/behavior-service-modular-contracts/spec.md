## MODIFIED Requirements

### Requirement: Behavior Service Stage Contract
Behavior Service SHALL expose seven primary behavior stages: Runtime / Request, Resolver, Claim Arbitration, Consequence Resolve, Plan Arbitration, Commit, and Result Lifecycle. DOTS system groups may further split these stages into internal ordering stages, but those internal stages SHALL NOT become separate authority paths or separate behavior entry points. Movement Contribution Reducer is an internal typed reducer inside Consequence Resolve, not a new primary stage and not a GE Aggregator.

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

#### Scenario: Movement reducer is internal to Consequence Resolve
- **WHEN** Movement Contribution Reducer reduces current tick movement contributions
- **THEN** it is treated as an internal typed reducer inside Consequence Resolve
- **AND** it does not become a new primary behavior stage
- **AND** it does not create an independent behavior entry point, authority write path, or commit path

#### Scenario: Behavior authorization is required
- **WHEN** a Behavior Service stage processes behavior work
- **THEN** it requires an authorized `TickPipelineEvent`
- **AND** it does not process gameplay requests outside the approved tick pipeline

#### Scenario: Current tick flag remains BehaviorVm
- **WHEN** this stage boundary refactor is implemented
- **THEN** `TickPipelineFlags.BehaviorVm` remains the authorization flag for the whole Behavior Service stage
- **AND** the change does not rename the flag to `BehaviorService`
- **AND** documentation and tests describe the current broader stage meaning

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

## MODIFIED Requirements
### Requirement: Behavior Service Stage Contract
Behavior Service SHALL expose explicit primary behavior stages. Request / Gate and Resolver prepare behavior work, Plan / Consequence stages collect and solve behavior consequences, Plan Arbitration resolves final effect conflicts, Commit writes authority facts, and Result Lifecycle emits final results. DOTS system groups may further split these stages into internal ordering stages, but those internal stages SHALL NOT become separate authority paths or separate behavior entry points.

#### Scenario: Primary stage order remains explicit
- **WHEN** Behavior Service systems are inspected
- **THEN** Runtime / Request runs before Resolver
- **AND** Resolver runs before consequence input production
- **AND** Body motion input production runs before Body motion aggregation
- **AND** Body motion aggregation runs before grid motion solve
- **AND** grid motion solve runs before Plan Arbitration
- **AND** Plan Arbitration runs before Commit
- **AND** Commit runs before Result Lifecycle

#### Scenario: Request declaration is internal to Runtime Request
- **WHEN** request build / declaration systems process a `BehaviorRequest`
- **THEN** they are treated as an internal Runtime / Request stage
- **AND** they may add resolver declarations, request parameters, policy data, or input declarations
- **AND** they do not resolve targets, produce Body motion input, produce plans, write authoritative facts, or create `BehaviorResult`

#### Scenario: Resolver declaration is internal to Resolver
- **WHEN** resolver declaration, declaration count, or count reset systems run
- **THEN** they are treated as Resolver internal validation
- **AND** they do not become a separate behavior layer
- **AND** they do not write authoritative facts or create `BehaviorResult`

#### Scenario: Claim mapping is internal to Claim Arbitration
- **WHEN** claim mapping systems translate resolver output into `BehaviorClaimCandidate`
- **THEN** they are treated as candidate build stage inside Claim Arbitration
- **AND** they do not add `BehaviorAcceptedClaimIntent`
- **AND** they do not reject losers, produce Body motion input, produce plans, write authoritative facts, or create `BehaviorResult`

#### Scenario: Consequence input production is inside Plan stage
- **WHEN** movement behavior produces `BodyMotionInput`
- **THEN** that input production is treated as Plan / Consequence internal work
- **AND** it does not become a separate authority path
- **AND** it does not write authoritative facts or create `BehaviorResult`

#### Scenario: Behavior authorization is required
- **WHEN** a Behavior Service stage processes behavior work
- **THEN** it requires an authorized `TickPipelineEvent`
- **AND** it does not process gameplay requests outside the approved tick pipeline

#### Scenario: Current tick flag remains BehaviorVm
- **WHEN** Body motion input stages are implemented
- **THEN** `TickPipelineFlags.BehaviorVm` remains the authorization flag for Behavior Service planning stages
- **AND** the change does not rename the flag to `BehaviorService`

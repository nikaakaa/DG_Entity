## MODIFIED Requirements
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

## ADDED Requirements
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

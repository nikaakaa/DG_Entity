## ADDED Requirements

### Requirement: Request Declaration Config Boundary
Behavior Service SHALL allow request declaration semantics to be driven by approved request configuration or generated catalogs, but those semantics SHALL be applied only in the request declaration stage. Runtime core SHALL emit only request envelopes, and concrete resolver, claim, policy, typed input, and module adapter setup SHALL remain outside Runtime core.

#### Scenario: Config maps request type to declarations
- **GIVEN** an approved request declaration configuration maps a `RequestTypeId` to resolver strategy, scope, claim, policy, or typed module input declarations
- **WHEN** request declaration systems process an eligible request of that type
- **THEN** they may add the configured declaration components
- **AND** they run inside the approved request declaration stage
- **AND** Runtime core does not need to know the concrete declaration mapping

#### Scenario: Declaration config does not execute modules
- **GIVEN** a request declaration configuration exists for a request type
- **WHEN** the declaration stage applies it
- **THEN** it does not resolve targets
- **AND** it does not create movement contributions
- **AND** it does not create consequence plans
- **AND** it does not create downstream requests
- **AND** it does not create `BehaviorResult`
- **AND** it does not write authoritative world facts

#### Scenario: Config catalog is not runtime handler registry
- **WHEN** request declaration configuration is implemented
- **THEN** it does not introduce a runtime mutable handler registry
- **AND** it does not rely on runtime reflection scans to execute modules
- **AND** it does not create hidden queues or an EventBus
- **AND** module execution still occurs through approved ECS systems and system groups

#### Scenario: First version declaration config scope is narrow
- **WHEN** the first request declaration configuration slice is implemented
- **THEN** it covers resolver strategy, resolver scope, and typed movement or module adapter input declarations
- **AND** it does not configure claim resources, tag policy, cooldown, cost, or interrupt policy in the same slice
- **AND** those policy and resource concerns require later approved expansion

### Requirement: Behavior Config Does Not Collapse Module Boundaries
Behavior configuration SHALL describe which request or module input is desired, but concrete modules SHALL remain responsible for converting approved inputs into module-specific reducer inputs, outcomes, downstream requests, terminal states, or final plan effects through ECS component contracts.

#### Scenario: Config selects request not concrete execution path
- **GIVEN** a behavior configuration step selects a request type
- **WHEN** the request reaches Behavior Service stages
- **THEN** concrete module adapter systems decide whether they support that request through approved component contracts
- **AND** the behavior configuration does not call module systems directly
- **AND** the behavior configuration does not bypass request gate, declaration, resolver, consequence, plan, commit, or result lifecycle

#### Scenario: Module adapter remains concrete ECS system
- **WHEN** a configured request type needs Move, Push, Rotate, Rope, Damage, Tag, Relation, or another behavior-family implementation
- **THEN** that implementation is provided by concrete ECS systems or approved closed generic systems in module folders
- **AND** shared Runtime, Plan Arbitration, Commit, and Result Lifecycle systems do not become aware of concrete module names

#### Scenario: Config cannot write authority through adapter
- **WHEN** a module adapter consumes configured request data
- **THEN** it may write only approved request declaration data, typed reducer inputs, typed outcomes, final plan data, downstream requests, terminal state, or Trace according to its stage
- **AND** it does not write authoritative world facts unless a separate approved Commit boundary owns that fact

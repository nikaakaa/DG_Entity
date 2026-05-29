## MODIFIED Requirements
### Requirement: Behavior Pipeline And Module Ownership
Behavior Service SHALL use `Pipeline` folders for stable stage contracts and `Modules` folders for concrete behavior-family adapters. Concrete modules may attach systems to approved pipeline stages, but they SHALL NOT own private behavior pipelines or bypass shared authority boundaries. Stable Pipeline code SHALL NOT depend on concrete behavior-family request ids, typed business inputs, input transfer components, module-owned trace kinds, module-owned static ids, typed final effects, or concrete commit adapters such as MovePush, Rotate, Rope, Movement, GridPosition, RigidBody, or future module-specific contracts.

#### Scenario: Pipeline owns stable stage contracts
- **WHEN** code defines standard runtime, request, resolver, claim, plan, commit, trace, or result lifecycle contracts
- **THEN** it lives under `Service/Behavior/Pipeline`
- **AND** it does not depend on concrete module types such as MovePush request ids
- **AND** it does not depend on future Rotate / Rope request ids or typed business inputs
- **AND** it does not copy concrete typed runtime inputs such as `MoveDirection`

#### Scenario: Modules own concrete adapters
- **WHEN** a concrete behavior family defines behavior-specific request ids, typed request inputs, input transfer adapters, contribution producers, outcome handlers, typed final effects, concrete commit adapters, presentation bridges, or debug helpers
- **THEN** that code lives under `Service/Behavior/Modules/<Family>` or another approved module-owned boundary
- **AND** it connects to the shared pipeline through approved component contracts and system groups

#### Scenario: Module stage folders are local adapters
- **WHEN** a module contains subfolders named `Request`, `Consequence`, `Commit`, `Presentation`, or similar
- **THEN** those folders describe which shared pipeline stage the module adapter plugs into
- **AND** they do not define a new top-level execution path

#### Scenario: Commit and ResultLifecycle remain shared
- **WHEN** a module produces an accepted plan or terminal request
- **THEN** shared Commit stage adapters and request-result lifecycle process the final authority write and result emission
- **AND** the module does not create `BehaviorResult` directly

#### Scenario: Future modules do not modify primary stage order
- **WHEN** a future Rotate, Rope, Pull, Constraint, Damage, Tag, Relation, or other behavior-family module is added
- **THEN** it adds concrete adapter systems under approved module folders
- **AND** it does not modify the primary Behavior Service stage order unless a separate approved OpenSpec change changes the pipeline itself

#### Scenario: Static id ownership follows modules
- **WHEN** a concrete input slot, resolver contract, result reason, trace kind, plan kind, final effect, conflict key, authority fact, or commit boundary belongs to a behavior family
- **THEN** its named constant or generated lookup is owned by that module or generated static config
- **AND** stable Pipeline / Core static id containers do not become central stores for concrete module business ids

### Requirement: Behavior Service Stage Contract
Behavior Service SHALL expose primary behavior stages as Runtime / Request, Request Gate / Declaration, Resolver, Claim, Rule / Consequence Resolve, Plan Arbitration, Commit, Trace Diagnostics, and Result Lifecycle. DOTS system groups may further split these stages into internal ordering stages, but those internal stages SHALL NOT become separate authority paths or separate behavior entry points. Trace Diagnostics is optional and diagnostic-only; disabling it SHALL NOT change the authoritative behavior pipeline.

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

#### Scenario: Trace diagnostics can be disabled
- **GIVEN** Trace Diagnostics is disabled
- **WHEN** the behavior pipeline runs
- **THEN** Runtime / Request, Gate / Declaration, Resolver, Claim, Consequence, Plan Arbitration, Commit, and Result Lifecycle still run through the same approved contracts
- **AND** no behavior outcome depends on trace records being present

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
### Requirement: Pipeline Abstraction Regression Guard
Behavior Service SHALL include regression tests or equivalent architecture checks that prevent concrete behavior-family knowledge from leaking back into stable Pipeline common code.

#### Scenario: Pipeline common rejects concrete module inputs
- **WHEN** architecture guard tests inspect `Service/Behavior/Pipeline`
- **THEN** Pipeline Runtime code does not reference `MoveDirection`, `BehaviorPushRequestInput`, or future concrete typed input components
- **AND** Pipeline Trace common does not declare MovePush-specific trace kinds
- **AND** Pipeline Plan common does not own Movement/Grid named static ids
- **AND** Pipeline Commit common does not own the concrete GridPosition commit adapter

#### Scenario: Approved generic resolver registrations are allowed
- **WHEN** architecture guard tests inspect closed generic resolver scope registrations
- **THEN** approved generic component registration files may reference approved Domain scope tags
- **AND** those registrations do not become request-type switches, private resolver paths, or module-owned behavior logic


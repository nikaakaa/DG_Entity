## ADDED Requirements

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

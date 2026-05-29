## MODIFIED Requirements

### Requirement: Behavior Pipeline And Module Ownership
Behavior Service SHALL use `Pipeline` folders for stable stage contracts and `Modules` folders for concrete behavior-family adapters. Concrete modules may attach systems to approved pipeline stages, but they SHALL NOT own private behavior pipelines or bypass shared authority boundaries. Stable Pipeline code SHALL NOT depend on concrete behavior-family request ids or typed business inputs such as MovePush, Rotate, Rope, or future module-specific contracts.

#### Scenario: Pipeline owns stable stage contracts
- **WHEN** code defines standard runtime, request, resolver, claim, plan, commit, or result lifecycle contracts
- **THEN** it lives under `Service/Behavior/Pipeline`
- **AND** it does not depend on concrete module types such as MovePush request ids
- **AND** it does not depend on future Rotate / Rope request ids or typed business inputs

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

#### Scenario: Future modules do not modify primary stage order
- **WHEN** a future Rotate, Rope, Pull, Constraint, or other behavior-family module is added
- **THEN** it adds concrete adapter systems under approved module folders
- **AND** it does not modify the primary Behavior Service stage order unless a separate approved OpenSpec change changes the pipeline itself

### Requirement: Consequence Modules Use ECS Data Contracts
Concrete Behavior modules SHALL attach to Consequence Resolve through ECS component and buffer contracts, concrete systems, closed generic systems, approved system groups, optional reusable contract writers, and optional compile-time generated static catalogs rather than through runtime mutable handler registries, runtime reflection scans, hidden queues, or object references.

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

#### Scenario: Reusable contract writer is non-authoritative
- **WHEN** a module uses a shared writer helper to add standard resolver or consequence contract markers
- **THEN** the helper writes only the approved contract components for that seam
- **AND** the helper does not inspect concrete request type ids
- **AND** the helper does not write authority facts, resolver output, plan status, terminal result, or `BehaviorResult`

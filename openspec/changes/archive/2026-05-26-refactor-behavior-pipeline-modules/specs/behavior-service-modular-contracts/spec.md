## ADDED Requirements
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

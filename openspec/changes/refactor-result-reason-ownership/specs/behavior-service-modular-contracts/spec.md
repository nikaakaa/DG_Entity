## MODIFIED Requirements
### Requirement: Behavior Pipeline And Module Ownership
Behavior Service SHALL use `Pipeline` folders for stable stage contracts and `Modules` folders for concrete behavior-family adapters. Concrete modules may attach systems to approved pipeline stages, but they SHALL NOT own private behavior pipelines or bypass shared authority boundaries. Stable Pipeline code SHALL NOT depend on concrete behavior-family request ids, typed business inputs, input transfer components, or module-owned static ids such as MovePush request ids, MovePush result reasons, Rotate, Rope, Movement, RigidBody, or future module-specific contracts.

#### Scenario: Pipeline owns stable stage contracts
- **WHEN** code defines standard runtime, request, resolver, claim, plan, commit, or result lifecycle contracts
- **THEN** it lives under `Service/Behavior/Pipeline`
- **AND** it does not depend on concrete module types such as MovePush request ids
- **AND** it does not depend on future Rotate / Rope request ids or typed business inputs
- **AND** it does not copy concrete typed runtime inputs such as `MoveDirection`

#### Scenario: Modules own concrete adapters
- **WHEN** a concrete behavior family defines behavior-specific request ids, typed request inputs, input transfer adapters, contribution producers, outcome handlers, or debug helpers
- **THEN** that code lives under `Service/Behavior/Modules/<Family>` or another approved module-owned boundary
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

#### Scenario: Static id ownership follows modules
- **WHEN** a concrete input slot, resolver contract, result reason, plan effect, or conflict key belongs to a behavior family
- **THEN** its named constant or generated lookup is owned by that module or generated static config
- **AND** stable Pipeline / Core static id containers do not become central stores for concrete module business ids

#### Scenario: Pipeline common does not name MovePush result reasons
- **WHEN** Pipeline common request / result lifecycle code is inspected
- **THEN** it does not expose `PushRequestCreated` as a shared `BehaviorResultReasons` constant
- **AND** it does not add `PushRequestCreated` to generic reason debug name switches
- **AND** MovePush code may still write the same numeric `ResultReasonId` through the shared terminal writer

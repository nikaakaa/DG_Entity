## ADDED Requirements
### Requirement: GA-Like Behavior Runtime Boundary
Behavior Program Runtime SHALL represent a GA-like skill or behavior execution instance without applying GE-like effects or writing authoritative world facts.

#### Scenario: Runtime is execution state only
- **WHEN** a behavior runtime is advanced
- **THEN** it may update runtime state, stack, wait state, and request sequence
- **AND** it does not write `GridPosition`
- **AND** it does not write `TreeChild`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write `PendingDestroy`

#### Scenario: Effect application is outside runtime
- **WHEN** a behavior step wants to affect the world
- **THEN** it creates a behavior request
- **AND** it does not apply attributes, buffs, damage, displacement, relation changes, or destroy facts directly

### Requirement: Runtime Entity Owns Execution Stack
Behavior Program Runtime SHALL store execution stack frames on the runtime entity, not on the owner, anchor, tile, or other world entity.

#### Scenario: Runtime has its own stack
- **GIVEN** a behavior runtime entity exists
- **WHEN** it executes a behavior definition
- **THEN** its `BehaviorStackFrame` buffer records the current execution position
- **AND** the owner entity does not store that runtime's stack frames

#### Scenario: Owner can have multiple runtimes
- **GIVEN** one owner entity has multiple active behavior runtimes
- **WHEN** each runtime advances
- **THEN** each runtime uses its own stack
- **AND** runtime concurrency is not represented by a single owner-level stack

### Requirement: Configured Behavior Definition
Behavior Program Runtime SHALL execute configured behavior definitions rather than treating behavior tree nodes as the mandatory bottom-level model.

#### Scenario: First version uses ECS entity and step buffer
- **GIVEN** a `BehaviorDefinition` ECS entity has a `BehaviorStep` buffer
- **WHEN** a runtime starts that definition
- **THEN** the runtime uses that entity and buffer as its configured step source
- **AND** BlobAsset-backed definitions are not required by this change

#### Scenario: Simple skill uses one stack frame
- **GIVEN** a configured behavior definition represents a simple skill
- **WHEN** a runtime starts that definition
- **THEN** the runtime may execute with one stack frame
- **AND** no behavior tree structure is required

#### Scenario: Complex behavior can reuse the same runtime interface later
- **GIVEN** a future behavior tree or composite AI definition exists
- **WHEN** it is adapted to behavior runtime
- **THEN** it SHALL reuse runtime, stack, request, and result interfaces
- **AND** this change does not implement behavior tree parsing

### Requirement: Configured Step Advancement
Behavior Program Runtime SHALL advance steps according to configured step strategy and deterministic budgets.

#### Scenario: Same-tick step may continue within budget
- **GIVEN** a running runtime is on a step configured for same-tick continuation
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **AND** the runtime and world behavior budgets are not exhausted
- **WHEN** the advancement system updates
- **THEN** the runtime may advance more than one step in the same tick

#### Scenario: Next-tick step stops current advancement
- **GIVEN** a running runtime is on a step configured for next-tick continuation
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** the advancement system updates
- **THEN** the runtime records the next execution position
- **AND** the runtime does not continue again in the same tick

#### Scenario: Budget prevents infinite continuation
- **GIVEN** a runtime's configured steps allow same-tick continuation
- **AND** the runtime reaches its per-tick step budget
- **WHEN** the advancement system updates
- **THEN** the runtime stops advancing for that tick

### Requirement: Tick Wait Uses Simulation Tick
Behavior Program Runtime SHALL represent tick waits by target simulation tick, not by frame countdown.

#### Scenario: Wait ticks records resume tick
- **GIVEN** a runtime executes a step configured to wait N ticks
- **AND** the current `SimulationTick.Value` is T
- **WHEN** the step is applied
- **THEN** the runtime records a resume tick equal to T + N
- **AND** the runtime enters a waiting state

#### Scenario: Runtime resumes after target tick
- **GIVEN** a runtime waits until resume tick R
- **AND** `SimulationTick.Value` is at least R
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** the advancement system updates
- **THEN** the runtime may return to running

### Requirement: Deterministic Runtime Identity
Behavior Program Runtime SHALL create runtime identities from start requests instead of deriving long-term identity from Unity entity ids.

#### Scenario: Start request carries runtime id
- **GIVEN** a `BehaviorStartRequest` carries behavior runtime id X
- **WHEN** the runtime creation system creates the runtime entity
- **THEN** the runtime stores `BehaviorRuntimeId` X
- **AND** the runtime id does not depend on Unity `Entity.Index`
- **AND** the runtime id does not depend on randomness or GUID generation

### Requirement: Deterministic Request Identity
Behavior Program Runtime SHALL allocate behavior request ids deterministically from runtime id and local request sequence.

#### Scenario: Request id uses runtime-local sequence
- **GIVEN** a runtime has `BehaviorRuntimeId` X
- **AND** its local request sequence is S
- **WHEN** it creates a behavior request
- **THEN** the request id contains X and S
- **AND** the local request sequence advances deterministically

#### Scenario: Entity index is not request identity
- **WHEN** a behavior request id is created
- **THEN** the id does not depend on Unity `Entity.Index`
- **AND** the id does not depend on randomness or GUID generation

### Requirement: Request Yield And Result Resume
Behavior Program Runtime SHALL let configured request steps yield to behavior requests and resume from behavior results according to configured continuation policy.

#### Scenario: Request step yields runtime
- **GIVEN** a running runtime executes a request step
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** the advancement system applies the step
- **THEN** it creates a behavior request with a deterministic request id
- **AND** it records `BehaviorWaitRequest` on the runtime
- **AND** the runtime enters `WaitingForRequest`

#### Scenario: Result recovery can continue according to strategy
- **GIVEN** a runtime is waiting for request id R
- **AND** a matching `BehaviorResult` exists for R
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** result recovery runs
- **THEN** the runtime may return to `Running`
- **AND** same-tick continuation is allowed only when the configured strategy and deterministic budget allow it

### Requirement: Runtime Interrupt Boundary
Behavior Program Runtime SHALL support interrupting a runtime without directly cancelling external world requests or destroying the owner.

#### Scenario: Interrupt marks runtime terminal
- **GIVEN** a runtime receives an interrupt control request
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** the runtime control system applies the request
- **THEN** the runtime state becomes `Interrupted`

#### Scenario: Interrupted runtime ignores stale result
- **GIVEN** a runtime is `Interrupted`
- **AND** a behavior result arrives for a request previously associated with the runtime
- **WHEN** result recovery runs
- **THEN** the runtime remains `Interrupted`

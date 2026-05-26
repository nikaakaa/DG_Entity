# behavior-program-runtime Specification

## Purpose
TBD - created by archiving change add-behavior-vm-foundation. Update Purpose after archive.
## Requirements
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
Behavior Program Runtime SHALL let configured request steps yield to behavior requests and resume from behavior results according to configured continuation policy, while preserving a deterministic tick boundary between new request emission and result-driven runtime re-entry.

#### Scenario: Request step yields runtime
- **GIVEN** a running runtime executes a request step
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** the advancement system applies the step
- **THEN** it creates a behavior request with a deterministic request id
- **AND** it records `BehaviorWaitRequest` on the runtime
- **AND** the runtime enters `WaitingForRequest`

#### Scenario: Current tick request can enter downstream service phases
- **GIVEN** a runtime creates a behavior request during simulation tick T
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** the service phase continues after runtime advancement
- **THEN** approved resolver and request lifecycle systems may process that request during tick T
- **AND** the request does not need to wait until tick T+1 merely because it was created by runtime advancement

#### Scenario: Current tick result does not recursively re-enter runtime
- **GIVEN** a behavior request is created during simulation tick T
- **AND** resolver or lifecycle emits a matching `BehaviorResult` during tick T
- **WHEN** the service phase continues during tick T
- **THEN** the same runtime is not resumed from that result again during tick T
- **AND** the result remains eligible for the next authorized behavior VM result recovery phase according to `ReadyTick`

#### Scenario: Result recovery can continue according to strategy
- **GIVEN** a runtime is waiting for request id R
- **AND** a matching ready `BehaviorResult` exists for R
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** result recovery runs before runtime advancement
- **THEN** the runtime may return to `Running`
- **AND** same-tick continuation after recovery is allowed only when the configured strategy and deterministic budget allow it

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

### Requirement: Result Branch Control Flow
Behavior Program Runtime SHALL support data-configured result branch control flow inside the runtime program, without moving behavior control decisions into resolver, claim, consequence resolve, commit, or presentation systems.

#### Scenario: Branch chooses next step from last result
- **GIVEN** a behavior runtime has consumed a matching `BehaviorResult`
- **AND** the runtime records `BehaviorLastResult` or equivalent last result data
- **AND** the current step is configured as `BranchOnLastResult`
- **WHEN** Program Runtime advances the step
- **THEN** it selects the next step from the configured result transition table
- **AND** the decision is made inside Behavior Program Runtime
- **AND** resolver, claim, consequence resolve, commit, and presentation systems are not required to know the GA next step

#### Scenario: Same result can branch differently per definition
- **GIVEN** two behavior definitions both receive a `BehaviorResult` with kind `Blocked`
- **AND** the first definition maps `Blocked` to a push step
- **AND** the second definition maps `Blocked` to a fail step
- **WHEN** each runtime advances its branch step
- **THEN** the first runtime advances to the push step
- **AND** the second runtime advances to the fail step

### Requirement: Last Result Recording
Behavior Program Runtime SHALL record the matched behavior result on the runtime before program control flow handles branch decisions.

#### Scenario: Matched result stores last result
- **GIVEN** a runtime is waiting for request id R
- **AND** a ready `BehaviorResult` for request id R exists
- **AND** `TickPipelineEvent` contains `BehaviorVm`
- **WHEN** result recovery runs
- **THEN** the runtime records the result kind
- **AND** the runtime records a numeric reason id or equivalent branch reason key
- **AND** the runtime records the matched request id
- **AND** the result is consumed according to existing lifecycle rules

#### Scenario: Nonmatching result does not overwrite last result
- **GIVEN** a runtime is waiting for request id R1
- **AND** a ready `BehaviorResult` for request id R2 exists
- **WHEN** result recovery runs
- **THEN** the runtime's last result is not overwritten by the R2 result

### Requirement: Result Resume Does Not Hardcode Failure Branch
Behavior Program Runtime SHALL NOT hardcode every non-`Succeeded` result into runtime `Failed` when a matching result is recovered; branch or failure selection SHALL be driven by runtime program configuration.

#### Scenario: Blocked result can resume to program branch
- **GIVEN** a runtime is waiting for request id R
- **AND** a ready `BehaviorResult` for R has kind `Blocked`
- **AND** the runtime's definition has a branch transition for `Blocked`
- **WHEN** result recovery runs
- **THEN** the runtime records the last result
- **AND** the runtime may return to `Running` or `WaitingForTick` according to continuation timing
- **AND** Program Runtime can later advance through the configured `Blocked` branch
- **AND** the runtime is not forced to `Failed` solely because the result kind is `Blocked`

#### Scenario: Unhandled result can still fail deterministically
- **GIVEN** a runtime has a last result kind with no matching transition
- **AND** the branch step is configured to fail on unmatched result
- **WHEN** Program Runtime advances the branch step
- **THEN** the runtime enters `Failed`

### Requirement: Numeric Branch Reason Key
Behavior Program Runtime SHALL use a numeric reason key for runtime branch matching and SHALL NOT require string comparison on the runtime hot path.

#### Scenario: Reason id matches transition
- **GIVEN** a runtime last result has kind `Blocked` and reason id 7
- **AND** the current branch step has a transition for kind `Blocked` and reason id 7
- **WHEN** Program Runtime advances the branch step
- **THEN** it selects that transition's next step

#### Scenario: Any reason transition
- **GIVEN** a runtime last result has kind `Rejected` and reason id 13
- **AND** the current branch step has a transition for kind `Rejected` and reason id 0
- **WHEN** Program Runtime advances the branch step
- **THEN** the reason id 0 transition matches as any reason

### Requirement: Branch And Jump Safety
Behavior Program Runtime SHALL validate branch and jump targets and SHALL keep branch and jump advancement under deterministic runtime and world step budgets.

#### Scenario: Out of range branch fails safely
- **GIVEN** a branch transition points outside the behavior definition's step range
- **WHEN** Program Runtime attempts to apply the transition
- **THEN** the runtime enters `Failed`
- **AND** no authoritative world fact is written

#### Scenario: Branch loop is budget bounded
- **GIVEN** a behavior definition has branch or jump steps that loop
- **AND** the runtime reaches its configured per-tick step budget
- **WHEN** Program Runtime advances
- **THEN** advancement stops for that tick
- **AND** the loop does not continue without budget

#### Scenario: World budget bounds all branch loops
- **GIVEN** multiple runtimes have branch or jump steps that loop
- **AND** the world behavior step budget is exhausted
- **WHEN** Program Runtime advances
- **THEN** no additional behavior steps are advanced in that tick

### Requirement: Branch Control Does Not Write World Facts
Behavior Program Runtime result branch control SHALL only update runtime execution state and SHALL NOT write authoritative world facts.

#### Scenario: Branch does not write facts
- **WHEN** a runtime advances through `BranchOnLastResult` or `Jump`
- **THEN** it may update runtime state, stack frame step index, wait state, last result, or request sequence
- **AND** it does not write `GridPosition`
- **AND** it does not write `TreeChild`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write `PendingDestroy`
- **AND** it does not write authoritative GameplayTag facts

### Requirement: Runtime-Local Last Result Register
Behavior Program Runtime SHALL treat `BehaviorLastResult` or equivalent last result data as a runtime-local latest request answer register owned by the behavior runtime entity.

#### Scenario: Matched result writes runtime-local register
- **GIVEN** a runtime is waiting for request id R
- **AND** a ready `BehaviorResult` for R exists
- **WHEN** result recovery consumes the result
- **THEN** the runtime records the result in its local last result register
- **AND** the owner, actor, target, and other world entities do not store that register

#### Scenario: Later matching result overwrites previous register value
- **GIVEN** a runtime has a last result for request id R1
- **AND** the same runtime later waits for request id R2
- **AND** a ready `BehaviorResult` for R2 is consumed
- **WHEN** result recovery runs
- **THEN** the runtime's last result register stores the R2 result
- **AND** the previous R1 value is no longer the current last result

#### Scenario: Branch does not clear last result
- **GIVEN** a runtime has a last result
- **AND** the current step is configured as `BranchOnLastResult`
- **WHEN** Program Runtime advances the branch step
- **THEN** the branch may read the last result
- **AND** the last result remains available until another matching result overwrites it

### Requirement: Result Continuation Delay
Behavior Program Runtime SHALL express post-result runtime continuation as a tick delay rather than as a general step advance operation.

#### Scenario: Zero delay resumes in same tick
- **GIVEN** a runtime waits for request id R with result continuation delay 0
- **AND** a ready matching `BehaviorResult` for R is consumed at tick T
- **WHEN** result recovery runs
- **THEN** the runtime may return to `Running` in tick T

#### Scenario: Positive delay resumes at target tick
- **GIVEN** a runtime waits for request id R with result continuation delay N
- **AND** N is greater than 0
- **AND** a ready matching `BehaviorResult` for R is consumed at tick T
- **WHEN** result recovery runs
- **THEN** the runtime enters tick wait until T + N
- **AND** the delay does not change when the result became ready
- **AND** the delay does not write or delay authoritative commit facts

#### Scenario: ReadyTick still gates consumption
- **GIVEN** a runtime waits for request id R with result continuation delay 0
- **AND** a matching `BehaviorResult` for R has `ReadyTick` greater than the current tick
- **WHEN** result recovery runs before `ReadyTick`
- **THEN** the result is not consumed
- **AND** the runtime does not resume early

### Requirement: Explicit Branch Reason Match Mode
Behavior Program Runtime SHALL use explicit branch reason match mode for result transitions and SHALL NOT treat numeric reason id 0 as an implicit wildcard.

#### Scenario: Exact reason match
- **GIVEN** a runtime last result has kind `Blocked` and reason id 0
- **AND** the current branch step has an exact transition for kind `Blocked` and reason id 0
- **WHEN** Program Runtime advances the branch step
- **THEN** it selects the exact reason 0 transition

#### Scenario: Any reason match
- **GIVEN** a runtime last result has kind `Blocked` and reason id 7
- **AND** the current branch step has an any-reason transition for kind `Blocked`
- **WHEN** Program Runtime advances the branch step
- **THEN** the any-reason transition matches without requiring reason id 7

#### Scenario: Exact reason wins over any reason
- **GIVEN** a runtime last result has kind `Blocked` and reason id 7
- **AND** the current branch step has an exact transition for kind `Blocked` and reason id 7
- **AND** the current branch step also has an any-reason transition for kind `Blocked`
- **WHEN** Program Runtime advances the branch step
- **THEN** it selects the exact transition

### Requirement: Behavior Definition Result Contract Validation
Behavior Program Runtime SHALL provide validation for configured result branch definitions so invalid targets and ambiguous transitions are reported before normal runtime execution.

#### Scenario: Validator rejects out of range targets
- **GIVEN** a behavior definition has a jump, branch fallback, or result transition target outside the step range
- **WHEN** the definition is validated
- **THEN** validation reports an out-of-range diagnostic

#### Scenario: Validator rejects duplicate exact transitions
- **GIVEN** a behavior definition has two exact transitions with the same from step, result kind, and reason id
- **WHEN** the definition is validated
- **THEN** validation reports a duplicate exact transition diagnostic

#### Scenario: Validator rejects duplicate any transitions
- **GIVEN** a behavior definition has two any-reason transitions with the same from step and result kind
- **WHEN** the definition is validated
- **THEN** validation reports a duplicate any transition diagnostic

#### Scenario: Validator does not create a new runtime path
- **WHEN** a behavior definition is validated
- **THEN** validation does not create behavior requests
- **AND** validation does not resolve claims
- **AND** validation does not write authoritative world facts
- **AND** validation does not advance behavior runtimes


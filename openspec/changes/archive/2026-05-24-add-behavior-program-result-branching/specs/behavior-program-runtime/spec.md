## ADDED Requirements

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

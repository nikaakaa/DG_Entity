## ADDED Requirements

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

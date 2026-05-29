## MODIFIED Requirements
### Requirement: Commit Boundary
Behavior Commit SHALL only write approved authority facts through concrete commit adapters attached to the shared Commit stage, and SHALL NOT execute consequence resolve, program control flow, runtime wakeup, entity lifecycle destruction, transient events, or presentation output. Shared Commit stage orchestration SHALL NOT become a center switch over every concrete effect family.

#### Scenario: Commit does not run consequence resolve
- **GIVEN** a request has accepted claim intent but no accepted commit plan
- **WHEN** Behavior Commit runs
- **THEN** it does not infer movement, push, rebound, blocker checks, or target cells from the accepted intent

#### Scenario: Commit does not write unrelated authority facts
- **WHEN** a concrete commit adapter processes an accepted plan
- **THEN** it writes only the authority facts assigned to that adapter
- **AND** it does not write unrelated `TreeChild`, `GraphEdge`, `BodyMember`, `PendingDestroy`, `DestroyRequest`, authoritative GameplayTag facts, or transient events

#### Scenario: Commit does not decide GA next step
- **GIVEN** a commit result is produced for a behavior request
- **WHEN** Program Runtime later consumes the result
- **THEN** any next-step decision is made by Behavior Program Runtime result branching
- **AND** Commit does not choose the behavior program's next step

#### Scenario: GridPosition commit is a concrete adapter
- **GIVEN** a Movement/Grid plan has an accepted grid displacement effect
- **WHEN** Commit runs
- **THEN** the GridPosition commit adapter may write `GridPosition`
- **AND** that adapter remains attached to the shared `BehaviorCommitSystemGroup`
- **AND** no private commit path or private result lifecycle is created

## ADDED Requirements
### Requirement: Commit Adapter Extension Contract
Future Behavior commit support SHALL be added by concrete commit adapters that consume accepted typed final effects and shared plan status. Adding a new concrete authority write SHALL NOT require shared Commit orchestration to know module names or parse raw module reducer inputs.

#### Scenario: New typed effect adds adapter only
- **WHEN** a future approved module adds a typed Damage, Tag, Relation, Destroy, Rotate, Rope, or GE-like final effect
- **THEN** it adds a concrete commit adapter or approved authority boundary for that effect
- **AND** it reuses shared plan arbitration status and request-result lifecycle
- **AND** it does not modify runtime request emission, resolver core, plan arbitration decision rules, or result lifecycle to know that module name

#### Scenario: Commit adapter reports through lifecycle
- **GIVEN** a concrete commit adapter succeeds or fails an accepted effect
- **WHEN** it completes the request
- **THEN** it marks the request terminal through the approved terminal writer or equivalent lifecycle path
- **AND** final `BehaviorResult` creation remains owned by request-result lifecycle

#### Scenario: Commit adapter does not bypass final arbitration
- **GIVEN** a typed effect has not been accepted by final plan arbitration
- **WHEN** its commit adapter runs
- **THEN** the adapter does not write authority facts for that effect
- **AND** it does not choose an alternate winner by ECS query order


## ADDED Requirements

### Requirement: Movement Decisions Execute Through Burst Jobs

Movement reduction, movement solve, and movement plan draft decision stages SHALL provide Burst job entry points that consume unmanaged snapshots and produce unmanaged outputs. ECS collect stages SHALL sample current Behavior, Body, Grid, and movement capability facts before the job runs, and ECS apply stages SHALL remain responsible for all side effects.

#### Scenario: Reduction job produces the same reduction output
- **GIVEN** current tick movement contribution snapshots for one subject body
- **WHEN** the movement reduction Burst job runs
- **THEN** it produces the same reduction status, direction, strength, representative request, priority, stable sort key, and source records as the approved reduction decider
- **AND** it does not read `EntityManager`, DynamicBuffer, managed systems, GE views, or Presentation state

#### Scenario: Solve job produces the same solve output
- **GIVEN** a movement reduction, body member snapshots, blocker snapshots, and sampled movement capability flags
- **WHEN** the movement solve Burst job runs
- **THEN** it produces the same solve outcome status, terminal detail, trace target, and pushable blocker records as the approved solve decider
- **AND** it does not query `GridSpatialIndexBuildSystem`, read `OwnedGameplayTag`, or inspect `PushableTag` directly

#### Scenario: Plan draft job produces the same plan draft output
- **GIVEN** a `CanMove` solve outcome, member cell snapshots, source snapshots, and request ids
- **WHEN** the movement plan draft Burst job runs
- **THEN** it produces the same displacement effect records, source records, and draft status as the approved plan draft builder
- **AND** it does not write `BehaviorConsequencePlan`, `BehaviorGridDisplacementEffect`, `BehaviorConsequencePlanSource`, terminal markers, or Trace

#### Scenario: Apply stage keeps Movement side effects
- **WHEN** movement job output must be committed to ECS
- **THEN** the owning Movement systems apply it through existing buffers, plan writer, terminal writer, and trace writer
- **AND** Behavior Commit remains the only writer of `GridPosition`

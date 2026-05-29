## ADDED Requirements

### Requirement: Two-Level Consequence Aggregation Boundary
Behavior Consequence processing SHALL preserve two distinct aggregation levels: typed module reducer / solver aggregation for same-domain inputs on the same action subject, and unified final plan aggregation through Plan Arbitration and Commit for cross-object or cross-module authoritative effects.

#### Scenario: Module reducer aggregates same subject inputs first
- **GIVEN** multiple configured or runtime-created inputs affect the same action subject in the same typed module domain
- **WHEN** that module has an approved reducer or solver
- **THEN** those inputs are reduced or solved by the module before final plan effects are submitted
- **AND** Plan Arbitration does not inspect raw module inputs to perform that reduction

#### Scenario: Final effects aggregate through plan arbitration
- **GIVEN** one or more modules produce final typed effects for the current tick
- **WHEN** those effects can write or reserve authoritative facts
- **THEN** they are appended to unified consequence plans with conflict keys
- **AND** Plan Arbitration decides accepted and rejected plans across objects and modules
- **AND** Commit writes authoritative facts only from accepted plans

#### Scenario: Config cannot bypass either aggregation level
- **GIVEN** behavior configuration describes a request or module input
- **WHEN** that input can produce a consequence
- **THEN** it must pass through the approved module reducer / solver when that module requires one
- **AND** any final authoritative effect must pass through Plan Arbitration and Commit
- **AND** configuration does not directly write final facts or private commit output

### Requirement: Configured Consequences Use Typed Plan Outputs
Configured behavior consequences SHALL reach authoritative state only through typed non-authoritative plan outputs, conflict keys, arbitration, and approved Commit systems. Configuration SHALL NOT create a separate plan submission path or direct fact write path.

#### Scenario: Configured movement still produces final grid plan
- **GIVEN** a configured behavior step results in movement-capable request input
- **WHEN** the movement module resolves that input as movable
- **THEN** it produces `BehaviorConsequencePlan`, `BehaviorGridDisplacementEffect`, and `BehaviorPlanConflictKey`
- **AND** Plan Arbitration and Commit remain responsible for final acceptance and `GridPosition` writes

#### Scenario: Future configured effect uses approved typed effect
- **WHEN** future configured behavior produces Damage, Tag, Attribute, Relation, Destroy, or GE-like consequences
- **THEN** those consequences require approved typed plan effects, conflict keys, reducers, or Commit boundaries
- **AND** they do not reuse Movement Contribution Reducer as a generic aggregator
- **AND** they do not write authority facts directly from configuration

#### Scenario: Arbitration ignores configuration order
- **GIVEN** two configured behavior flows produce conflicting final plans
- **WHEN** Plan Arbitration chooses a winner
- **THEN** it uses conflict keys, priority, stable sort data, request id, and plan id
- **AND** it does not choose winners from behavior configuration list order
- **AND** it does not compare concrete behavior names such as Move, Push, Rebound, Rope, Rotate, Damage, or Tag

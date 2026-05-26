## MODIFIED Requirements
### Requirement: Movement Plan Build
Movement plan build SHALL convert `CanMove` movement outcomes into final grid displacement plans without marking associated source requests successful before Plan Arbitration and Commit have completed. The plan context SHALL record which source requests contributed to the final plan so downstream Plan Arbitration and Commit can propagate consistent terminal semantics.

#### Scenario: CanMove outcome builds displacement plan
- **WHEN** Movement Core produces a `CanMove` outcome
- **THEN** Movement plan build creates one `BehaviorConsequencePlan` with `GridDisplacement` kind
- **AND** it creates one `BehaviorGridDisplacementEffect` per moved member
- **AND** it creates plan conflict keys for final Plan Arbitration
- **AND** it records all source requests associated with the movement aggregate as plan source associations

#### Scenario: Non-representative sources are not completed during plan build
- **GIVEN** a movement aggregate contains multiple source requests
- **WHEN** Movement plan build creates the final grid displacement plan
- **THEN** non-representative source requests are not marked `Succeeded` during plan build
- **AND** their final terminal state is left to Plan Arbitration or Commit propagation

#### Scenario: Pushable outcome is not plan build
- **WHEN** Movement Core produces a `BlockedByPushable` outcome
- **THEN** Movement plan build does not create a final grid displacement plan
- **AND** MovePush-specific handling remains responsible for creating any downstream `PushRequest`

### Requirement: Movement Aggregator Uses Existing Plan Arbitration And Commit
Movement Aggregator SHALL hand final movement plans to existing Plan Arbitration and Commit instead of creating a new movement-specific submission or write path. Final success, rejection, or failure of source requests associated with a movement plan SHALL follow the accepted plan and commit outcome.

#### Scenario: Final displacement still uses plan arbitration
- **GIVEN** Movement Aggregator produced a final grid displacement plan
- **WHEN** another final plan conflicts on write target or target cell
- **THEN** existing Plan Arbitration chooses the winner from final plan conflict keys
- **AND** Movement Aggregator does not choose between final write conflicts

#### Scenario: Commit remains the only grid write
- **WHEN** Commit runs during a Commit-authorized tick
- **THEN** Commit writes `GridPosition`
- **AND** Movement Aggregator, Movement solve, and Movement plan build do not write `GridPosition`

#### Scenario: Source results follow final plan outcome
- **GIVEN** a movement aggregate produced one final plan from multiple source requests
- **WHEN** that plan is accepted and committed successfully
- **THEN** all non-terminal associated source requests receive succeeded terminal semantics through the request lifecycle path
- **AND** no associated source request is marked successful before final plan success is known

#### Scenario: Plan arbitration does not merge movement inputs
- **WHEN** multiple movement contributions affect the same movement subject before final plan creation
- **THEN** Movement Aggregator handles contribution merge or cancellation
- **AND** Plan Arbitration only sees final plans and their conflict keys

## MODIFIED Requirements
### Requirement: Commit Result Lifecycle
Behavior Commit v0 SHALL report final commit success or failure through the existing request-result lifecycle and SHALL NOT directly wake behavior runtimes. When an accepted plan has source request associations, Commit SHALL propagate final success or failure terminal semantics to all associated non-terminal source requests.

#### Scenario: Successful commit emits final result through lifecycle
- **GIVEN** Commit successfully writes a grid position plan
- **WHEN** the request-result lifecycle runs
- **THEN** it creates a `BehaviorResult` for the original request id
- **AND** the result kind is `Succeeded`
- **AND** the Commit system itself did not directly create that `BehaviorResult`
- **AND** the Commit system itself did not resume the behavior runtime

#### Scenario: Successful aggregate commit completes associated sources
- **GIVEN** Commit successfully writes a grid position plan with source request associations
- **WHEN** Commit marks the representative request terminal
- **THEN** every associated non-terminal source request receives succeeded terminal semantics
- **AND** final `BehaviorResult` entities remain owned by request-result lifecycle

#### Scenario: Failed commit emits final result through lifecycle
- **GIVEN** Commit rejects a grid position plan because its target is unusable or invalid
- **WHEN** the request-result lifecycle runs
- **THEN** it creates a `BehaviorResult` for the original request id
- **AND** the result kind is `Failed`
- **AND** the result reason identifies commit failure

#### Scenario: Failed aggregate commit fails associated sources
- **GIVEN** Commit fails a grid position plan with source request associations
- **WHEN** Commit marks the representative request terminal
- **THEN** every associated non-terminal source request receives failed terminal semantics
- **AND** already terminal source requests are not overwritten

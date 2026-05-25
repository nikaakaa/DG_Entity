# behavior-move-push Specification

## Purpose
TBD - created by archiving change add-ready-tick-move-push-v1. Update Purpose after archive.
## Requirements
### Requirement: Ready Tick Move Push Boundary
Behavior Move / Push v1 SHALL implement push propagation as ready-tick downstream behavior requests across ticks rather than as an atomic same-request push chain.

#### Scenario: Push propagation creates a downstream request
- **GIVEN** an accepted move or push request targets a cell occupied by a pushable blocker
- **WHEN** consequence resolve processes the request
- **THEN** it creates a downstream `PushRequest` for a ready tick
- **AND** it does not recursively resolve the downstream push inside the current request

#### Scenario: Downstream push uses standard behavior pipeline
- **GIVEN** a downstream `PushRequest` reaches its ready tick
- **WHEN** request gate and following behavior stages run
- **THEN** it is processed as a standard `BehaviorRequest`
- **AND** it must pass through resolver, claim arbitration, consequence resolve, plan arbitration, commit, and result lifecycle before writing any authoritative facts

#### Scenario: No independent motion queue is introduced
- **WHEN** ready-tick push propagation is implemented
- **THEN** it does not introduce an independent Motion layer
- **AND** it does not introduce an EventBus
- **AND** it does not provide a commit bypass for downstream push movement
- **AND** it does not introduce a request holding path separate from `BehaviorRequest`

### Requirement: Move Request Consequence
Move requests SHALL resolve one-step grid movement or create a ready-tick downstream push request when blocked by a pushable target.

#### Scenario: Move into empty cell creates displacement plan
- **GIVEN** an accepted move request has a direction input
- **AND** the resolved actor or body target cells are empty of external blockers
- **WHEN** move consequence resolve runs
- **THEN** it creates a grid displacement consequence plan for the current request
- **AND** the displacement plan declares write, occupancy, and move-target conflict keys

#### Scenario: Move into non-pushable blocker is blocked
- **GIVEN** an accepted move request targets a cell occupied by an available external blocker
- **AND** the blocker is not a push entry
- **WHEN** move consequence resolve runs
- **THEN** no displacement plan is created for that move request
- **AND** the move request is marked terminal with blocked result semantics
- **AND** no downstream push request is created

#### Scenario: Move into pushable blocker creates downstream push
- **GIVEN** an accepted move request targets a cell occupied by an available pushable blocker
- **WHEN** move consequence resolve runs
- **THEN** it creates a downstream push request for that blocker or its resolved push subject
- **AND** the current move request is marked terminal as succeeded with `PushRequestCreated` detail or equivalent succeeded outcome
- **AND** the current move request does not wait for the downstream push result

### Requirement: Push Request Consequence
Push requests SHALL resolve one-step grid movement for their push subject and may schedule the next push request when blocked by another pushable target.

#### Scenario: Push into empty cell creates displacement plan
- **GIVEN** an accepted push request has a direction input
- **AND** the resolved push subject target cells are empty of external blockers
- **WHEN** push consequence resolve runs
- **THEN** it creates a grid displacement consequence plan for the current push request
- **AND** commit may later write `GridPosition` only from the accepted plan

#### Scenario: Push into non-pushable blocker is blocked
- **GIVEN** an accepted push request targets a cell occupied by an available external blocker
- **AND** the blocker is not a push entry
- **WHEN** push consequence resolve runs
- **THEN** no displacement plan is created for that push request
- **AND** the push request is marked terminal with blocked result semantics

#### Scenario: Push into pushable blocker creates next push
- **GIVEN** an accepted push request targets a cell occupied by an available pushable blocker
- **WHEN** push consequence resolve runs
- **THEN** it creates a next downstream push request
- **AND** the current push request does not wait for that downstream push result
- **AND** already completed upstream requests are not rolled back if the downstream request later fails

### Requirement: Downstream Push Request Timing
Downstream push requests SHALL be standard `BehaviorRequest` entities with an explicit ready tick and SHALL be re-evaluated against the authority facts that exist when the request runs.

#### Scenario: Downstream push waits until ready tick
- **GIVEN** a downstream push request is created with ready tick T
- **WHEN** behavior service stages run before T
- **THEN** request gate prevents the downstream push request from entering declaration, resolver, claim, consequence, plan, and commit stages

#### Scenario: Downstream push re-reads current facts
- **GIVEN** a downstream push request was created at tick N
- **AND** its target or target cell changed before the ready tick
- **WHEN** the downstream push request is processed
- **THEN** resolver and consequence resolve use the current authority facts
- **AND** they do not rely on cached blocker or position data from tick N

#### Scenario: Default cost is one tick
- **GIVEN** move or push consequence resolve schedules a downstream push request in v1
- **WHEN** no explicit push cost configuration exists
- **THEN** the downstream request ready tick is current tick plus one

### Requirement: Downstream Push Request Deduplication
Ready-tick push propagation SHALL deduplicate equivalent downstream push requests without performing vector composition.

#### Scenario: Equivalent downstream push is deduplicated
- **GIVEN** multiple equivalent downstream push creation attempts target the same ready tick, request type, push subject or entry, direction, and source kind
- **WHEN** consequence resolve schedules downstream push requests
- **THEN** only one representative downstream push request is created
- **AND** non-authoritative causality samples may record the merged sources

#### Scenario: Deduplication does not change motion
- **GIVEN** equivalent downstream push creation attempts are deduplicated
- **WHEN** the representative push request is processed
- **THEN** deduplication does not increase movement distance
- **AND** it does not change direction
- **AND** it does not bypass claim arbitration or plan arbitration

#### Scenario: Opposing push is not composed in v1
- **GIVEN** two downstream push creation attempts target the same subject with opposing directions
- **WHEN** v1 deduplication runs
- **THEN** they are not reduced to a zero vector by a push-vector composition rule
- **AND** any conflict is handled by ordinary request, claim, consequence, or plan arbitration behavior

### Requirement: Move Push Uses Domain Facts
Move / Push v1 SHALL read pushability and grid occupancy as domain facts while keeping move / push business rules in Service / Behavior.

#### Scenario: Pushability is a domain fact
- **GIVEN** a blocker has the approved pushable fact such as `PushableTag`
- **WHEN** move or push consequence resolve evaluates a blocked target cell
- **THEN** it may treat that blocker as a push entry
- **AND** it does not make Grid or Relation modules decide push behavior

#### Scenario: Movement rules stay in Service Behavior
- **WHEN** move / push business logic determines blocked, downstream-request, or plan outcomes
- **THEN** that logic lives in Service / Behavior consequence or request stages
- **AND** Domain Grid remains responsible only for grid facts and spatial index data
- **AND** Commit remains responsible for authoritative `GridPosition` writes

### Requirement: Data Oriented Move Push Implementation
Move / Push v1 SHALL express cross-tick behavior through ECS data components and existing behavior stage systems rather than through object-oriented controller calls or hidden queues.

#### Scenario: Cross tick push is data driven
- **GIVEN** move or push consequence resolve needs to produce downstream push
- **WHEN** it schedules the downstream work
- **THEN** it creates a standard `BehaviorRequest` with data components for request type, ready tick, direction, source, causality, and dedupe identity
- **AND** no controller method directly invokes downstream push resolution

#### Scenario: Stage systems consume data
- **GIVEN** a downstream push request exists
- **WHEN** behavior service stages run
- **THEN** request gate, declaration, resolver, claim, consequence, plan arbitration, commit, and result lifecycle systems consume explicit ECS components
- **AND** they do not read hidden singleton queues or object-local pending state for push propagation


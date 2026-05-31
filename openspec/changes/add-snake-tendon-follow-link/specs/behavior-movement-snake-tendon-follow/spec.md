## ADDED Requirements

### Requirement: Snake Tendon Directed Follow Movement
Snake tendon follow SHALL be a Movement module that reads directed `SnakeTendonEdgeTag` graph edges and current tick movement contributions to make each follower move into its leader's previous grid cell for ordinary adjacent head-led chain movement. It MUST NOT write relation, grid, behavior result, consequence plan, or presentation authority facts.

#### Scenario: Follower moves into leader previous cell
- **GIVEN** `GraphEdge.EndpointA = A` and `GraphEdge.EndpointB = B` has `SnakeTendonEdgeTag`
- **AND** A is at `(0,0)` and B is at `(-1,0)`
- **AND** current tick movement contribution proposes A moves to `(1,0)`
- **WHEN** Snake Tendon Follow evaluates before the Movement Reducer
- **THEN** it emits a movement contribution for B toward `(0,0)`
- **AND** the contribution keeps the same root request causality as A's movement
- **AND** it does not write `GridPosition` directly

#### Scenario: Follower already occupies target cell
- **GIVEN** `GraphEdge.EndpointA = A` and `GraphEdge.EndpointB = B` has `SnakeTendonEdgeTag`
- **AND** A is at `(0,0)` and B is already at `(0,0)`
- **AND** current tick movement contribution proposes A moves to `(1,0)`
- **WHEN** Snake Tendon Follow evaluates
- **THEN** it does not emit a correction for B

### Requirement: Snake Tendon Chain Propagation
Snake tendon follow SHALL support chain propagation within a bounded deterministic budget so ordinary graph edges can compose snake bodies without hardcoding a Snake entity.

#### Scenario: Two segment chain follows previous cells
- **GIVEN** A, B, and C are connected by `SnakeTendonEdgeTag` edges A->B and B->C
- **AND** A moves one cardinal cell during the current tick
- **WHEN** Snake Tendon Follow evaluates
- **THEN** B receives a contribution toward A's previous cell
- **AND** C receives a contribution toward B's previous cell
- **AND** both contributions enter the normal Movement Reducer path

#### Scenario: Cycle does not loop forever
- **GIVEN** `SnakeTendonEdgeTag` edges form a cycle
- **WHEN** Snake Tendon Follow evaluates
- **THEN** evaluation terminates within its fixed budget
- **AND** related movement is marked unresolved or terminal
- **AND** no partial correction is emitted after the unresolved decision

### Requirement: Snake Tendon Cohesive External Movement
Snake tendon follow SHALL keep a snake tendon connected component cohesive under external movement applied to any non-head segment. The system SHALL express cohesion by generating normal movement contributions for the other movable bodies in the connected component, not by creating a Snake entity, rewriting graph facts, or bypassing reducer / solve / plan / commit.

#### Scenario: External movement on a middle segment shifts the whole connected component
- **GIVEN** A, B, and C are connected by `SnakeTendonEdgeTag` edges A->B and B->C
- **AND** B receives a current tick movement contribution from an external push or debug move
- **WHEN** Snake Tendon Follow evaluates before the Movement Reducer
- **THEN** A and C receive movement contributions in the same direction as B
- **AND** A, B, and C enter the normal Movement Reducer path as one related request
- **AND** no segment is left behind by the snake tendon relationship

#### Scenario: Separated component remains movable as a cohesive component
- **GIVEN** A->B has `SnakeTendonEdgeTag`
- **AND** A and B are already more than one cardinal cell apart
- **WHEN** either endpoint receives a current tick movement contribution
- **THEN** Snake Tendon Follow shifts the connected component in the same direction
- **AND** it does not terminal the request only because the pre-existing distance is larger than one cell

#### Scenario: Cohesive movement blocked by obstacle does not partially commit
- **GIVEN** A, B, and C are connected by snake tendon edges
- **AND** an external movement on B would shift the component
- **AND** one shifted target cell is blocked
- **WHEN** the tick completes
- **THEN** the related movement request is blocked or failed together
- **AND** no subset of A, B, or C commits alone

#### Scenario: Existing same-direction inputs are not duplicated
- **GIVEN** A->B has `SnakeTendonEdgeTag`
- **AND** A and B already have current tick movement contributions in the same direction from the same related request
- **WHEN** Snake Tendon Follow evaluates the cohesive component
- **THEN** it does not add duplicate snake tendon contributions for A or B
- **AND** downstream movement strength is not inflated by the relation material

### Requirement: Snake Tendon Movement Boundary
Snake tendon follow SHALL remain a Movement producer only. It SHALL NOT create, destroy, retag, or mutate `GraphEdge` / `SnakeTendonEdgeTag`, SHALL NOT write `GridPosition`, and SHALL NOT bypass Movement Reducer, Plan, Arbitration, Commit, or Result lifecycle.

#### Scenario: System writes only movement outputs
- **WHEN** Snake Tendon Follow processes current tick inputs
- **THEN** any movement intent is expressed as `BehaviorMovementContribution`
- **AND** final position authority remains with the existing movement commit path
- **AND** relation authority remains with Graph lifecycle

#### Scenario: Blocked follower prevents partial submit
- **GIVEN** A->B has `SnakeTendonEdgeTag`
- **AND** A moves in the current tick
- **AND** B's required follow target is blocked by the downstream movement solve
- **WHEN** the tick completes
- **THEN** the related movement set is blocked or failed together
- **AND** A does not commit alone while B stays behind

## MODIFIED Requirements
### Requirement: Runtime World Editor Uses Approved Boundaries
Runtime World Editor SHALL submit destructive actions through approved lifecycle chains, submit behavior actions through standard behavior requests, submit tick actions through `TickDriverRequest`, keep debug fixture writes development-only, and avoid creating unapproved formal gameplay, relation, or presentation paths.

#### Scenario: Debug marker does not change formal processing path
- **GIVEN** an editing action carries a debug source or fixture marker
- **WHEN** the action is processed by an existing formal system
- **THEN** it still uses the same approved ECS systems as non-debug actions of that type
- **AND** the debug marker is only used for filtering, display, cleanup, source tracing, or permission gating

#### Scenario: Editor creates only approved Move Push debug fixture facts
- **WHEN** Runtime World Editor creates `Actor`, `PushBox`, or `Wall`
- **THEN** it may write the minimal development-only grid facts and rigid body membership needed for Move / Push debugging
- **AND** this fixture setup is not a formal tile system, GE system, MovementPermission system, or independent motion path

#### Scenario: Editor does not create unapproved formal result paths
- **WHEN** Runtime World Editor submits a destroy, behavior, tick, or presentation-related action
- **THEN** it does not directly write `PendingDestroy`
- **AND** it does not directly write `GridPosition` as a behavior movement result
- **AND** it does not directly create presentation entities or GameObject proxies
- **AND** it does not create a second formal movement system

### Requirement: Runtime World Editor Palette
Runtime World Editor SHALL provide a minimal Move / Push debug palette for placing `Actor`, `PushBox`, and `Wall` fixture entities.

#### Scenario: Palette places Move Push debug fixture kinds
- **WHEN** the user selects `Actor`, `PushBox`, or `Wall` and clicks a grid cell
- **THEN** the editor creates a Development-only debug fixture entity with `GridPosition`, `GridPresenceTag`, `GridBlockerTag`, `StableEntityId`, `RuntimeDebugFixtureTag`, `RuntimeWorldEditorEntityMetadata`, and rigid body membership
- **AND** `PushBox` additionally has `PushableTag`
- **AND** `Actor` and `Wall` do not have `PushableTag`

#### Scenario: PushBox is visible to grid blockers before pushability
- **WHEN** Runtime World Editor creates a `PushBox`
- **THEN** the entity has `GridBlockerTag`
- **AND** the entity has `PushableTag`
- **AND** Move / Push business logic can discover it through the existing grid blocker query before deciding whether it is pushable

#### Scenario: Old Ball layout entries load as PushBox
- **GIVEN** a saved layout contains an entry with kind `Ball`
- **WHEN** Runtime World Editor places the layout
- **THEN** the entry is created as a `PushBox`
- **AND** new saved layouts use `PushBox` as the kind name

#### Scenario: Palette entity is visible through existing presentation data
- **WHEN** a palette fixture is created
- **THEN** it has debug node view data on the source entity
- **AND** Runtime World Editor does not create a separate GameObject proxy path

### Requirement: Runtime World Editor Inspection
Runtime World Editor SHALL expose read-only inspection of selected layout entities, current world grid snapshots, and recent Move / Push request state.

#### Scenario: Selected entity inspection shows Move Push facts
- **GIVEN** an entity is selected
- **WHEN** the editor draws selected entity details
- **THEN** it can show entity id, fixture kind, `GridPosition`, `GridBlockerTag`, `PushableTag`, `BodyMemberOwner<RigidBodyScopeTag>`, stable id, and temporary effect metadata
- **AND** it does not add, remove, or modify those facts

#### Scenario: Request inspection shows recent Move Push state
- **WHEN** the editor draws Move / Push request inspection
- **THEN** it can show the latest MoveRequest and PushRequest target, direction, ready tick, waiting state, terminal result, and terminal reason
- **AND** inspection does not write behavior, grid, body, tick, or presentation facts

#### Scenario: World snapshot lists current grid entities
- **WHEN** the editor draws its world snapshot section
- **THEN** it can list current usable grid entities and their layout metadata
- **AND** this list is read from the active ECS world each draw rather than maintained as authority state

## ADDED Requirements
### Requirement: Runtime World Editor Move Push Controls
Runtime World Editor SHALL provide the minimal controls needed to manually verify Move / Push v1 through the approved behavior and tick pipelines.

#### Scenario: Move selected creates standard request
- **GIVEN** an `Actor` fixture is selected
- **WHEN** the user clicks `Move Right`, `Move Left`, `Move Up`, or `Move Down`
- **THEN** the editor creates one standard `BehaviorRequest(Move)` with `Actor`, `Target`, `CreatedTick`, request id, priority, and `MoveDirection`
- **AND** the editor does not directly change `GridPosition`

#### Scenario: Full Tick creates full pipeline driver request
- **WHEN** the user clicks `Full Tick`
- **THEN** the editor creates `TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)`
- **AND** it does not directly write `SimulationTick` or `TickPipelineEvent`

#### Scenario: Presentation and cleanup ticks stay on TickPipeline
- **WHEN** the user clicks `Presentation Tick`
- **THEN** the editor creates `TickDriverRequest(ActiveGameplay | AdvanceSimulation)`
- **WHEN** the user clicks `Cleanup Tick`
- **THEN** the editor creates `TickDriverRequest(Cleanup)`
- **AND** normal tick systems decide how the pipeline runs

### Requirement: Runtime World Editor Move Push Manual Verification
Runtime World Editor SHALL be the manual verification entry for Move / Push debug playtest scenes.

#### Scenario: PushBox verification keeps v1 ready tick semantics
- **GIVEN** the debug scene contains `Actor(0,0)` and `PushBox(1,0)`
- **WHEN** the user selects Actor, clicks `Move Right`, and runs one `Full Tick`
- **THEN** the source MoveRequest reaches terminal result `PushRequestCreated`
- **AND** a PushRequest is visible in inspection
- **AND** Actor and PushBox remain at their original cells
- **WHEN** the user runs the second `Full Tick`
- **THEN** PushBox moves from `(1,0)` to `(2,0)`
- **AND** Actor remains at `(0,0)` in current v1 semantics

#### Scenario: Wall and empty move verification use same entry
- **GIVEN** the debug scene contains `Actor(0,0)`
- **WHEN** `Wall(1,0)` is placed and Actor moves right through `Full Tick`
- **THEN** the MoveRequest is blocked
- **WHEN** the front cell is empty and Actor moves right through `Full Tick`
- **THEN** Actor moves to `(1,0)` through the standard behavior commit path

## MODIFIED Requirements

### Requirement: Runtime World Editor Palette

Runtime World Editor SHALL provide a minimal Move / Push debug palette for placing `Actor`, `PushBox`, and `Wall` fixture entities. PushBox may still use legacy pushability compatibility data during migration, but this compatibility data SHALL be owned by the Movement semantic boundary rather than by a generic Ability component box.

#### Scenario: Palette places Move Push debug fixture kinds
- **WHEN** the user selects `Actor`, `PushBox`, or `Wall` and clicks a grid cell
- **THEN** the editor creates a Development-only debug fixture entity with `GridPosition`, `GridPresenceTag`, `GridBlockerTag`, `StableEntityId`, `RuntimeDebugFixtureTag`, `RuntimeWorldEditorEntityMetadata`, and rigid body membership
- **AND** `PushBox` additionally has the approved legacy pushability compatibility fact during migration
- **AND** `Actor` and `Wall` do not have that legacy pushability compatibility fact
- **AND** the fixture is declared as a `RigidBodyScopeTag` source through Relation Protocol rather than direct `BodySourceTag<RigidBodyScopeTag>` writes

#### Scenario: PushBox is visible to grid blockers before pushability
- **WHEN** Runtime World Editor creates a `PushBox`
- **THEN** the entity has `GridBlockerTag`
- **AND** the entity has the approved legacy pushability compatibility fact
- **AND** Move / Push business logic can discover it through the existing grid blocker query before deciding whether it is pushable through Movement semantic query

#### Scenario: Old Ball layout entries load as PushBox
- **GIVEN** a saved layout contains an entry with kind `Ball`
- **WHEN** Runtime World Editor places the layout
- **THEN** the entry is created as a `PushBox`
- **AND** new saved layouts use `PushBox` as the kind name

#### Scenario: Palette entity is visible through existing presentation data
- **WHEN** a palette fixture is created
- **THEN** it has debug node view data on the source entity
- **AND** Runtime World Editor does not create a separate GameObject proxy path

### Requirement: Runtime World Editor Player Control Source

Runtime World Editor debug setup SHALL provide minimal player control sources for Move / Push testing by assigning `PlayerControllerBodySource` or its renamed equivalent to debug input control entities, without turning player control into a formal Relation Body membership fact or formal Ability runtime. Each marked Actor MAY have its own player control source so the debug keyboard bridge can move multiple marked Actors from one input.

#### Scenario: Setup assigns player controller body source
- **WHEN** Move / Push debug setup creates or repairs the debug scene
- **THEN** a debug input control entity or equivalent debug control data has `PlayerControllerBodySource` or its renamed equivalent
- **AND** the source field points at a movable Actor created for the playtest
- **AND** the setup does not write movement results

#### Scenario: Runtime editor keeps source separate from body membership
- **WHEN** Runtime World Editor creates or updates `PlayerControllerBodySource` or its renamed equivalent
- **THEN** it does not use that component as a Relation Body source
- **AND** any debug fixture body source declaration is driven by the selected `Actor` fixture itself through Relation Protocol
- **AND** it does not create a new Relation Body lifecycle path

#### Scenario: Runtime editor repairs selected debug actor fixture
- **GIVEN** a selected Runtime World Editor `Actor` debug fixture has `GridPosition` and `RuntimeWorldEditorEntityMetadata` but is missing `BodyMemberOwner<RigidBodyScopeTag>`
- **WHEN** the user sets that Actor as the player control source
- **THEN** Runtime World Editor repairs the Actor's minimal debug rigid body membership
- **AND** the debug input source points at that Actor
- **AND** Move buttons can create standard `BehaviorRequest(Move)` through the existing Move / Push path

#### Scenario: Runtime editor marks multiple player controlled Actors
- **GIVEN** two different Runtime World Editor `Actor` debug fixtures exist
- **WHEN** the user sets both Actors as player control sources
- **THEN** each Actor has a debug player control source pointing at it
- **AND** setting the second Actor does not redirect or remove the first Actor's player control source
- **AND** setting the same Actor again does not create a duplicate source for that Actor

#### Scenario: Player control source remains debug scoped
- **GIVEN** Runtime World Editor is unavailable in ordinary release builds
- **WHEN** player control source support is compiled
- **THEN** debug creation and selection helpers remain Editor / Development Build scoped
- **AND** formal Move / Push behavior still enters through standard `BehaviorRequest(Move)`

### Requirement: Runtime World Editor Move Push Controls

Runtime World Editor SHALL provide the minimal controls needed to manually verify Move / Push v1 through the approved behavior and tick pipelines. Direction input SHALL be stored as MovePush request input data rather than generic Ability data.

#### Scenario: Move selected creates standard request
- **GIVEN** an `Actor` fixture is selected
- **WHEN** the user clicks `Move Right`, `Move Left`, `Move Up`, or `Move Down`
- **THEN** the editor creates one standard `BehaviorRequest(Move)` with `Actor`, `Target`, `CreatedTick`, request id, priority, and MovePush-owned direction input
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

# runtime-world-editor Specification

## Purpose
TBD - created by archiving change add-runtime-world-editor. Update Purpose after archive.
## Requirements
### Requirement: Runtime World Editor Availability
Runtime World Editor SHALL provide an Editor / Development Build only runtime editing surface for Play Mode world layout editing and inspection.

#### Scenario: Editor is available in debug contexts
- **GIVEN** the project is running in Unity Editor or Development Build
- **WHEN** the debug scene is in Play Mode
- **THEN** Runtime World Editor can be opened
- **AND** it can inspect the active ECS world

#### Scenario: Editor is unavailable in ordinary release builds
- **GIVEN** the project is compiled as a non-development release build
- **WHEN** runtime code is compiled or started
- **THEN** Runtime World Editor UI and write entry points are not enabled

### Requirement: Runtime World Editor Uses Approved Boundaries
Runtime World Editor SHALL submit destructive actions through approved lifecycle chains, submit behavior actions through standard behavior requests, submit tick actions through `TickDriverRequest`, keep debug fixture writes development-only, and avoid creating unapproved formal gameplay, relation, or presentation paths.

#### Scenario: Debug marker does not change formal processing path
- **GIVEN** an editing action carries a debug source or fixture marker
- **WHEN** the action is processed by an existing formal system
- **THEN** it still uses the same approved ECS systems as non-debug actions of that type
- **AND** the debug marker is only used for filtering, display, cleanup, source tracing, or permission gating

#### Scenario: Editor creates only approved Move Push debug fixture facts
- **WHEN** Runtime World Editor creates `Actor`, `PushBox`, or `Wall`
- **THEN** it may write the minimal development-only grid facts and temporary rigid body membership needed for immediate Move / Push debugging
- **AND** it submits `BodySourceDeclareRequest<RigidBodyScopeTag>` through Relation Protocol for that fixture
- **AND** it requests an `ActiveGameplay` tick through `TickDriverRequest` so existing Body lifecycle and grid spatial index systems refresh derived facts
- **AND** this fixture setup is not a formal tile system, GE system, MovementPermission system, or independent motion path

#### Scenario: Editor does not create unapproved formal result paths
- **WHEN** Runtime World Editor submits a destroy, behavior, tick, or presentation-related action
- **THEN** it does not directly write `PendingDestroy`
- **AND** it does not directly write `GridPosition` as a behavior movement result
- **AND** it does not directly create presentation entities or GameObject proxies
- **AND** it does not create a second formal movement system

### Requirement: Runtime World Editor IMGUI First Stage
Runtime World Editor first stage SHALL use Unity IMGUI while keeping tool state and layout helpers separable for later UGUI or UI Toolkit migration.

#### Scenario: First stage renders through IMGUI
- **WHEN** Runtime World Editor is open in first stage
- **THEN** the editing panel is rendered through Unity IMGUI
- **AND** it does not require a third-party UI package

#### Scenario: Tool state can outlive IMGUI rendering
- **WHEN** future UI migration happens
- **THEN** current slot, palette kind, hover cell, selection set, loaded layout, latest result, and layout helpers can be reused without changing ECS write boundaries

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

### Requirement: Runtime World Editor Grid Coordinate Contract
Runtime World Editor SHALL default to the current project's XZ presentation plane while retaining explicit XY helper support for old DG comparison.

#### Scenario: Default editor plane matches presentation
- **GIVEN** `PresentationMaterializationSystem` maps `GridPosition(x, y)` to world `(x, 0, y)`
- **WHEN** Runtime World Editor converts between world and grid coordinates by default
- **THEN** it uses the XZ grid plane
- **AND** ghost preview, hit testing, and placed entities align with visible node positions

#### Scenario: Legacy XY helper remains explicit
- **WHEN** tests or migration helpers request the XY grid plane with a cell size
- **THEN** coordinate helpers can map old DG-style XY coordinates
- **AND** this does not replace the default XZ path

### Requirement: Runtime World Editor Debug Scene Camera
The debug playtest scene SHALL use an orthographic top-down camera aligned to the editor's XZ grid plane, preserving old DG's board-like editing feel without changing DG_Entity presentation coordinates.

#### Scenario: Setup configures camera for board editing
- **WHEN** the debug setup menu configures `MovePushDebug`
- **THEN** the main camera is orthographic
- **AND** it looks down onto the XZ grid plane
- **AND** Runtime World Editor on the debug console uses `GridPlane = XZ`

### Requirement: Runtime World Editor Selection
Runtime World Editor SHALL support mouse hover, single selection, rectangular box selection, batch selection, keyboard modifiers, and selection clearing as UI state.

#### Scenario: Hover is UI-only
- **WHEN** the pointer moves over the world grid
- **THEN** the editor can display the hovered cell and ghost preview
- **AND** no Domain, Service, or Presentation facts are written by hover

#### Scenario: UI panel blocks world picking
- **GIVEN** the pointer is over the Runtime World Editor IMGUI window or context menu
- **WHEN** the user clicks
- **THEN** the click is not interpreted as a world placement or selection action

#### Scenario: Single selection reads ECS state
- **GIVEN** the user clicks a grid cell containing an entity
- **WHEN** the editor selects that entity
- **THEN** the selected entity is tracked in editor UI state
- **AND** selected entity details are read from current ECS state

#### Scenario: Rectangular selection selects matching entities
- **GIVEN** the user drags a rectangle over grid cells
- **WHEN** the user releases the drag
- **THEN** all matching current grid entities in the rectangle can be added to the selection set
- **AND** the selection set remains UI state, not Domain authority

### Requirement: Runtime World Editor Keyboard And Tool Modes
Runtime World Editor SHALL support keyboard shortcuts for switching core editing tools, rotating palette direction, and cancelling transient interactions.

#### Scenario: Keyboard switches tools
- **WHEN** the user presses a configured tool shortcut
- **THEN** the current slot changes to the matching mode
- **AND** the panel displays the current slot and palette kind

#### Scenario: Cancel clears transient interaction
- **WHEN** the user presses cancel during box selection, context menu, drag, or placement preview
- **THEN** the transient interaction is cancelled
- **AND** selected world facts are not modified

### Requirement: Runtime World Editor Copy And Debug Fixture Move
Runtime World Editor SHALL support copy and move operations for debug layout fixtures without presenting them as formal gameplay movement.

#### Scenario: Copy recreates selected fixture kinds at target anchor
- **GIVEN** one or more Runtime World Editor fixture entities are selected
- **WHEN** the user copies the selection to a target anchor cell
- **THEN** the editor creates new Development-only debug fixture entities with matching kind, offset, and direction
- **AND** for each `GameplayEffectSpecId` that was active on the source entity, the editor submits a `GameplayEffectApplyRequest` targeting the new entity through the same approved gameplay effect apply entry used by direct apply

#### Scenario: Move only affects debug fixtures
- **GIVEN** a selection contains entities
- **WHEN** the user moves the selection to a target anchor cell
- **THEN** only entities with `RuntimeDebugFixtureTag` may have `GridPosition` updated by the editor
- **AND** the operation is treated as Development-only layout editing, not formal behavior movement

### Requirement: Runtime World Editor Delete
Runtime World Editor SHALL route delete actions through existing debug destroy and EntityLifecycle boundaries.

#### Scenario: Batch delete requests lifecycle destruction
- **GIVEN** multiple usable entities are selected
- **WHEN** the user requests deletion
- **THEN** the editor creates approved debug destroy requests for selected targets
- **AND** destruction is still routed through EntityLifecycle and DeferredDestroy
- **AND** the editor does not directly destroy target entities

### Requirement: Runtime World Editor Layout Documents
Runtime World Editor SHALL save, load, and place debug layout descriptions, and saved layout data SHALL describe fixture input plus the set of authoritative `GameplayEffectSpecId` currently active on each fixture, rather than current world authority state.

#### Scenario: Saved layout records fixture input and active gameplay effect spec ids
- **GIVEN** one or more debug fixture entities are selected
- **WHEN** the user saves a layout
- **THEN** the layout document records each entry's fixture kind, relative offset, direction, and the set of `GameplayEffectSpecId` that are currently active on that entity through `ActiveGameplayEffect`
- **AND** it does not record gameplay effect kind enum aliases
- **AND** it does not record port direction strings as a primary representation
- **AND** it does not replace Domain facts
- **AND** it does not replace Service request state
- **AND** it does not replace Presentation state

#### Scenario: Loaded layout previews and places at hover cell
- **GIVEN** a saved layout document exists
- **WHEN** the user loads it
- **THEN** the editor can preview the layout as ghost cells at the hover cell
- **AND** placing the layout creates Development-only debug fixture entities at the requested offsets
- **AND** for each recorded `GameplayEffectSpecId` on a layout entry, the editor submits a `GameplayEffectApplyRequest` against the placed entity through the same approved gameplay effect apply entry used by direct apply

#### Scenario: Loaded layout tolerates legacy port direction fields
- **GIVEN** a saved layout entry was produced before this change and only contains `EffectKind = "TemporaryPort"` plus a `PortDirection` string or a `PortDirections` list
- **WHEN** Runtime World Editor loads the layout
- **THEN** it maps the legacy port direction fields to the corresponding directional port `GameplayEffectSpecId` values and treats them as if they had been recorded in `ActiveSpecIds`
- **AND** it does not require the layout file to be re-saved before placing

#### Scenario: Loaded layout skips unregistered spec ids without failing placement
- **GIVEN** a saved layout entry contains a `GameplayEffectSpecId` that is not registered in `GameplayEffectStaticSpecRegistry`
- **WHEN** Runtime World Editor places the layout
- **THEN** the fixture entity is still created with kind, offset, and direction
- **AND** no `GameplayEffectApplyRequest` is submitted for the unregistered spec id
- **AND** the editor records a diagnostic note about the skipped spec id

### Requirement: Runtime World Editor Inspection
Runtime World Editor SHALL expose read-only inspection of selected layout entities, current world grid snapshots, and recent Move / Push request state.

#### Scenario: Selected entity inspection shows Move Push facts
- **GIVEN** an entity is selected
- **WHEN** the editor draws selected entity details
- **THEN** it can show entity id, fixture kind, `GridPosition`, `GridBlockerTag`, `PushableTag`, `BodyMemberOwner<RigidBodyScopeTag>`, stable id, and the list of `GameplayEffectSpecId` currently active on the entity through `ActiveGameplayEffect`
- **AND** it does not add, remove, or modify those facts

#### Scenario: Request inspection shows recent Move Push state
- **WHEN** the editor draws Move / Push request inspection
- **THEN** it can show the latest MoveRequest and PushRequest target, direction, ready tick, waiting state, terminal result, and terminal reason
- **AND** inspection does not write behavior, grid, body, tick, or presentation facts

#### Scenario: World snapshot lists current grid entities
- **WHEN** the editor draws its world snapshot section
- **THEN** it can list current usable grid entities and their fixture kind plus active gameplay effect spec ids
- **AND** this list is read from the active ECS world each draw rather than maintained as authority state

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

### Requirement: Runtime World Editor Debug PlayerControl Reuse
Runtime World Editor SHALL remain the manual layout and inspection entry for Move / Push debug playtest scenes, and Debug PlayerControl MAY reuse the entities it places to provide keyboard-driven configured behavior verification.

#### Scenario: Keyboard verification reuses placed Actor
- **GIVEN** Runtime World Editor has placed a usable `Actor`
- **AND** Debug PlayerControl is present in the same debug scene
- **WHEN** the user presses a configured movement key
- **THEN** the PlayerControl targets that Actor by creating a configured `尝试移动` behavior start
- **AND** Runtime World Editor can still inspect the resulting behavior runtime, Move request, and Move / Push request state

### Requirement: Runtime World Editor Move Push Controls

Runtime World Editor SHALL provide the minimal controls needed to manually verify Move / Push v1 through the approved behavior and tick pipelines. Direction input SHALL be stored as runtime MovePush input for the configured `尝试移动` behavior start, not as static behavior configuration and not as generic Ability data.

#### Scenario: Move command binding comes from static config
- **GIVEN** the generated static command binding catalog contains `调试移动`
- **WHEN** Runtime World Editor submits a move command
- **THEN** the editor resolves the configured behavior definition, runtime input slot, request type, and target binding from the generated command binding catalog
- **AND** the editor does not hardcode the `尝试移动` definition id or `移动请求` request id at the user-facing Move entry
- **AND** the command binding does not store the concrete direction value or runtime target entity

#### Scenario: Move selected starts configured behavior
- **GIVEN** an `Actor` fixture is selected
- **WHEN** the user clicks `Move Right`, `Move Left`, `Move Up`, or `Move Down`
- **THEN** the editor creates one `BehaviorStartRequest` for the configured `尝试移动` behavior definition
- **AND** the start request carries the selected actor and the chosen direction as runtime data
- **AND** the editor does not directly create `BehaviorRequest(Move)`
- **AND** the editor does not directly change `GridPosition`

#### Scenario: Configured behavior emits inspectable move request
- **GIVEN** Runtime World Editor has submitted a configured move behavior start
- **WHEN** the behavior VM advances during a full behavior tick
- **THEN** the configured behavior emits a standard `BehaviorRequest(Move)` with `Actor`, `Target`, `CreatedTick`, request id, priority, and MovePush-owned direction input
- **AND** Runtime World Editor can inspect the resulting Move request state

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

### Requirement: Runtime World Editor Applies Port GE

Runtime World Editor SHALL provide a debug-only entry for applying directional port Gameplay Effects to selected debug fixtures without directly creating relation or body authority facts.

#### Scenario: Editor applies selected port GE
- **GIVEN** a Runtime World Editor debug fixture is selected
- **WHEN** the user applies a directional port such as Right, Down, Left, or Up
- **THEN** the editor creates a `GameplayEffectApplyRequest` targeting the selected fixture
- **AND** the request references the matching directional port GE spec id
- **AND** the editor requests or merges an ActiveGameplay tick

#### Scenario: Editor does not directly connect ports
- **WHEN** the user applies a port through Runtime World Editor
- **THEN** the editor does not create `GraphCreateRequest`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write `GridPosition` as a movement result

#### Scenario: Editor inspection shows port chain facts
- **GIVEN** a selected fixture has GE owned port tags or hard graph edges
- **WHEN** Runtime World Editor draws selected entity details
- **THEN** it can display the owned port tag directions and current hard edge summary
- **AND** inspection does not add, remove, or modify those facts


## ADDED Requirements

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
Runtime World Editor SHALL submit destructive actions through approved lifecycle chains, keep debug fixture writes development-only, and avoid creating unapproved formal gameplay, relation, or presentation paths.

#### Scenario: Debug marker does not change formal processing path
- **GIVEN** an editing action carries a debug source or fixture marker
- **WHEN** the action is processed by an existing formal system
- **THEN** it still uses the same approved ECS systems as non-debug actions of that type
- **AND** the debug marker is only used for filtering, display, cleanup, source tracing, or permission gating

#### Scenario: Editor does not create unapproved formal result paths
- **WHEN** Runtime World Editor submits a destroy, relation, behavior, or formal presentation-related action
- **THEN** it does not directly write `PendingDestroy`
- **AND** it does not directly write `TreeChild`, `GraphEdge`, or `BodyMember` as an editing result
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
Runtime World Editor SHALL provide an old-DG-style debug palette for placing layout fixture entities.

#### Scenario: Palette places known debug fixture kinds
- **WHEN** the user selects Blocker, Ball, Conveyor, PortConnector, or RotatePivot and clicks a grid cell
- **THEN** the editor creates a Development-only debug fixture entity with `GridPosition`, `GridPresenceTag`, `StableEntityId`, `RuntimeDebugFixtureTag`, and `RuntimeWorldEditorEntityMetadata`
- **AND** fixture tags and metadata match the selected palette kind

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
- **THEN** the editor creates new Development-only debug fixture entities with matching kind, offset, direction, and temporary effect metadata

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
Runtime World Editor SHALL save, load, and place debug layout descriptions, and saved layout data SHALL describe fixture input rather than current world authority state.

#### Scenario: Saved layout records fixture input
- **GIVEN** one or more debug fixture entities are selected
- **WHEN** the user saves a layout
- **THEN** the layout document records fixture kind, relative offset, direction, temporary effect kind, and port direction
- **AND** it does not replace Domain facts
- **AND** it does not replace Service request state
- **AND** it does not replace Presentation state

#### Scenario: Loaded layout previews and places at hover cell
- **GIVEN** a saved layout document exists
- **WHEN** the user loads it
- **THEN** the editor can preview the layout as ghost cells at the hover cell
- **AND** placing the layout creates Development-only debug fixture entities at the requested offsets

### Requirement: Runtime World Editor Inspection
Runtime World Editor SHALL expose read-only inspection of selected layout entities and current world grid snapshots.

#### Scenario: Selected entity inspection shows facts
- **GIVEN** an entity is selected
- **WHEN** the editor draws selected entity details
- **THEN** it can show entity id, fixture kind, `GridPosition`, grid tags, stable id, and temporary effect metadata
- **AND** it does not add, remove, or modify those facts

#### Scenario: World snapshot lists current grid entities
- **WHEN** the editor draws its world snapshot section
- **THEN** it can list current usable grid entities and their layout metadata
- **AND** this list is read from the active ECS world each draw rather than maintained as authority state

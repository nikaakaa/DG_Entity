## REMOVED Requirements
### Requirement: IMGUI Runtime Debug Console Availability
**Reason**: Runtime Debug Console 不再保留独立 IMGUI 场景 UI。需要复用的 tick、spawn、destroy、inspection 能力迁移到纯静态 debug utility，Runtime World Editor 成为调试入口。

**Migration**: 使用 `RuntimeDebugUtility` 提供 debug primitive helper；场景中不再挂 `RuntimeDebugImGuiConsoleAuthoring` 或 `RuntimeDebugImGuiConsole`。

### Requirement: Move Push Debug Play Entry
**Reason**: Move / Push 手动验证入口收敛到 Runtime World Editor，旧专用 playtest console 会形成第二套场景 UI 路径。

**Migration**: setup 菜单只确保 Runtime World Editor、相机和 presentation catalog；Move / Push 请求、tick 和检查都在 Runtime World Editor 内完成。

## MODIFIED Requirements
### Requirement: Debug Tick Requests Use TickDriverRequest
Runtime debug utility SHALL request tick pipeline execution by creating `TickDriverRequest` and SHALL NOT write tick facts directly.

#### Scenario: Cleanup tick helper creates driver request
- **WHEN** a debug tool requests cleanup through the runtime debug utility
- **THEN** a `TickDriverRequest` is created with `Cleanup`
- **AND** the utility does not write `SimulationTick` or `TickPipelineEvent`

#### Scenario: Active gameplay tick helper creates driver request
- **WHEN** a debug tool requests an active gameplay step through the runtime debug utility
- **THEN** a `TickDriverRequest` is created with `ActiveGameplay | AdvanceSimulation`
- **AND** normal tick systems decide how the pipeline is opened

#### Scenario: Commit-capable tick helper creates driver request
- **WHEN** a debug tool requests commit-capable execution through the runtime debug utility
- **THEN** a `TickDriverRequest` can be created with caller-provided flags including `Commit`
- **AND** commit-capable systems remain responsible for consuming commit authorization

### Requirement: Debug Entity Inspection Is Read-Only
Runtime debug utility SHALL inspect current ECS state without becoming a long-lived fact source.

#### Scenario: Inspector helper shows selected entity summary
- **GIVEN** a debug tool asks the utility to inspect an entity
- **WHEN** the utility returns an inspection snapshot
- **THEN** it can include entity id, availability, `GridPosition`, `GridPresenceTag`, `StableEntityId`, `BehaviorPresentationNodeView`, `PresentationSource`, and `PresentationNodeState`
- **AND** it does not add, remove, or modify these inspected facts

#### Scenario: Inspector helper does not maintain authoritative cache
- **GIVEN** the world changes between two inspections
- **WHEN** the utility is called again
- **THEN** it reads from current ECS state
- **AND** no runtime debug cache is treated as authoritative gameplay or presentation state

## ADDED Requirements
### Requirement: Runtime Debug Utility Primitives
Runtime debug primitives SHALL be available as static Editor / Development Build utility helpers instead of a standalone scene UI.

#### Scenario: Utility creates primitive debug requests
- **WHEN** Runtime World Editor or tests need debug tick, spawn, destroy, or inspection primitives
- **THEN** they can call the static utility helpers
- **AND** the helpers create the same approved ECS request components as before
- **AND** no standalone debug IMGUI MonoBehaviour is required

#### Scenario: Setup removes legacy scene UI
- **WHEN** the Move / Push playtest setup menu configures the debug scene
- **THEN** the scene does not retain `RuntimeDebugImGuiConsoleAuthoring`, `RuntimeDebugImGuiConsole`, or `MovePushDebugPlaytestConsole`
- **AND** missing script components left by old UI deletion are cleaned from the debug object

## MODIFIED Requirements

### Requirement: IMGUI Runtime Debug Console Availability
Runtime Debug Console SHALL provide a Unity IMGUI based Play Mode debugging surface that is available only in Editor or Development Build contexts, and SHALL remain the foundation for debug-only tick, spawn, destroy, and inspection primitives that higher-level debug tools may reuse.

#### Scenario: Console uses Unity IMGUI without extra package
- **GIVEN** the runtime debug console is enabled in Play Mode
- **WHEN** the debug UI is rendered
- **THEN** it is rendered through Unity IMGUI / `OnGUI`
- **AND** it does not require a third-party Dear ImGui or ImGui.NET package

#### Scenario: Console is disabled for ordinary release builds
- **GIVEN** the project is built as a non-development release build
- **WHEN** runtime code is compiled or started
- **THEN** the debug console UI and debug write entry points are not enabled

#### Scenario: Runtime World Editor reuses debug primitives
- **GIVEN** Runtime World Editor needs debug-only tick, spawn, destroy, or inspection primitives
- **WHEN** it performs those primitive actions
- **THEN** it reuses the approved runtime debug console request boundaries where applicable
- **AND** it does not create a second debug-only fact or presentation path

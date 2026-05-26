## ADDED Requirements
### Requirement: Runtime World Editor Debug PlayerControl Reuse
Runtime World Editor SHALL remain the manual layout and inspection entry for Move / Push debug playtest scenes, and Debug PlayerControl MAY reuse the entities it places to provide keyboard-driven Move request verification.

#### Scenario: Keyboard verification reuses placed Actor
- **GIVEN** Runtime World Editor has placed a usable `Actor`
- **AND** Debug PlayerControl is present in the same debug scene
- **WHEN** the user presses a configured movement key
- **THEN** the PlayerControl targets that Actor with a standard Move request
- **AND** Runtime World Editor can still inspect the resulting Move / Push request state

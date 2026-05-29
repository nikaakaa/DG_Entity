## MODIFIED Requirements

### Requirement: Gameplay Tag Abstraction Folder Layout

Runtime folder layout SHALL separate shared GameplayTag abstractions, concrete gameplay marker catalogs, legacy compatibility facts, request input data, and debug input data by current consumer boundary rather than by a catch-all Ability folder.

#### Scenario: Shared gameplay tag abstractions are central
- **WHEN** developers inspect shared gameplay tag runtime code
- **THEN** `GameplayTagId`, owned tag view components, and exact tag query helpers are located under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Tag`
- **AND** this folder does not define concrete gameplay markers such as `BodySource.Rigid`, `Port.Right`, or `Movement.Pushable`

#### Scenario: Concrete marker catalogs live near consumers
- **WHEN** a concrete gameplay marker is defined
- **THEN** its catalog lives near the adapter or query that consumes it
- **AND** relation markers are not placed in GE core lifecycle folders
- **AND** movement markers are not placed in Relation folders

#### Scenario: Legacy ability component box is removed
- **WHEN** runtime component folder layout is inspected
- **THEN** `Domain/Ability/Components/AbilityComponents.cs` is not used as a mixed container for movement inputs, push compatibility tags, rope placeholders, facing facts, and debug player control source data
- **AND** each retained component is located under its approved consumer boundary

## ADDED Requirements

### Requirement: Ability Component Boundary Cleanup

Runtime folder layout SHALL place retained components from the legacy Ability component file under the module that owns their current semantics, while future-only concepts require separate approved changes before they become runtime authority.

#### Scenario: Move request input lives with MovePush
- **WHEN** `GridDirection` or `MoveDirection` is used for Move / Push
- **THEN** the data lives under the MovePush request module or an equivalent movement request input boundary
- **AND** it does not live in Behavior Request Core
- **AND** it does not live in a catch-all Domain Ability folder

#### Scenario: Pushable compatibility lives with Movement semantics
- **WHEN** legacy `PushableTag` is retained for migration compatibility
- **THEN** it lives under Movement semantics or an equivalent Movement compatibility boundary
- **AND** the long-term gameplay tag catalog remains `Movement.Pushable`
- **AND** direct movement business code reads pushability through `MovementCapabilityQuery`

#### Scenario: Player control source lives with debug input
- **WHEN** `PlayerControllerBodySource` is retained for Runtime World Editor or Debug PlayerControl
- **THEN** it lives under Presentation debug input or an equivalent debug-only input bridge boundary
- **AND** it is not represented as a Relation Body source
- **AND** it is not represented as formal Ability runtime state

#### Scenario: Future-only concepts do not remain in AbilityComponents
- **WHEN** `PushWeight`, `PushPower`, `RopeableTag`, `Facing`, or `FacingDirection` has no approved current consumer
- **THEN** the concept is removed from the mixed Ability component file or moved only with an approved owner boundary
- **AND** future rope, rotation, facing, or push parameter behavior requires its own OpenSpec change

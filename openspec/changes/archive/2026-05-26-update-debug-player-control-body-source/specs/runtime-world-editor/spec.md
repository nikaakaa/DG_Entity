## ADDED Requirements
### Requirement: Runtime World Editor Player Control Source
Runtime World Editor debug setup SHALL provide a minimal player control source for Move / Push testing by assigning `PlayerControllerBodySource` to a debug ability/input control entity, without turning player control into a formal Relation Body membership fact.

#### Scenario: Setup assigns player controller body source
- **WHEN** Move / Push debug setup creates or repairs the debug scene
- **THEN** a debug ability/input control entity or equivalent debug control data has `PlayerControllerBodySource`
- **AND** `PlayerControllerBodySource.SourceEntity` points at a movable Actor created for the playtest
- **AND** the setup does not write movement results

#### Scenario: Runtime editor keeps source separate from body membership
- **WHEN** Runtime World Editor creates or updates `PlayerControllerBodySource`
- **THEN** it does not add or remove `BodySourceTag<RigidBodyScopeTag>`
- **AND** it does not use `PlayerControllerBodySource` as a Relation Body source
- **AND** it does not create a new Relation Body lifecycle path

#### Scenario: Runtime editor repairs selected debug actor fixture
- **GIVEN** a selected Runtime World Editor `Actor` debug fixture has `GridPosition` and `RuntimeWorldEditorEntityMetadata` but is missing `BodyMemberOwner<RigidBodyScopeTag>`
- **WHEN** the user sets that Actor as the player control source
- **THEN** Runtime World Editor repairs the Actor's minimal debug rigid body membership
- **AND** `PlayerControllerBodySource.SourceEntity` points at that Actor
- **AND** Move buttons can create standard `BehaviorRequest(Move)` through the existing Move / Push path

#### Scenario: Player control source remains debug scoped
- **GIVEN** Runtime World Editor is unavailable in ordinary release builds
- **WHEN** player control source support is compiled
- **THEN** debug creation and selection helpers remain Editor / Development Build scoped
- **AND** formal Move / Push behavior still enters through standard `BehaviorRequest(Move)`

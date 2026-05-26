## ADDED Requirements
### Requirement: Player Controller Source Does Not Replace Relation Body Source
Relation Body membership SHALL continue to be driven by scoped `BodySourceTag<TScope>` and approved Relation Protocol commands. `PlayerControllerBodySource` SHALL be treated only as ability/player input source data and SHALL NOT replace Relation Body membership facts or become a body source.

#### Scenario: Player source is not body membership
- **GIVEN** an entity has `PlayerControllerBodySource`
- **WHEN** Relation Body lifecycle reconciles scoped bodies
- **THEN** that component alone does not make the entity a `BodySourceTag<RigidBodyScopeTag>`
- **AND** it does not create or update `BodyMember`

#### Scenario: Body membership remains protocol controlled
- **WHEN** code needs to add or remove rigid body source membership
- **THEN** it still uses approved Relation Protocol body source commands or existing debug fixture creation paths
- **AND** it does not use `PlayerControllerBodySource` as a shortcut for relation authority

#### Scenario: Debug fixture repair stays scoped
- **GIVEN** Runtime World Editor repairs a selected debug Actor fixture before assigning `PlayerControllerBodySource`
- **WHEN** the Actor is missing minimal rigid body membership required by Move / Push debug verification
- **THEN** the editor may repair `BodyMemberOwner<RigidBodyScopeTag>` through its debug fixture path
- **AND** it still does not add `BodySourceTag<RigidBodyScopeTag>` because of `PlayerControllerBodySource`

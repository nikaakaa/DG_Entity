## ADDED Requirements

### Requirement: Relation Body Hot Path Query Hygiene

Relation Body dirty detection, lifecycle reconciliation, and owner index rebuild SHALL reuse stable `EntityQuery` fields and current-update candidate arrays where possible while preserving existing Body dirty, lifecycle, split / merge, and owner index semantics.

#### Scenario: Source dirty uses cached body/source queries
- **GIVEN** `ScopedBodySourceDirtySystem<TScope>` updates during `ActiveGameplay`
- **WHEN** it checks source coverage and invalid body members
- **THEN** it uses cached source, body, and dirty marker queries
- **AND** it still marks `BodyDirtyTag<TScope>` when an available source lacks coverage or an existing body member is no longer a valid scoped source

#### Scenario: Lifecycle uses cached body/source/edge/dirty queries
- **GIVEN** `ScopedBodyLifecycleSystem<TScope, TEdgeTag>` updates with matching `BodyDirtyTag<TScope>`
- **WHEN** it reconciles bodies
- **THEN** it reuses cached source, body, scope edge, dirty, and owner-index-dirty queries
- **AND** body membership, split / merge / destroy events, and owner-index dirty output remain semantically unchanged

#### Scenario: Owner index rebuild uses cached queries
- **GIVEN** `BodyMemberOwnerIndexDirtyTag<TScope>` exists
- **WHEN** `ScopedBodyMemberOwnerIndexSystem<TScope>` rebuilds member owner components
- **THEN** it uses cached owner, body, and dirty marker queries
- **AND** each available body member still receives the correct `BodyMemberOwner<TScope>`

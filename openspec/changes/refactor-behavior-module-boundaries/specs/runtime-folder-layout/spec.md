## ADDED Requirements
### Requirement: Behavior Module Folder Layout
Behavior Service runtime folders SHALL express approved module responsibilities for GA runtime, request processing, resolver, claim, consequence resolve, plan, commit, and result lifecycle without changing authority paths. Future GE / Effect support SHALL be documented as a reserved seam only and SHALL NOT create an empty runtime module in this change.

#### Scenario: Behavior folders reflect stage responsibilities
- **GIVEN** a developer inspects `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
- **WHEN** behavior modules have been migrated
- **THEN** claim candidate and claim arbitration code is found under a Claim module
- **AND** plan data and plan arbitration code is found under a Plan module
- **AND** rule / consequence resolve code is not the owner of plan winner selection

#### Scenario: Folder refactor preserves behavior
- **GIVEN** Behavior Service files are moved between module folders
- **WHEN** Unity compiles and EditMode tests run
- **THEN** ECS component shapes, system ordering, request lifecycle, resolver behavior, claim arbitration, plan arbitration, commit behavior, and result lifecycle remain behaviorally equivalent
- **AND** no new authority path is created

#### Scenario: Effect reservation does not implement GE
- **GIVEN** GE / Effect support is mentioned by this module boundary refactor
- **WHEN** the module boundary refactor is inspected
- **THEN** it contains no runtime facts, modifier application systems, duration ticking systems, empty Effect module folder, or authoritative tag / attribute writes
- **AND** GE implementation remains blocked on a separate OpenSpec change

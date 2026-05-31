## ADDED Requirements

### Requirement: Gameplay Contract Surface Folder Layout

Runtime folder layout SHALL provide a clear location for Gameplay Contract Surface code or document an equivalent placement that keeps public semantic commands and queries separate from GE lifecycle internals, concrete Relation adapters, and concrete Movement modules.

#### Scenario: Contract surface location is discoverable
- **WHEN** developers inspect `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay`
- **THEN** they can identify where public gameplay semantic commands and queries live
- **AND** that location is separate from GE apply / lifecycle / view rebuild systems
- **AND** that location is separate from Domain Relation authority systems

#### Scenario: Contract surface does not absorb concrete modules
- **WHEN** concrete marker catalogs or gameplay adapters are organized
- **THEN** Relation source and Port markers remain near Relation adapters
- **AND** Movement and Rope markers remain near Movement semantic boundaries
- **AND** Gameplay Contract Surface does not become a catch-all folder for all gameplay components

#### Scenario: Compatibility markers remain visibly scoped
- **WHEN** legacy compatibility components or aliases such as `PushableTag`, `RopeableTag`, or `GameplayPort*` are retained
- **THEN** their folder or documentation identifies them as compatibility-only
- **AND** the preferred public dependency is the approved semantic query or marker catalog

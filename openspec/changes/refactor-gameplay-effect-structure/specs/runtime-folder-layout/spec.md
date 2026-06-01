## ADDED Requirements

### Requirement: Gameplay Effect Folder Layout

Runtime folder layout SHALL organize Gameplay Effect runtime code by approved gameplay seams: core lifecycle, runtime data, static configuration provider, generated config, trigger adapter, test or migration registry, contract surface, shared tag view, and concrete gameplay adapters. Folder layout SHALL make production configuration source and aggregation points clear without changing runtime semantics.

#### Scenario: GE core lifecycle is distinct
- **WHEN** developers inspect `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect`
- **THEN** apply, lifecycle, and view rebuild systems are identifiable as GE core lifecycle
- **AND** trigger adapter code is not confused with apply / lifecycle / view rebuild code
- **AND** concrete relation adapters are not placed in GE core lifecycle folders

#### Scenario: GE configuration source is visible
- **WHEN** developers inspect GE spec or config folders
- **THEN** generated catalog / provider files are identifiable as the production configuration source
- **AND** C# registry or direct registration files, if retained, are identifiable as test or migration compatibility
- **AND** generated config files are not placed under Behavior Pipeline folders

#### Scenario: GE trigger adapter folder expresses aggregation
- **WHEN** developers inspect GE trigger-related files
- **THEN** trigger binding / emission data and `GameplayEffectTriggerAdapterSystem` are located or named so their adapter aggregation role is clear
- **AND** their folder does not imply a private Behavior pipeline or private executor path

### Requirement: Gameplay Relation Adapter Supporting File Layout

Runtime folder layout SHALL keep concrete gameplay relation marker catalogs, migration GE registration helpers, debug menu entries, diagnostics helpers, and adapter systems near the concrete relation adapter that consumes them, while avoiding mixed files that obscure ownership.

#### Scenario: RigidBody adapter support files are split by role
- **WHEN** developers inspect `Service/Gameplay/Relation/RigidBody`
- **THEN** rigid body marker ids, optional migration effect spec ids / registration helpers, Runtime World Editor menu entries, diagnostics helpers, and adapter systems are either in separate files or clearly grouped by role
- **AND** GE core lifecycle files do not define rigid body marker ids

#### Scenario: HealthBody adapter support files are split by role
- **WHEN** developers inspect `Service/Gameplay/Relation/HealthBody`
- **THEN** health body marker ids and optional migration effect spec registration helpers are either in separate files or clearly grouped by role
- **AND** the folder does not imply rigid port handling

#### Scenario: Debug and diagnostics stay non-authoritative
- **WHEN** debug menu catalog or diagnostics helpers are implemented for gameplay effects
- **THEN** they live outside GE core lifecycle and production provider code
- **AND** they do not create a new production configuration path
- **AND** they do not write Domain, Behavior, GE source, Relation, or Presentation authority facts

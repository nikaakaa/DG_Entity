## ADDED Requirements

### Requirement: Gameplay Effect Structural Seams

Gameplay Effect SHALL expose clear structural seams for core lifecycle, runtime data, static configuration provider, derived view rebuild, trigger adapter, test or migration registry, and external contract surface. The structural seams SHALL preserve the existing GE authority boundary and SHALL NOT introduce new runtime pipelines or authority sources.

#### Scenario: GE core and adapters are separable
- **WHEN** developers inspect GE runtime files
- **THEN** core lifecycle systems for apply, duration, removal, and view rebuild are identifiable separately from trigger adapters
- **AND** trigger adapter code is identifiable as adapter / bridge code rather than core lifecycle code
- **AND** relation adapter code is not located inside GE core lifecycle folders

#### Scenario: Structure refactor preserves authority
- **WHEN** GE files are moved or split by structural seam
- **THEN** `ActiveGameplayEffect` remains owned by GE lifecycle
- **AND** `OwnedGameplayTag` and `GameplayModifierAggregate` remain derived views
- **AND** GE core systems still do not write `GridPosition`, `GraphEdge`, `TreeChild`, `BodyMember`, `BehaviorRequest`, or Presentation authority state

### Requirement: Gameplay Effect Production Configuration Source

Gameplay Effect production specs SHALL be resolved through generated static catalog data or an approved generated provider boundary. Any C# static registry or direct registration helper that remains SHALL be treated as test or migration support and SHALL NOT be presented as a parallel production configuration source.

#### Scenario: Generated provider is the production source
- **WHEN** runtime GE apply resolves a configured effect id during normal gameplay
- **THEN** it resolves through generated static catalog data or an approved provider interface
- **AND** it does not parse Excel files
- **AND** it does not parse Luban JSON files
- **AND** it does not require C# direct registration for production configured effects

#### Scenario: Test registry is marked as test or migration
- **GIVEN** a C# registry or registration helper is retained for tests or migration compatibility
- **WHEN** its file, directory, or type is inspected
- **THEN** its non-production role is explicit
- **AND** production gameplay code does not prefer it over generated provider data

#### Scenario: Concrete relation specs move toward data
- **GIVEN** relation marker effects such as `BodySource.Rigid`, `Port.*`, or `BodySource.Health`
- **WHEN** they are used as production gameplay effects
- **THEN** their long-term source is GE static configuration data
- **AND** any remaining C# registration path is documented as migration compatibility

### Requirement: Gameplay Effect Trigger Aggregation Structure

Gameplay Effect trigger behavior SHALL be implemented through a dedicated trigger adapter aggregation seam. The trigger adapter SHALL collect candidates, apply deterministic dedupe or budget policy, and create standard `BehaviorStartRequest` entities without mutating GE source authority or executing Behavior VM logic.

#### Scenario: Trigger adapter is the only GE-to-behavior start point
- **GIVEN** GE state or derived views imply a configured behavior start
- **WHEN** trigger processing runs
- **THEN** the dedicated GE Trigger Adapter collects and aggregates candidates
- **AND** it creates standard `BehaviorStartRequest` entities only after aggregation
- **AND** GE core lifecycle systems do not create behavior starts directly

#### Scenario: Trigger adapter remains non-authoritative
- **WHEN** the GE Trigger Adapter processes trigger candidates
- **THEN** it does not mutate `ActiveGameplayEffect`
- **AND** it does not mutate `OwnedGameplayTag` or `GameplayModifierAggregate`
- **AND** it does not create `BehaviorRequest` directly
- **AND** it does not write `BehaviorResult`
- **AND** it does not write Grid, Relation, Body, or Presentation authority facts

### Requirement: Gameplay Effect File Responsibility Split

Gameplay Effect runtime files SHALL avoid mixing unrelated long-term responsibilities in a single source file when that mixing obscures configuration source, core authority, trigger aggregation, relation markers, debug menu, or diagnostics ownership.

#### Scenario: Runtime data and trigger contracts are readable
- **WHEN** developers inspect GE data files
- **THEN** active effect runtime data, apply/remove request data, derived view data, and trigger binding/emission data are either separated or clearly grouped by responsibility
- **AND** trigger contracts are not hidden among unrelated relation marker or debug menu definitions

#### Scenario: Concrete marker catalogs stay outside GE core
- **WHEN** developers inspect GE core lifecycle files
- **THEN** they do not define concrete markers such as `BodySource.Rigid`, `Port.Right`, `BodySource.Health`, `Movement.Pushable`, or `Ropeable`
- **AND** concrete marker catalogs live near the adapter or query that consumes them

#### Scenario: Debug helpers are not core configuration
- **WHEN** Runtime World Editor menu entries or diagnostics helpers for GE are implemented
- **THEN** they are separated from GE core lifecycle and production provider code
- **AND** they do not become a production spec source

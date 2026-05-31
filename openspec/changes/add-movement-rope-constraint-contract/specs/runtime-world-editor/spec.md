## ADDED Requirements

### Requirement: Runtime World Editor Ropeable GE Controls
Runtime World Editor SHALL provide Editor / Development Build only controls for applying and removing Ropeable Gameplay Effects on selected debug fixtures through approved GE request paths. It MUST NOT directly write `OwnedGameplayTag`, `ActiveGameplayEffect`, rope capability compatibility facts, movement contributions, or relation facts.

#### Scenario: Editor applies Ropeable GE
- **GIVEN** a Runtime World Editor debug fixture is selected
- **WHEN** the user applies Ropeable
- **THEN** the editor creates a `GameplayEffectApplyRequest` targeting the selected fixture
- **AND** the request references the approved Ropeable GE spec id
- **AND** the editor requests or merges an ActiveGameplay tick
- **AND** the editor does not directly write `OwnedGameplayTag`

#### Scenario: Editor removes Ropeable GE
- **GIVEN** a selected debug fixture has an active Ropeable GE or equivalent active effect record
- **WHEN** the user removes Ropeable
- **THEN** the editor creates an approved GE remove request or equivalent approved remove intent
- **AND** the editor requests or merges an ActiveGameplay tick
- **AND** it does not directly delete `ActiveGameplayEffect` or mutate `OwnedGameplayTag`

### Requirement: Runtime World Editor Rope Edge Controls
Runtime World Editor SHALL provide Editor / Development Build only controls for creating and deleting rope edges between selected debug fixtures through Relation Protocol. It MUST NOT directly write or destroy `GraphEdge`, `RopeEdgeTag`, or rope edge metadata.

#### Scenario: Editor creates rope edge between selected Ropeable fixtures
- **GIVEN** two Runtime World Editor debug fixtures are selected
- **AND** both fixtures have Ropeable tag view
- **WHEN** the user creates a rope edge
- **THEN** the editor submits a Relation Protocol graph create command carrying `RopeEdgeTag`
- **AND** the command carries the selected or default RopeDefinition reference
- **AND** the editor requests or merges the required relation / active gameplay tick
- **AND** it does not directly write `GraphEdge`

#### Scenario: Editor rejects missing Ropeable for debug creation
- **GIVEN** two Runtime World Editor debug fixtures are selected
- **AND** at least one fixture does not have Ropeable tag view
- **WHEN** the user creates a rope edge
- **THEN** the editor does not submit a rope graph create command
- **AND** it reports that Ropeable GE must be applied first
- **AND** this debug UX rule does not change formal Relation Protocol endpoint validity

#### Scenario: Editor deletes rope edge through protocol
- **GIVEN** a selected or inspected rope edge exists
- **WHEN** the user deletes the rope edge through Runtime World Editor
- **THEN** the editor submits a Relation Protocol graph destroy command
- **AND** it does not directly destroy the edge entity

### Requirement: Runtime World Editor Rope Inspection And Overlay
Runtime World Editor SHALL expose read-only rope inspection and overlay for manual verification. Inspection MAY show endpoints, RopeDefinition, current Manhattan distance, max length, blocked status, unresolved status, and related trace summary, but SHALL NOT derive or write authority facts from the displayed data.

#### Scenario: Editor inspection shows rope facts
- **GIVEN** a selected fixture has incident rope edges
- **WHEN** Runtime World Editor draws selected entity details
- **THEN** it can display rope edge count, endpoints, RopeDefinition id, current distance, and max length
- **AND** inspection does not add, remove, or modify those facts

#### Scenario: Editor overlay draws rope lines
- **GIVEN** a rope edge has available endpoint grid positions
- **WHEN** Runtime World Editor draws its debug overlay
- **THEN** it may draw a line between endpoints with the configured visual style
- **AND** the overlay is read-only Editor / Development Build UI state

#### Scenario: Editor creates rope test scene
- **WHEN** the user invokes the rope test scene action
- **THEN** Runtime World Editor creates the approved debug fixtures
- **AND** it submits Ropeable GE apply requests
- **AND** it submits rope edge create commands through Relation Protocol
- **AND** it requests the required ticks instead of directly writing GE tag or Graph authority facts

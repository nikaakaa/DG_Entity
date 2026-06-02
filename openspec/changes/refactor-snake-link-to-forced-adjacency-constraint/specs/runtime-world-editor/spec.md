## ADDED Requirements

### Requirement: Runtime World Editor Forced Adjacency Tool
Runtime World Editor SHALL provide an Editor / Development Build only debug tool for creating and deleting undirected forced adjacency constraints by clicking world entities. This tool SHALL NOT use 4-direction ports, SHALL NOT enforce a one outgoing edge limit, and SHALL NOT represent the final player UI.

#### Scenario: Click two endpoints creates forced adjacency request
- **GIVEN** the Forced Adjacency tool is enabled
- **AND** no pending endpoint is selected
- **WHEN** the user clicks debug fixture A
- **THEN** Runtime World Editor records A as pending endpoint in UI state only
- **WHEN** the user then clicks debug fixture B
- **THEN** Runtime World Editor submits a Relation Protocol create request for A--B carrying `ForcedAdjacencyConstraintEdgeTag`
- **AND** it does not directly write `GraphEdge`
- **AND** it does not require or inspect port direction tags

#### Scenario: Clicking existing pair deletes that constraint
- **GIVEN** debug fixtures A and B already have an active `GraphEdge + ForcedAdjacencyConstraintEdgeTag`
- **AND** the Forced Adjacency tool is enabled
- **WHEN** the user clicks A and then B
- **THEN** Runtime World Editor submits a Relation Protocol destroy request for the A--B forced adjacency edge
- **AND** it clears pending endpoint state
- **AND** it does not directly destroy the edge entity

#### Scenario: Cancel clears pending link
- **GIVEN** the Forced Adjacency tool has pending endpoint A
- **WHEN** the user cancels the tool
- **THEN** Runtime World Editor clears pending endpoint state
- **AND** it does not create relation, movement, grid, or presentation facts

### Requirement: Runtime World Editor Forced Adjacency Inspection And Overlay
Runtime World Editor SHALL expose read-only forced adjacency inspection and overlay for manual verification of one-cell adjacency constraints.

#### Scenario: Inspection shows undirected forced adjacency facts
- **GIVEN** a selected fixture has incident `ForcedAdjacencyConstraintEdgeTag` edges
- **WHEN** Runtime World Editor draws selected entity details
- **THEN** it can display forced adjacency neighbor summaries
- **AND** inspection does not add, remove, or modify those facts

#### Scenario: Overlay draws undirected forced adjacency lines
- **GIVEN** a forced adjacency edge has available endpoint grid positions
- **WHEN** Runtime World Editor draws its debug overlay
- **THEN** it may draw an undirected line between endpoints
- **AND** the overlay is read-only Editor / Development Build UI state

#### Scenario: Editor creates multi-link forced adjacency test scene
- **WHEN** the user invokes the forced adjacency test scene action
- **THEN** Runtime World Editor creates approved debug fixtures for a chain and a branch
- **AND** it submits forced adjacency edge create commands through Relation Protocol
- **AND** it requests the required ticks instead of directly writing Graph authority facts

### Requirement: Runtime World Editor Forced Adjacency Layout Persistence
Runtime World Editor SHALL persist selected debug forced adjacency relations in layout data without treating them as GameplayEffect state. New layout save SHALL record `ForcedAdjacencyRelations` entries with unordered endpoint offsets for selected landed `GraphEdge + ForcedAdjacencyConstraintEdgeTag` facts. Layout placement SHALL recreate forced adjacency constraints through Relation Protocol create requests and SHALL NOT directly write `GraphEdge`.

#### Scenario: Save selected forced adjacency relation
- **GIVEN** selected debug fixtures A and B have a landed A--B `GraphEdge + ForcedAdjacencyConstraintEdgeTag`
- **WHEN** Runtime World Editor saves the selection as a layout
- **THEN** the layout records one `ForcedAdjacencyRelations` entry with the two relative endpoint offsets
- **AND** save does not create `GraphCreateRequest`
- **AND** save does not mutate existing `GraphEdge`
- **AND** new saves do not write snake-named relation fields as the primary format

#### Scenario: Place forced adjacency layout
- **GIVEN** a layout contains debug fixture entries and a `ForcedAdjacencyRelations` entry
- **WHEN** Runtime World Editor places the layout
- **THEN** it creates the fixture entities
- **AND** it submits a Relation Protocol `GraphCreateRequest` carrying `ForcedAdjacencyConstraintEdgeTag`
- **AND** it does not directly write `GraphEdge`
- **AND** it does not require `ActiveSpecIds`, port GE, or Ropeable GE to express the forced adjacency relation

#### Scenario: Load legacy snake layout as forced adjacency
- **GIVEN** a legacy layout contains `SnakeTendonRelations`, `LeaderOffset*`, or `FollowerOffset*`
- **WHEN** Runtime World Editor places the layout
- **THEN** it treats the legacy relation as a forced adjacency relation
- **AND** it submits a Relation Protocol `GraphCreateRequest` carrying `ForcedAdjacencyConstraintEdgeTag`
- **AND** it does not preserve snake naming in newly saved layout data

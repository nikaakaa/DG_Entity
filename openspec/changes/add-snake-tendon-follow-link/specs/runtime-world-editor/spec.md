## ADDED Requirements

### Requirement: Runtime World Editor SnakeLink Click Link Tool
Runtime World Editor SHALL provide an Editor / Development Build only debug tool for creating and deleting undirected SnakeLink relations by clicking world entities. This tool SHALL NOT use 4-direction ports, SHALL NOT enforce a one outgoing edge limit, and SHALL NOT represent the final player UI.

#### Scenario: Click two endpoints creates SnakeLink request
- **GIVEN** the SnakeLink tool is enabled
- **AND** no pending endpoint is selected
- **WHEN** the user clicks debug fixture A
- **THEN** Runtime World Editor records A as pending endpoint in UI state only
- **WHEN** the user then clicks debug fixture B
- **THEN** Runtime World Editor submits a Relation Protocol create request for A--B carrying `SnakeTendonEdgeTag`
- **AND** it does not directly write `GraphEdge`
- **AND** it does not require or inspect port direction tags

#### Scenario: Existing endpoint can create another SnakeLink
- **GIVEN** debug fixture A already has a SnakeLink edge to B
- **AND** the SnakeLink tool is enabled
- **WHEN** the user clicks A and then C
- **THEN** Runtime World Editor may submit a Relation Protocol create request for A--C
- **AND** it does not reject A--C because A already has B as neighbor

#### Scenario: Clicking existing pair deletes that SnakeLink
- **GIVEN** debug fixtures A and B already have an active `GraphEdge + SnakeTendonEdgeTag`
- **AND** the SnakeLink tool is enabled
- **WHEN** the user clicks A and then B
- **THEN** Runtime World Editor submits a Relation Protocol destroy request for the A--B SnakeLink edge
- **AND** it clears pending endpoint state
- **AND** it does not directly destroy the edge entity

#### Scenario: Cancel clears pending link
- **GIVEN** the SnakeLink tool has pending endpoint A
- **WHEN** the user cancels the tool
- **THEN** Runtime World Editor clears pending endpoint state
- **AND** it does not create relation, movement, grid, or presentation facts

### Requirement: Runtime World Editor SnakeLink Inspection And Overlay
Runtime World Editor SHALL expose read-only SnakeLink inspection and overlay for manual verification of snake-key connected components.

#### Scenario: Inspection shows undirected SnakeLink facts
- **GIVEN** a selected fixture has incident `SnakeTendonEdgeTag` edges
- **WHEN** Runtime World Editor draws selected entity details
- **THEN** it can display SnakeLink neighbor summaries
- **AND** inspection does not add, remove, or modify those facts

#### Scenario: Overlay draws undirected SnakeLink lines
- **GIVEN** a SnakeLink edge has available endpoint grid positions
- **WHEN** Runtime World Editor draws its debug overlay
- **THEN** it may draw an undirected line between endpoints
- **AND** the overlay is read-only Editor / Development Build UI state

#### Scenario: Editor creates multi-link SnakeLink test scene
- **WHEN** the user invokes the SnakeLink test scene action
- **THEN** Runtime World Editor creates approved debug fixtures for a chain and a branch
- **AND** it submits SnakeLink edge create commands through Relation Protocol
- **AND** it requests the required ticks instead of directly writing Graph authority facts

### Requirement: Runtime World Editor SnakeLink Layout Persistence
Runtime World Editor SHALL persist selected debug SnakeLink relations in layout data without treating SnakeLink links as GameplayEffect state. Layout save SHALL record unordered endpoint offsets for selected landed `GraphEdge + SnakeTendonEdgeTag` facts. Layout placement SHALL recreate SnakeLink links through Relation Protocol create requests and SHALL NOT directly write `GraphEdge`.

#### Scenario: Save selected SnakeLink relation
- **GIVEN** selected debug fixtures A and B have a landed A--B `GraphEdge + SnakeTendonEdgeTag`
- **WHEN** Runtime World Editor saves the selection as a layout
- **THEN** the layout records one SnakeLink relation entry with the two relative endpoint offsets
- **AND** save does not create `GraphCreateRequest`
- **AND** save does not mutate existing `GraphEdge`

#### Scenario: Place SnakeLink layout
- **GIVEN** a layout contains debug fixture entries and a SnakeLink relation entry
- **WHEN** Runtime World Editor places the layout
- **THEN** it creates the fixture entities
- **AND** it submits a Relation Protocol `GraphCreateRequest` carrying `SnakeTendonEdgeTag`
- **AND** it does not directly write `GraphEdge`
- **AND** it does not require `ActiveSpecIds`, port GE, or Ropeable GE to express the SnakeLink

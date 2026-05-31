## ADDED Requirements

### Requirement: Runtime World Editor Snake Tendon Click Link Tool
Runtime World Editor SHALL provide an Editor / Development Build only debug tool for creating and deleting single outgoing snake tendon links by clicking world entities. This tool SHALL NOT use 4-direction ports and SHALL NOT represent the final player UI.

#### Scenario: Click leader then follower creates snake tendon request
- **GIVEN** the snake tendon link tool is enabled
- **AND** no pending leader is selected
- **WHEN** the user clicks debug fixture A
- **THEN** Runtime World Editor records A as pending leader in UI state only
- **WHEN** the user then clicks debug fixture B
- **THEN** Runtime World Editor submits a Relation Protocol create request for A->B carrying `SnakeTendonEdgeTag`
- **AND** it does not directly write `GraphEdge`
- **AND** it does not require or inspect port direction tags

#### Scenario: Clicking linked leader deletes outgoing snake tendon
- **GIVEN** debug fixture A already has an outgoing `GraphEdge + SnakeTendonEdgeTag`
- **AND** the snake tendon link tool is enabled
- **WHEN** the user clicks A
- **THEN** Runtime World Editor submits a Relation Protocol destroy request for the outgoing snake tendon edge
- **AND** it clears any pending leader state
- **AND** it does not directly destroy the edge entity

#### Scenario: Cancel clears pending link
- **GIVEN** the snake tendon link tool has pending leader A
- **WHEN** the user cancels the tool
- **THEN** Runtime World Editor clears pending leader state
- **AND** it does not create relation, movement, grid, or presentation facts

### Requirement: Runtime World Editor Snake Tendon Inspection And Overlay
Runtime World Editor SHALL expose read-only snake tendon inspection and overlay for manual verification of snake-like chains.

#### Scenario: Inspection shows directed snake tendon facts
- **GIVEN** a selected fixture has incoming or outgoing `SnakeTendonEdgeTag` edges
- **WHEN** Runtime World Editor draws selected entity details
- **THEN** it can display outgoing follower and incoming leader summaries
- **AND** inspection does not add, remove, or modify those facts

#### Scenario: Overlay draws directed snake tendon lines
- **GIVEN** a snake tendon edge has available endpoint grid positions
- **WHEN** Runtime World Editor draws its debug overlay
- **THEN** it may draw a directed line from leader to follower
- **AND** the overlay is read-only Editor / Development Build UI state

#### Scenario: Editor creates snake tendon test scene
- **WHEN** the user invokes the snake tendon test scene action
- **THEN** Runtime World Editor creates approved debug fixtures for A, B, and C
- **AND** it submits snake tendon edge create commands A->B and B->C through Relation Protocol
- **AND** it requests the required ticks instead of directly writing Graph authority facts

## ADDED Requirements

### Requirement: Runtime World Editor Applies Port GE

Runtime World Editor SHALL provide a debug-only entry for applying directional port Gameplay Effects to selected debug fixtures without directly creating relation or body authority facts.

#### Scenario: Editor applies selected port GE
- **GIVEN** a Runtime World Editor debug fixture is selected
- **WHEN** the user applies a directional port such as Right, Down, Left, or Up
- **THEN** the editor creates a `GameplayEffectApplyRequest` targeting the selected fixture
- **AND** the request references the matching directional port GE spec id
- **AND** the editor requests or merges an ActiveGameplay tick

#### Scenario: Editor does not directly connect ports
- **WHEN** the user applies a port through Runtime World Editor
- **THEN** the editor does not create `GraphCreateRequest`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write `GridPosition` as a movement result

#### Scenario: Editor inspection shows port chain facts
- **GIVEN** a selected fixture has GE owned port tags or hard graph edges
- **WHEN** Runtime World Editor draws selected entity details
- **THEN** it can display the owned port tag directions and current hard edge summary
- **AND** inspection does not add, remove, or modify those facts

### Requirement: Runtime World Editor Layout Port Metadata Remains Debug Input

Runtime World Editor layout `PortDirection` metadata SHALL remain layout/debug input and SHALL NOT replace GE port state, relation protocol requests, or graph authority.

#### Scenario: Saved layout records port metadata only
- **GIVEN** a selected fixture has debug layout port direction metadata
- **WHEN** the layout is saved
- **THEN** the layout may record `PortDirection`
- **AND** the saved document does not become GE state
- **AND** the saved document does not become `GraphEdge` authority

#### Scenario: Placed layout must use approved apply path for active port
- **GIVEN** a layout entry contains port direction metadata
- **WHEN** Runtime World Editor needs that port to participate in gameplay
- **THEN** it must apply the corresponding port GE through `GameplayEffectApplyRequest`
- **AND** it must not create a hard graph edge directly from layout data

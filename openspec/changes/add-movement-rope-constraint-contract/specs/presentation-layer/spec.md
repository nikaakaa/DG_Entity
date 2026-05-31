## ADDED Requirements

### Requirement: Rope Relation Presentation Bridge
Service / Presentation bridge code SHALL project approved rope relation facts into presentation relation views for visualization. The bridge MAY read `GraphEdge`, `RopeEdgeTag`, approved rope edge metadata, endpoint `GridPosition`, RopeDefinition, and approved rope debug outcome data, but Presentation materialization SHALL consume only presentation view / cue components and prefab catalog data.

#### Scenario: Bridge emits rope relation view
- **GIVEN** an available `GraphEdge` has `RopeEdgeTag`
- **AND** both endpoints have `GridPosition`
- **WHEN** the rope presentation bridge runs during an approved presentation emission phase
- **THEN** it creates or updates an approved rope relation presentation view
- **AND** the view contains endpoint presentation data and the configured visual style id
- **AND** the bridge does not write `GraphEdge`, `RopeEdgeTag`, `GridPosition`, GE authority facts, or Behavior result facts

#### Scenario: Missing endpoint position suppresses view
- **GIVEN** a rope edge exists
- **AND** at least one endpoint lacks an available `GridPosition`
- **WHEN** the rope presentation bridge runs
- **THEN** it does not create a rope relation presentation view for that edge
- **AND** it does not create substitute domain facts

#### Scenario: Materialization does not read Relation Graph
- **GIVEN** a rope relation presentation view exists
- **WHEN** Presentation materialization updates
- **THEN** it materializes or updates the rope visual from the view and prefab catalog
- **AND** it does not directly scan `GraphEdge`, `RopeEdgeTag`, `GridPosition`, Movement reducer data, or GE authority facts

### Requirement: Rope Visual Status Is Presentation-Only
Rope visual status SHALL be derived from approved presentation view fields or approved debug trace projection. Presentation systems MUST NOT compute authoritative rope solve outcomes, movement winners, blockers, or unresolved state.

#### Scenario: Visual style comes from RopeDefinition
- **GIVEN** a rope relation presentation view includes a `VisualStyleId`
- **WHEN** Presentation materialization updates
- **THEN** the rope visual may use that style id to select material, color, width, or equivalent presentation-only state
- **AND** this style does not affect Movement or Relation authority

#### Scenario: Blocked or unresolved status is display-only
- **GIVEN** a rope relation presentation view includes blocked or unresolved debug status
- **WHEN** Presentation materialization updates
- **THEN** the status may affect only presentation-only visual state
- **AND** it does not create `BehaviorRequestTerminal`, movement contributions, Graph requests, or GE requests

#### Scenario: Presentation boundary is preserved
- **WHEN** rope visualization systems are inspected
- **THEN** Presentation materialization writes only presentation entities, presentation state, and presentation-only transforms
- **AND** it does not write `GridPosition`, `GraphEdge`, `RopeEdgeTag`, `OwnedGameplayTag`, `ActiveGameplayEffect`, `BehaviorMovementContribution`, `BehaviorConsequencePlan`, or `BehaviorResult`

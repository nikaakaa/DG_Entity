## MODIFIED Requirements
### Requirement: Movement Contribution Reducer Boundary
Movement Contribution Reducer SHALL be a typed Service / Behavior mechanism for combining current tick movement contributions before final grid displacement plans are generated. It SHALL NOT introduce a generic Channel abstraction, independent Motion layer, EventBus, hidden queue, authority write path, or GE / Attribute / Tag Aggregator.

#### Scenario: Movement reduction stays inside Behavior Service
- **GIVEN** current tick behavior requests produce movement contributions
- **WHEN** Movement Contribution Reducer processes those contributions
- **THEN** reduction runs inside the approved Behavior Service stage chain
- **AND** it does not create a separate Motion stage outside Consequence / Plan boundaries

#### Scenario: Movement reduction is not a generic channel
- **WHEN** Movement Contribution Reducer is implemented
- **THEN** it is named and scoped as Movement-specific behavior
- **AND** it does not introduce a generic `Channel` abstraction for ability, tag, attribute, movement, and plan conflicts

#### Scenario: Movement reduction is not a GE aggregator
- **WHEN** current Movement code, tests, Path docs, Goal docs, or current OpenSpec specs describe same-tick movement contribution reduction
- **THEN** they use Reducer / Reduction terminology
- **AND** they do not call the current movement reducer a Movement Aggregator, Attribute Aggregator, Tag Aggregator, GE Aggregator, or generic Aggregator

#### Scenario: Movement reduction does not write authority facts
- **GIVEN** Movement Contribution Reducer has produced a reduction result
- **WHEN** authority facts are inspected
- **THEN** Reducer has not written `GridPosition`
- **AND** it has not written `TreeChild`
- **AND** it has not written `GraphEdge`
- **AND** it has not written `BodyMember`
- **AND** it has not written `PendingDestroy`

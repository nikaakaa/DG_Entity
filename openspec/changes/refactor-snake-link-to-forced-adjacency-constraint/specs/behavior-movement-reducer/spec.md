## ADDED Requirements

### Requirement: Forced Adjacency Contribution Source
Movement Core SHALL identify reducer-before constraint contributions from the forced adjacency module with a forced adjacency source kind or approved equivalent. This source kind SHALL only prevent recursive re-processing and preserve traceability; it SHALL NOT be treated as a request type, authority fact, or separate movement pipeline.

#### Scenario: Forced adjacency contribution enters reducer
- **GIVEN** Forced Adjacency Constraint Movement produces a current tick movement contribution for Body B
- **WHEN** Movement Contribution Reducer collects contributions
- **THEN** the contribution is reduced through the same reducer path as request and rope contributions
- **AND** no private reducer, solver, plan, arbitration, or commit path is created

#### Scenario: Source kind is not authority
- **WHEN** movement source kinds are inspected
- **THEN** the forced adjacency source kind is only a current tick contribution classification
- **AND** it is not a long-lived relation fact
- **AND** it is not a behavior request type
- **AND** it is not a final result lifecycle owner

### Requirement: Movement Reducer Does Not Keep Snake Constraint Naming
After forced adjacency migration, Movement Core, tests, specs, and Path docs SHALL use forced adjacency terminology for the fixed one-cell relation constraint. SnakeTendon / SnakeLink naming MAY exist only in explicit compatibility notes or legacy layout migration code.

#### Scenario: Current movement docs use forced adjacency naming
- **WHEN** Movement reducer docs and source kind names are inspected after implementation
- **THEN** they describe the generic one-cell relation constraint as forced adjacency
- **AND** they do not describe the formal module as SnakeTendon, SnakeLink, leader, or follower

#### Scenario: No parallel snake contribution source remains
- **WHEN** Movement contribution source kinds are inspected after implementation
- **THEN** there is no second formal SnakeTendon / SnakeLink contribution source running beside forced adjacency
- **AND** old snake source names are absent or isolated to migration compatibility tests

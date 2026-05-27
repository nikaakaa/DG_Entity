## ADDED Requirements

### Requirement: Move Push Consumes GE Port Composite Through Body

Move / Push SHALL treat GE port-created composites the same as any other rigid Body: GE port tags and the bridge may create relation requests, but movement still reads the resulting `Body<RigidBodyScopeTag>` through the existing resolver and movement chain.

#### Scenario: GE port connection moves as rigid body
- **GIVEN** an Actor at `(0,0)` and a PushBox at `(1,0)` have complementary GE port tags
- **AND** the GE port bridge, Graph lifecycle, and Rigid Body lifecycle have produced one `Body<RigidBodyScopeTag>` containing both members
- **WHEN** a standard Move request moves the Actor to the right
- **THEN** Move / Push resolves the Actor's rigid body through the existing resolver
- **AND** movement consequence creates one rigid body displacement plan
- **AND** commit moves both Body members if the plan is accepted

#### Scenario: Composite move does not use push request as a substitute
- **GIVEN** an Actor and adjacent PushBox are connected into one rigid Body by GE port bridge and Relation Graph
- **WHEN** the Actor moves toward the PushBox's cell direction as part of the same Body
- **THEN** the move is handled as a Body displacement
- **AND** it does not create a downstream PushRequest merely because a connected member occupies the adjacent cell

#### Scenario: Composite move is blocked by external wall
- **GIVEN** a GE port-connected rigid Body contains two members
- **AND** an external Wall occupies any target cell that one member would enter
- **WHEN** Move / Push evaluates the Body displacement
- **THEN** no displacement plan is committed
- **AND** the source request is blocked through the standard request lifecycle path

#### Scenario: Move Push does not read concrete GE specs
- **WHEN** Move / Push processes a composite created from GE port tags
- **THEN** Move / Push reads only resolver output, Body facts, Grid facts, and movement components
- **AND** it does not compare concrete GE port spec ids
- **AND** it does not read `ActiveGameplayEffect` directly

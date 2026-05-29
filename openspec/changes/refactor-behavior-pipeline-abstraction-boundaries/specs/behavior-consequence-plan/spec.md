## MODIFIED Requirements
### Requirement: Behavior Consequence Plan Data
Behavior Consequence Plan SHALL express request-owned plan identity, plan status, priority, tick, plan kind id or approved equivalent, one or more non-authoritative typed effects, and optional source request associations for plans produced by reduction inputs. Concrete typed effect buffers SHALL be owned by modules or approved adapters; the shared plan contract SHALL NOT require center business enum expansion for every future effect family.

#### Scenario: One plan can contain multiple displacement effects
- **GIVEN** an accepted request resolves to movement of multiple body members
- **WHEN** a consequence plan is created
- **THEN** one plan may contain multiple grid displacement effects
- **AND** each effect records its target entity, from cell, and to cell
- **AND** the grid displacement effect is owned by the Movement/Grid adapter contract rather than by a generic center business enum

#### Scenario: Plan status is separate from authority state
- **GIVEN** a consequence plan has status proposed, accepted, rejected, or applied
- **WHEN** plan data is inspected
- **THEN** that status does not replace `GridPosition`
- **AND** that status does not replace `BehaviorRequestTerminal`

#### Scenario: Reduction plan records source requests
- **GIVEN** a consequence plan is produced from reduced movement sources
- **WHEN** the plan is created
- **THEN** the plan context records the source request ids and entities associated with that plan
- **AND** those source associations do not become authority facts or cross-tick world state

### Requirement: Behavior Plan Conflict Keys
Behavior Consequence Plan SHALL express plan arbitration inputs as conflict keys derived from plan effects rather than from behavior type references. Conflict keys SHALL use stable authority fact ids, final effect ids, target entities, target cells, and approved exclusivity dimensions so future effect families do not require expanding center business enums.

#### Scenario: Displacement effect declares write conflict
- **GIVEN** a grid displacement effect targets entity E
- **WHEN** the effect is added to a plan
- **THEN** the plan declares a conflict key equivalent to writing `GridPosition` of E
- **AND** that key is represented by stable fact/effect ids or approved equivalent key data

#### Scenario: Displacement effect declares occupancy conflict
- **GIVEN** a grid displacement effect moves a blocking target into cell C
- **WHEN** the effect is added to a plan
- **THEN** the plan declares a conflict key equivalent to occupying grid cell C
- **AND** that key is represented by stable fact/effect ids or approved equivalent key data

#### Scenario: Arbitration does not compare behavior types
- **GIVEN** two plans have conflicting conflict keys
- **WHEN** plan arbitration chooses a winner
- **THEN** it uses conflict keys, priority, stable sort, request id, and plan id
- **AND** it does not branch on move, push, rebound, rope, rotate, damage, tag, relation, or other behavior type names

#### Scenario: Future effect family uses same arbitration surface
- **WHEN** a future approved module emits Damage, Tag, Relation, Destroy, Rotate, Rope, or other typed final effect
- **THEN** it must provide typed effect data plus conflict keys using the shared plan arbitration surface
- **AND** Plan Arbitration does not need a new center business enum member solely to recognize that module name

### Requirement: Configured Consequences Use Typed Plan Outputs
Configured behavior consequences SHALL reach authoritative state only through typed non-authoritative plan outputs, conflict keys, arbitration, and approved Commit systems. Configuration SHALL NOT create a separate plan submission path or direct fact write path.

#### Scenario: Configured movement still produces final grid plan
- **GIVEN** a configured behavior step results in movement-capable request input
- **WHEN** the movement module resolves that input as movable
- **THEN** it produces `BehaviorConsequencePlan`, Movement/Grid-owned grid displacement effect data, and `BehaviorPlanConflictKey`
- **AND** Plan Arbitration and Commit remain responsible for final acceptance and `GridPosition` writes

#### Scenario: Future configured effect uses approved typed effect
- **WHEN** future configured behavior produces Damage, Tag, Attribute, Relation, Destroy, or GE-like consequences
- **THEN** those consequences require approved typed plan effects, conflict keys, reducers, or Commit boundaries
- **AND** they do not reuse Movement Contribution Reducer as a generic aggregator
- **AND** they do not write authority facts directly from configuration

#### Scenario: Arbitration ignores configuration order
- **GIVEN** two configured behavior flows produce conflicting final plans
- **WHEN** Plan Arbitration chooses a winner
- **THEN** it uses conflict keys, priority, stable sort data, request id, and plan id
- **AND** it does not choose winners from behavior configuration list order
- **AND** it does not compare concrete behavior names such as Move, Push, Rebound, Rope, Rotate, Damage, or Tag

## ADDED Requirements
### Requirement: Final Effect Adapter Ownership
Concrete final effects SHALL be owned by the module or adapter that understands their typed data and commit boundary. Shared Pipeline plan code SHALL own only generic plan metadata, plan status, source association, conflict key shape, and deterministic arbitration.

#### Scenario: Grid displacement effect is module-owned
- **GIVEN** Movement/Grid emits a grid displacement final effect
- **WHEN** code ownership is inspected
- **THEN** the typed grid displacement effect writer and named static ids belong to Movement/Grid or generated static config
- **AND** shared Pipeline plan code does not become the named owner of all grid-specific effect ids

#### Scenario: Shared plan accepts typed effects through keys
- **GIVEN** a concrete module has produced typed final effect data
- **WHEN** the effect needs arbitration
- **THEN** it appends shared conflict key data to the request plan
- **AND** Plan Arbitration can accept or reject the plan without reading module reducer internals


## ADDED Requirements

### Requirement: Movement Consequence Query Hygiene

Movement contribution, solve, plan build, and MovePush downstream request systems SHALL avoid repeated one-off query construction and repeated full candidate scans within a single update while preserving existing movement reducer and MovePush semantics.

#### Scenario: Movement systems reuse tick and candidate queries
- **GIVEN** Movement reducer, solve, or plan build systems update during `BehaviorVm`
- **WHEN** they read current tick and enumerate subject bodies
- **THEN** they use cached `SimulationTick` and candidate `EntityQuery` fields
- **AND** movement contribution, reduction, solve outcome, and plan output remain unchanged

#### Scenario: MovePush downstream dedupe scans candidates once per update
- **GIVEN** multiple current-tick movement outcomes are blocked by pushable blockers
- **WHEN** MovePush downstream request handling creates or finds ready-tick PushRequests
- **THEN** existing PushRequest dedupe candidates are collected once per update or otherwise reused across source/blocker checks
- **AND** newly created PushRequests are visible to later dedupe checks in the same update
- **AND** ready tick, dedupe key, causality sample, trace, and source terminal semantics remain unchanged

#### Scenario: Query hygiene does not change movement authority
- **WHEN** movement consequence systems are refactored for query hygiene
- **THEN** they still do not write `GridPosition`, `GraphEdge`, `BodyMember`, `PendingDestroy`, or `BehaviorResult`
- **AND** final grid movement authority remains with Behavior Commit

## ADDED Requirements
### Requirement: Movement Hot Path Uses Collect Decide Apply

Movement Reducer, Movement Solve, and Movement Plan Build SHALL expose their hot-path logic through collect / decide / apply boundaries. Collect stages MAY read ECS facts and derived views, decide stages SHALL operate on unmanaged snapshots without `EntityManager`, and apply stages SHALL remain responsible for ECS buffer/component writes, terminal markers, and Trace.

#### Scenario: Reduction decision is ECS-free
- **GIVEN** collect stage has produced current tick movement contribution snapshots for one movement subject
- **WHEN** Movement reduction decision runs
- **THEN** it produces reduction status, direction, strength, representative request, and source associations from the snapshots
- **AND** it does not access `EntityManager`, DynamicBuffer, managed systems, GE views, or Presentation state

#### Scenario: Solve decision is ECS-free
- **GIVEN** collect stage has produced movement reduction, body member cell snapshots, blocker snapshots, and movement capability snapshots
- **WHEN** Movement solve decision runs
- **THEN** it produces `CanMove`, `BlockedByObstacle`, `BlockedByPushable`, `Neutralized`, `Unresolved`, or `Invalid` outcome data
- **AND** it does not access `EntityManager`, `GridSpatialIndexBuildSystem`, `OwnedGameplayTag`, `PushableTag`, or DynamicBuffer

#### Scenario: Plan draft is ECS-free
- **GIVEN** collect stage has produced a `CanMove` outcome and member cell snapshots
- **WHEN** Movement plan draft building runs
- **THEN** it produces moved member from/to cells and source association data
- **AND** it does not write `BehaviorConsequencePlan`, `BehaviorGridDisplacementEffect`, `BehaviorPlanConflictKey`, `BehaviorConsequencePlanSource`, terminal markers, or Trace

#### Scenario: Apply stage owns side effects
- **WHEN** reduction, solve, or plan draft output must affect ECS state
- **THEN** the system apply stage writes buffers, components, terminal markers, and Trace through existing helpers
- **AND** the decide stage remains side-effect free

### Requirement: Movement Hot Path Is Burst-friendly Without Becoming A New Motion Layer

Movement hot-path refactors SHALL make reduction, solve, and plan draft logic suitable for Burst-friendly execution while preserving current Movement-specific module ownership. The refactor SHALL NOT introduce a generic Channel abstraction, independent Motion layer, hidden queue, or alternate authority write path.

#### Scenario: Burst-friendly decision keeps Movement scope
- **WHEN** Burst-friendly deciders or jobs are added for Movement
- **THEN** they are named and scoped as Movement reduction, Movement solve, or Movement plan draft logic
- **AND** they are not presented as a generic GE / Attribute / Tag aggregator

#### Scenario: Commit remains authority writer
- **WHEN** a Burst-friendly Movement decision produces a movable outcome
- **THEN** it still reaches GridPosition authority only through existing plan, arbitration, and Commit stages
- **AND** no job or decider writes `GridPosition`, `GraphEdge`, `BodyMember`, `BodySourceTag<TScope>`, `PendingDestroy`, or `BehaviorResult`

#### Scenario: Movement semantics are sampled before decide
- **GIVEN** Movement uses `MovementCapabilityQuery` to read `PushableTag` or GE-derived `OwnedGameplayTag`
- **WHEN** Movement solve decision runs
- **THEN** the decision receives only sampled movement semantics such as pushable and translation locked flags
- **AND** it does not compare concrete GE spec ids or read GE buffers directly

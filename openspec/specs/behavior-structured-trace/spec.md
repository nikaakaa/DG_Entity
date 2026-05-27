# behavior-structured-trace Specification

## Purpose
TBD - created by archiving change add-behavior-structured-trace. Update Purpose after archive.
## Requirements
### Requirement: Behavior Trace Is Diagnostic Only
Behavior Structured Trace SHALL record diagnostic information for behavior requests without becoming an execution path, event bus, result lifecycle, authority source, or presentation trigger.

#### Scenario: Trace does not drive behavior
- **GIVEN** a behavior request has one or more trace records
- **WHEN** Resolver, Claim Arbitration, Consequence Resolve, Plan Arbitration, Commit, Result Lifecycle, or Presentation systems run
- **THEN** they do not use trace records to choose winners, create plans, write authority facts, create results, recover runtime, or materialize presentation
- **AND** removing trace records does not change the behavior request outcome

#### Scenario: Trace is not an event center
- **WHEN** Behavior Structured Trace is implemented
- **THEN** it does not introduce an EventBus, Channel, subscription dispatcher, transient behavior result, private Commit path, private ResultLifecycle path, or new behavior request entry point
- **AND** behavior stages continue to communicate through the approved ECS component contracts

### Requirement: Trace Record Contract
Behavior Structured Trace SHALL store structured request-owned records that identify the tick, stage, kind, request, related request, plan, target entity, target cell, and reason for diagnostic display and tests.

#### Scenario: Trace record identifies stage context
- **GIVEN** a behavior stage appends a trace record
- **WHEN** the record is inspected
- **THEN** it contains the current simulation tick
- **AND** it contains a `BehaviorTraceStage`
- **AND** it contains a `BehaviorTraceKind`
- **AND** it identifies the original `BehaviorRequestId`

#### Scenario: Trace can relate requests and plans
- **GIVEN** a Move request creates a downstream Push request or a movement reduction associates multiple source requests with one final plan
- **WHEN** trace records are inspected
- **THEN** the records can identify the source request and related request or plan
- **AND** the relationship is diagnostic only

#### Scenario: Trace avoids untyped parameter channels
- **WHEN** trace data is written
- **THEN** it uses explicit structured fields and bounded debug text
- **AND** it does not expose a generic gameplay payload, callback, system type, query filter, or behavior parameter channel

### Requirement: Stage Trace Coverage
Behavior Structured Trace SHALL cover key request lifecycle points across Runtime / Request, Resolver, Claim, Movement, Plan, Commit, and Result Lifecycle without requiring every ECS query candidate to be recorded.

#### Scenario: Request and resolver trace
- **WHEN** a request is created, gated, waits for ready tick, resolves successfully, or fails resolver validation
- **THEN** a trace record can explain that stage and reason

#### Scenario: Claim trace
- **WHEN** claim candidates are missing, candidates are declared, arbitration accepts a winner, or arbitration rejects a loser
- **THEN** trace records can explain the claim stage and resource outcome

#### Scenario: Movement and push trace
- **WHEN** movement contributions are reduced, neutralized, unresolved, blocked, converted to a plan, or converted into a downstream Push request
- **THEN** trace records can explain the source request, related request, body / target entity, cell, and reason

#### Scenario: Plan and commit trace
- **WHEN** a plan is proposed, accepted, rejected, applied, or fails commit validation
- **THEN** trace records can explain the plan id, target entity or cell, and failure reason

#### Scenario: Lifecycle trace
- **WHEN** request-result lifecycle emits a final `BehaviorResult`
- **THEN** trace records can explain that the final result came from lifecycle
- **AND** the upstream stage still only owns terminal marking

### Requirement: Trace Preserves Authority Boundaries
Behavior Structured Trace SHALL NOT write Domain authority facts, create transient events, create presentation views or cues, or create final behavior results.

#### Scenario: Trace does not write authority facts
- **WHEN** trace records are appended during any behavior stage
- **THEN** trace does not write `GridPosition`, `TreeChild`, `GraphEdge`, `BodyMember`, `PendingDestroy`, `DestroyRequest`, or authoritative GameplayTag / Attribute facts

#### Scenario: Trace does not create results or events
- **WHEN** trace records are appended during any behavior stage
- **THEN** trace does not create `BehaviorResult`
- **AND** trace does not call `TransientEventWriter`
- **AND** trace does not create entities with `TransientEventTag`

#### Scenario: Trace does not drive presentation
- **WHEN** Runtime World Editor or Presentation systems inspect trace records
- **THEN** trace records may be displayed as debug text
- **AND** trace records do not create `BehaviorPresentationNodeView`, `PresentationDisplacementCue`, `PresentationDestroyingCue`, `PresentationDestroyedCue`, presentation entities, or GameObject proxies

### Requirement: Trace Debug Display
Runtime debug tooling SHALL be able to display recent Behavior Trace records for Move / Push requests without treating trace as authoritative state.

#### Scenario: Runtime World Editor displays trace
- **GIVEN** a recent Move or Push request has trace records
- **WHEN** Runtime World Editor inspects request debug data
- **THEN** it can show stage, kind, reason, related request, plan, entity, and cell information
- **AND** it still reads final request state from `BehaviorRequestTerminal` and `BehaviorResult` lifecycle data

#### Scenario: Missing trace is tolerated
- **GIVEN** a behavior request has no trace buffer
- **WHEN** Runtime World Editor inspects it
- **THEN** existing request inspection still works
- **AND** no gameplay or presentation behavior changes

### Requirement: Trace Regression Tests
Behavior Structured Trace SHALL include Unity EditMode tests that prove trace records are observable and do not alter behavior execution.

#### Scenario: Trace records are observable
- **WHEN** a test request passes through resolver, movement, plan, commit, or lifecycle stages
- **THEN** EditMode tests can assert the expected trace stage and kind records

#### Scenario: Trace does not change outcomes
- **WHEN** the same behavior scenario runs with trace records present and with trace records absent or ignored
- **THEN** request terminal state, final `BehaviorResult`, plan arbitration outcome, and committed authority facts remain equivalent

#### Scenario: Trace boundary tests protect against split paths
- **WHEN** trace tests inspect the world after trace writing
- **THEN** no extra behavior request, `BehaviorResult`, transient event, presentation cue, or unauthorized authority fact exists because of trace


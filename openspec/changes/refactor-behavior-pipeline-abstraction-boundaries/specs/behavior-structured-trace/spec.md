## MODIFIED Requirements
### Requirement: Behavior Trace Is Diagnostic Only
Behavior Structured Trace SHALL record diagnostic information for behavior requests without becoming an execution path, event bus, result lifecycle, authority source, or presentation trigger. Behavior Trace SHALL be explicitly switchable so performance-constrained runtime configurations can disable trace writes without changing behavior outcomes.

#### Scenario: Trace does not drive behavior
- **GIVEN** a behavior request has one or more trace records
- **WHEN** Resolver, Claim Arbitration, Consequence Resolve, Plan Arbitration, Commit, Result Lifecycle, or Presentation systems run
- **THEN** they do not use trace records to choose winners, create plans, write authority facts, create results, recover runtime, or materialize presentation
- **AND** removing trace records does not change the behavior request outcome

#### Scenario: Trace is not an event center
- **WHEN** Behavior Structured Trace is implemented
- **THEN** it does not introduce an EventBus, Channel, subscription dispatcher, transient behavior result, private Commit path, private ResultLifecycle path, or new behavior request entry point
- **AND** behavior stages continue to communicate through the approved ECS component contracts

#### Scenario: Trace disabled is no-op
- **GIVEN** Behavior Trace is disabled by approved runtime or static configuration
- **WHEN** any behavior stage calls the Trace writer
- **THEN** no `BehaviorTraceRecord` buffer is created
- **AND** no trace record is appended
- **AND** request terminal state, `BehaviorResult`, plan arbitration decision, commit output, and presentation cue behavior remain equivalent to the same scenario with trace enabled

### Requirement: Trace Record Contract
Behavior Structured Trace SHALL store structured request-owned records that identify the tick, stable pipeline stage, module or owner id when relevant, trace kind id, request, related request, plan, target entity, target cell, and reason for diagnostic display and tests. Stable pipeline control concepts MAY keep enum-like representation, but module-specific trace kinds SHALL be expressed by id or module-owned generated data rather than by Pipeline common business enum members.

#### Scenario: Trace record identifies stage context
- **GIVEN** a behavior stage appends a trace record
- **WHEN** the record is inspected
- **THEN** it contains the current simulation tick
- **AND** it contains stable stage context
- **AND** it contains a stable trace kind id or approved equivalent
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

#### Scenario: Module trace names stay out of Pipeline common
- **GIVEN** a concrete module records a business-specific trace event such as MovePush downstream request creation
- **WHEN** Pipeline trace common components are inspected
- **THEN** Pipeline common does not declare that business event as a concrete trace enum member
- **AND** the business event name or id is owned by the module or generated static config

## ADDED Requirements
### Requirement: Trace Performance Switch
Behavior Structured Trace MUST support an approved runtime switch that disables trace buffer creation and trace append work for formal gameplay configurations where trace is not needed.

#### Scenario: Disabled trace avoids buffer allocation
- **GIVEN** the trace switch is disabled
- **WHEN** a request passes through runtime, resolver, claim, consequence, plan, commit, and lifecycle stages
- **THEN** those stages may still call the Trace writer
- **AND** the writer does not create `BehaviorTraceRecord` buffers
- **AND** no caller needs to implement a separate trace branch

#### Scenario: Debug tools tolerate missing trace
- **GIVEN** trace is disabled and a request has no trace buffer
- **WHEN** Runtime World Editor or debug inspection displays request state
- **THEN** it still reads terminal, result, plan, and authority facts from their normal owners
- **AND** it treats missing trace as absent diagnostics rather than as a gameplay error


## ADDED Requirements

### Requirement: Behavior Hot Path Jobs Stay Behind Module Contracts

Behavior Service hot path jobs SHALL remain implementation details behind existing module component contracts and system groups. A job MAY compute decisions or intents from unmanaged snapshots, but the owning ECS system MUST apply side effects through existing Behavior writers, resolver output, plan writers, terminal writers, trace writers, or module-local buffers.

#### Scenario: Job execution does not create a new module entry
- **GIVEN** a Behavior module introduces a Burst job for a hot path
- **WHEN** the job is invoked during an approved Behavior system group
- **THEN** Runtime, Resolver, Claim, Plan Arbitration, Commit, and Result Lifecycle do not need a new runtime registry entry for that job
- **AND** the job is not exposed as a new request entry, EventBus subscriber, hidden queue, or scheduler

#### Scenario: Job output is applied by the owning system
- **GIVEN** a Behavior hot path job has produced reduction, solve, plan draft, resolver, or downstream intent output
- **WHEN** the output must change ECS state
- **THEN** the owning ECS system applies it through the existing approved writer path
- **AND** the job does not directly create `BehaviorResult`, terminal markers, Trace records, `GridPosition`, Relation facts, or Presentation state

#### Scenario: Unsafe code is not required
- **WHEN** Behavior hot path jobs are implemented in this change
- **THEN** they use safe Unity DOTS containers and job APIs
- **AND** they do not introduce unsafe pointer access or unsafe container ownership without a separate approved change

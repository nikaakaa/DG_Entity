## ADDED Requirements
### Requirement: Behavior Hot Path Burst-friendly Boundary

Behavior Service modules MAY introduce Burst-friendly deciders or jobs behind existing ECS component contracts and system group stages. These deciders or jobs SHALL NOT become new runtime module registries, private pipelines, or authority owners.

#### Scenario: Decider sits behind component contract
- **WHEN** a Behavior module needs Burst-friendly logic
- **THEN** collect stage reads approved ECS components and buffers into unmanaged inputs
- **AND** the decider or job consumes those inputs behind the existing module contract
- **AND** shared Runtime, Resolver, Claim, Plan Arbitration, Commit, and Result Lifecycle systems do not need runtime knowledge of the decider type

#### Scenario: Decider does not own side effects
- **WHEN** a Burst-friendly decider produces output
- **THEN** existing ECS systems apply that output through approved buffers, components, terminal writer, plan writer, or Trace writer
- **AND** the decider does not create `BehaviorResult`, write authority facts, or invoke EntityLifecycle

#### Scenario: No private scheduler is introduced
- **WHEN** Burst-friendly hot paths are implemented
- **THEN** they use Unity DOTS / Burst / Jobs patterns inside approved system updates
- **AND** they do not introduce a custom gameplay scheduler, hidden singleton queue, runtime reflection scan, or EventBus

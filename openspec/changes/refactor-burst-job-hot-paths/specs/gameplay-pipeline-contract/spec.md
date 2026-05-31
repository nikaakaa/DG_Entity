## ADDED Requirements

### Requirement: Scheduled Burst Jobs Preserve Tick Pipeline Ownership

Scheduled Burst jobs inside gameplay hot paths SHALL execute within the existing TickPipeline and system group ownership. A system MAY schedule and complete a Unity job inside its own update, but it SHALL NOT create a cross-frame gameplay scheduler, alternate tick, or hidden authority stage.

#### Scenario: Same tick job preserves stage order
- **GIVEN** a hot path system schedules a Burst job during an authorized tick
- **WHEN** the job completes and the system applies its output
- **THEN** the observable gameplay result remains in the same approved stage order as before the refactor
- **AND** downstream systems read the same kind of ECS facts, buffers, requests, or results they already consumed

#### Scenario: Job output is not authority
- **GIVEN** a scheduled job emits decision records or intent records
- **WHEN** those records are inspected before apply
- **THEN** they are treated as transient implementation output
- **AND** they do not become a new authority fact, derived view API, gameplay request entry, or presentation source

#### Scenario: Cross-frame scheduling requires another proposal
- **WHEN** a future optimization wants to leave jobs running across frames or across simulation ticks
- **THEN** that behavior requires a separate approved OpenSpec change
- **AND** this change remains limited to same-tick job execution inside existing systems

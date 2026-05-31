## ADDED Requirements

### Requirement: Target Scoped Body Resolver Uses Jobified Read Decisions

Target scoped body resolver systems MAY use Burst jobs for the read/decision portion of resolving requests to scoped bodies. The job SHALL consume request snapshots and sampled body owner/member snapshots, and the resolver system SHALL apply all resolver output through `BehaviorResolverOutput`.

#### Scenario: Successful target scoped resolve is job output
- **GIVEN** a ready behavior request declares target scoped body resolution for a concrete scope
- **AND** the target has exactly one sampled body owner for that scope
- **WHEN** the target scoped body resolver job runs
- **THEN** it outputs succeeded status and the resolved body
- **AND** the resolver system applies body and member output to the request through the existing resolver output path

#### Scenario: Missing or ambiguous scoped body keeps failure semantics
- **GIVEN** a ready behavior request cannot resolve a target body because the target is missing, the body is missing, or the sampled body owner is ambiguous
- **WHEN** the target scoped body resolver job runs
- **THEN** it outputs the same resolver failure status as the non-job path
- **AND** the resolver system writes that status to the request without writing authority facts

#### Scenario: Resolver job does not traverse private structures
- **WHEN** the target scoped body resolver job evaluates a request
- **THEN** it consumes only sampled public Relation facts and resolver request snapshots
- **AND** it does not read `EntityManager`, mutate `BodyMember`, mutate `BodyMemberOwner<TScope>`, or perform movement / commit work

# behavior-tag-policy Specification

## Purpose
TBD - created by archiving change add-behavior-tag-gate-interrupt-policy. Update Purpose after archive.
## Requirements
### Requirement: Behavior Tag Policy Vocabulary
Behavior tag policy SHALL distinguish granted, blocked-by, interrupt-by, and removed tag semantics.

#### Scenario: Granted tags are recorded separately
- **GIVEN** a behavior request or behavior definition declares granted tags
- **WHEN** the policy is inspected
- **THEN** the granted tags are represented separately from block and interrupt tags

#### Scenario: Blocked by tags are recorded separately
- **GIVEN** a behavior request or behavior definition declares blocked-by tags
- **WHEN** the policy is inspected
- **THEN** the blocked-by tags are represented separately from granted tags

#### Scenario: Interrupt by tags are recorded separately
- **GIVEN** a behavior request or behavior definition declares interrupt-by tags
- **WHEN** the policy is inspected
- **THEN** the interrupt-by tags are represented separately from granted tags and blocked-by tags

#### Scenario: Removed tags are recorded separately
- **GIVEN** a behavior request or behavior definition declares removed tags
- **WHEN** the policy is inspected
- **THEN** the removed tags are represented separately from granted tags and blocked-by tags

### Requirement: Behavior Tag Policy Can Be Read By Lifecycle
Behavior request and runtime lifecycle SHALL be able to read tag policy as request gate / execution policy input without turning it into authoritative world state. Behavior Tag Policy SHALL NOT be treated as the complete GameplayTag, Effect, or Attribute authority layer.

#### Scenario: Blocked tag stops behavior progression
- **GIVEN** a behavior request is blocked by a present tag
- **WHEN** request gate or lifecycle checks the policy
- **THEN** the request is prevented from advancing
- **AND** the policy gate does not write authoritative GameplayTag facts

#### Scenario: Interrupt tag ends runtime
- **GIVEN** a runtime or request is affected by an interrupt tag
- **WHEN** lifecycle checks the policy
- **THEN** the runtime may transition to an interrupted state
- **AND** the policy gate does not destroy the owner or write unrelated authority facts

#### Scenario: Removed tag is applied only at completion boundary
- **GIVEN** a behavior declares removed tags
- **WHEN** the behavior reaches its completion boundary
- **THEN** the removed tag rule is represented as policy intent at that boundary
- **AND** authoritative tag removal requires a future approved tag / effect / commit path

#### Scenario: Tag policy is not an effect system
- **WHEN** behavior tag policy systems run
- **THEN** they may gate requests or create approved control requests
- **AND** they do not write Grid, Tree, Graph, Body, Destroy, GameplayTag authority facts, consequence plans, or `BehaviorResult`


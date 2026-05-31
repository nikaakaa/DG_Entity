## ADDED Requirements

### Requirement: RigidBody Relation Adapter Job Emits Protocol Intents Only

Gameplay RigidBody relation adapter jobs SHALL compute grant, release, and hard-edge creation intents from unmanaged snapshots. The adapter system SHALL apply those intents through existing Relation Protocol / `RelationCrud` request paths, and the job SHALL NOT create or mutate authoritative Relation facts directly.

#### Scenario: Source grant intent follows existing protocol
- **GIVEN** an available entity has the sampled rigid source tag and does not already have an adapter grant or pending grant request
- **WHEN** the adapter job runs
- **THEN** it outputs a body source grant intent
- **AND** the adapter system applies that intent through the existing body source grant request path

#### Scenario: Port edge intent follows existing protocol
- **GIVEN** two available candidates occupy adjacent cells with complementary rigid body ports
- **AND** no existing or pending hard edge pair exists for those candidates
- **WHEN** the adapter job runs
- **THEN** it outputs a hard edge create intent for the deterministic selected pair
- **AND** the adapter system applies that intent through the existing graph edge create request path

#### Scenario: Job does not own Relation facts
- **WHEN** the adapter job computes intents
- **THEN** it does not add `BodySourceGrant<TScope>`, `GraphEdge`, `HardEdgeTag`, dirty tags, or destroy markers directly
- **AND** Relation systems remain the authority owners for materializing or revoking those facts

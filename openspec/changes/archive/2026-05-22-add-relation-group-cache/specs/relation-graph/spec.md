## ADDED Requirements
### Requirement: Relation Edge Business Tags
Relation edges SHALL carry business semantics as ECS tag or data components on the edge entity instead of enum or bitmask identifiers.

#### Scenario: Edge carries multiple relation tags
- **GIVEN** a relation edge has multiple business relation components
- **WHEN** graph consumers inspect the edge entity
- **THEN** all business relation components are available on the same relation edge

### Requirement: Relation Edge Retagging
The relation lifecycle SHALL support changing the business relation tags of an existing relation edge without changing its endpoints.

#### Scenario: Retag updates relation tags
- **GIVEN** a relation edge exists with initial relation tags
- **WHEN** a relation retag request targets that edge with a new desired tag set
- **THEN** the edge keeps the same endpoints
- **AND** the edge stores the new relation tags
- **AND** the retag request is consumed

#### Scenario: Missing retag target is consumed
- **GIVEN** a relation retag request targets a missing edge
- **WHEN** the relation lifecycle system processes the request
- **THEN** no relation edge is created
- **AND** the retag request is consumed

### Requirement: Relation Group Cache Shape
The relation graph SHALL provide a generic derived group cache shape for feature-specific graph groups.

#### Scenario: Group cache stores members on group entity
- **GIVEN** a feature-specific relation group is derived from relation graph facts
- **WHEN** the group cache is materialized
- **THEN** the group is represented by a group entity
- **AND** the group has a feature-specific group tag
- **AND** the group members are stored in a member buffer on that group entity

#### Scenario: Group cache is not an authoritative relation
- **GIVEN** a relation group cache exists
- **WHEN** graph authority is inspected
- **THEN** the authoritative connection facts remain the relation edge entities and their business relation components
- **AND** the group cache may be cleared and rebuilt from relation graph facts

### Requirement: Relation Group Dirty State
Relation group caches SHALL be rebuilt from explicit dirty tag state instead of being maintained as first-class relation facts.

#### Scenario: Retagging hard relation tags marks rigid groups dirty
- **GIVEN** a relation retag request changes whether an existing relation edge has `HardRelationTag`
- **WHEN** the relation lifecycle system processes the request
- **THEN** rigid relation groups are marked dirty

#### Scenario: Clean relation groups are not rebuilt
- **GIVEN** relation groups are not dirty
- **WHEN** a relation group build system updates
- **THEN** existing relation group caches are left unchanged

#### Scenario: Non-group relation tags do not mark rigid groups dirty
- **GIVEN** a relation edge keeps the same hard relation membership
- **WHEN** a relation retag request changes only non-group tags
- **THEN** rigid relation groups are not marked dirty

### Requirement: Relation Group Builder Contract
Feature-specific relation group builders SHALL derive groups only from currently available relation graph facts and approved edge semantics.

#### Scenario: Only hard relations derive rigid group cache
- **GIVEN** rigid relation group caches are rebuilt
- **WHEN** relation edges carry business relation tags
- **THEN** only edges carrying `HardRelationTag` are eligible for the current rigid relation group cache
- **AND** non-group relation tags do not derive rigid relation group caches

#### Scenario: Edge creation builds relation group cache
- **GIVEN** external code creates relation edges through the relation lifecycle
- **WHEN** those edges carry `HardRelationTag`
- **THEN** the relation group build system derives rigid group caches from the resulting graph facts

#### Scenario: Retag builds relation group cache
- **GIVEN** an existing relation edge gains `HardRelationTag` through retagging
- **WHEN** the relation group build system updates
- **THEN** a rigid relation group cache is derived from the updated graph facts

#### Scenario: Relation destroy rebuilds relation group cache after pending destroy
- **GIVEN** a hard relation edge is requested for destroy
- **WHEN** deferred destroy marks the relation edge pending destroy
- **THEN** affected rigid relation group caches are marked dirty and rebuilt without that edge

#### Scenario: Unavailable graph facts are excluded
- **GIVEN** a feature-specific group builder evaluates relation edges
- **WHEN** a relation edge has `PendingDestroy` or either endpoint is unavailable
- **THEN** that edge is excluded from the derived group cache

#### Scenario: Single member is not materialized as group
- **GIVEN** a feature-specific group builder finds only one available member in a connected component
- **WHEN** the group cache is materialized
- **THEN** no single-member group entity is created

#### Scenario: Tree membership is not implicit group membership
- **GIVEN** entity A and entity B are connected only by Tree parent-child membership
- **WHEN** relation group caches are rebuilt
- **THEN** no relation group is created from Tree membership alone

## REMOVED Requirements
### Requirement: Ordered Endpoints Are Metadata
**Reason**: Relation edge business meaning is now expressed by specific ECS tag/data components on the edge entity. Direction or endpoint interpretation belongs to the specific business relation component that needs it, not to a shared enum or flag bit.
**Migration**: Consumers should read the specific relation component, such as `StructureRelationTag` or future data-bearing relation components, to interpret A/B meaning.

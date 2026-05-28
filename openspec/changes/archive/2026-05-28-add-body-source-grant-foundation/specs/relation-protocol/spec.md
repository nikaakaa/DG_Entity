## ADDED Requirements

### Requirement: Scoped Body Source Grants

Relation Protocol SHALL support scoped BodySource grants as multi-source inputs that resolve into the existing Body source declare / revoke commands without making grants authoritative Body membership facts.

#### Scenario: Grant request creates scoped grant
- **GIVEN** an available entity E
- **AND** a `BodySourceGrantRequest<RigidBodyScopeTag>` targets E with grant key K
- **AND** the current tick contains ActiveGameplay
- **WHEN** the rigid BodySource grant request system runs
- **THEN** a matching `BodySourceGrant<RigidBodyScopeTag>` or equivalent grant state exists for E and K
- **AND** `BodySourceTag<RigidBodyScopeTag>` is not written by the grant request system
- **AND** `BodyMember` is not written by the grant request system

#### Scenario: Release request removes only matching grant
- **GIVEN** entity E has `BodySourceGrant<RigidBodyScopeTag>` contributions with grant keys K1 and K2
- **AND** a `BodySourceReleaseRequest<RigidBodyScopeTag>` targets E with grant key K1
- **AND** the current tick contains ActiveGameplay
- **WHEN** the rigid BodySource release request system runs
- **THEN** the K1 grant is removed
- **AND** the K2 grant remains
- **AND** no final `BodySourceTag<RigidBodyScopeTag>` is removed by the release request system

#### Scenario: Grant waits without ActiveGameplay
- **GIVEN** a `BodySourceGrantRequest<RigidBodyScopeTag>` targets entity E
- **AND** the current tick does not contain ActiveGameplay
- **WHEN** BodySource grant request systems run
- **THEN** no grant state is created
- **AND** the request remains available for a later authorized tick

### Requirement: Body Source Grant Resolution

Relation Protocol SHALL resolve scoped BodySource grants into existing declare / revoke requests so final Body source authority remains owned by the existing Body source command systems and Relation Body lifecycle.

#### Scenario: First grant declares source
- **GIVEN** entity E has at least one `BodySourceGrant<RigidBodyScopeTag>`
- **AND** E does not have `BodySourceTag<RigidBodyScopeTag>`
- **AND** no equivalent `BodySourceDeclareRequest<RigidBodyScopeTag>` is pending for E
- **WHEN** scoped BodySource grant resolution runs during ActiveGameplay
- **THEN** it submits `BodySourceDeclareRequest<RigidBodyScopeTag>` for E
- **AND** it does not directly add `BodySourceTag<RigidBodyScopeTag>`

#### Scenario: Remaining grant prevents revoke
- **GIVEN** entity E has `BodySourceTag<RigidBodyScopeTag>`
- **AND** E still has at least one `BodySourceGrant<RigidBodyScopeTag>`
- **WHEN** scoped BodySource grant resolution runs during ActiveGameplay
- **THEN** it does not submit `BodySourceRevokeRequest<RigidBodyScopeTag>` for E

#### Scenario: Last grant releases source
- **GIVEN** entity E has `BodySourceTag<RigidBodyScopeTag>`
- **AND** E has no remaining `BodySourceGrant<RigidBodyScopeTag>`
- **AND** no equivalent `BodySourceRevokeRequest<RigidBodyScopeTag>` is pending for E
- **WHEN** scoped BodySource grant resolution runs during ActiveGameplay
- **THEN** it submits `BodySourceRevokeRequest<RigidBodyScopeTag>` for E
- **AND** it does not directly remove `BodySourceTag<RigidBodyScopeTag>`

#### Scenario: Resolution is scoped
- **GIVEN** entity E has a `BodySourceGrant<RigidBodyScopeTag>`
- **AND** entity E has no `BodySourceGrant<HealthBodyScopeTag>`
- **WHEN** BodySource grant resolution runs for both scopes
- **THEN** only the rigid scope may submit a declare request
- **AND** the health scope does not infer source membership from the rigid grant

### Requirement: Body Source Grant Does Not Create A Split Path

BodySource grant systems SHALL remain Relation Protocol inputs and SHALL NOT become an independent authority, cache, event dispatch, resolver, movement, or commit path.

#### Scenario: Grant systems do not write authoritative Body facts
- **WHEN** BodySource grant request, release, and resolution systems run
- **THEN** they do not write `BodyMember`
- **AND** they do not write `BodyMemberOwner<TScope>`
- **AND** they do not write `BodyDirtyTag<TScope>` except through existing Body source command systems
- **AND** they do not create or destroy Body entities

#### Scenario: Grant systems use existing infrastructure boundaries
- **WHEN** BodySource grant request, release, and resolution systems consume work
- **THEN** they require `TickPipelineEvent`
- **AND** they obey ActiveGameplay authorization
- **AND** they use EntityLifecycle availability rules for target validation
- **AND** they do not bypass Deferred Destroy

## MODIFIED Requirements

### Requirement: Body Source CRUD

Relation Protocol SHALL expose Body source declaration and revocation as CRUD commands so low-level approved callers and grant resolution do not directly add or remove `BodySourceTag<TScope>`. Long-lived gameplay, GE, debug fixture, and authoring sources SHOULD enter through scoped BodySource grants when more than one source may contribute to the same `Source + TScope`.

#### Scenario: Declare source materializes scoped source fact
- **GIVEN** an available entity E
- **AND** a `BodySourceDeclareRequest<RigidBodyScopeTag>` targets E
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the rigid Body source command system updates
- **THEN** E has `BodySourceTag<RigidBodyScopeTag>`
- **AND** `BodyDirtyTag<RigidBodyScopeTag>` exists for Relation Body lifecycle reconciliation
- **AND** the declare request is consumed

#### Scenario: Declare source waits without active gameplay
- **GIVEN** a `BodySourceDeclareRequest<RigidBodyScopeTag>` targets entity E
- **AND** a tick pipeline event does not contain `ActiveGameplay`
- **WHEN** the rigid Body source command system updates
- **THEN** E does not receive `BodySourceTag<RigidBodyScopeTag>`
- **AND** the declare request remains available for a later authorized tick

#### Scenario: Pending source declaration is consumed
- **GIVEN** entity E has `PendingDestroy`
- **AND** a `BodySourceDeclareRequest<RigidBodyScopeTag>` targets E
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the rigid Body source command system updates
- **THEN** E does not receive `BodySourceTag<RigidBodyScopeTag>`
- **AND** the declare request is consumed

#### Scenario: Revoke source removes scoped source fact
- **GIVEN** an entity E has `BodySourceTag<RigidBodyScopeTag>`
- **AND** a `BodySourceRevokeRequest<RigidBodyScopeTag>` targets E
- **AND** a tick pipeline event contains `ActiveGameplay`
- **WHEN** the rigid Body source command system updates
- **THEN** E no longer has `BodySourceTag<RigidBodyScopeTag>`
- **AND** `BodyDirtyTag<RigidBodyScopeTag>` exists for Relation Body lifecycle reconciliation
- **AND** the revoke request is consumed

#### Scenario: Grant resolution uses CRUD as final source input
- **GIVEN** scoped BodySource grant resolution determines entity E needs final rigid source membership
- **WHEN** it crosses into final Relation source authority
- **THEN** it creates `BodySourceDeclareRequest<RigidBodyScopeTag>` or `BodySourceRevokeRequest<RigidBodyScopeTag>`
- **AND** it does not directly write `BodySourceTag<RigidBodyScopeTag>`

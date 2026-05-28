## MODIFIED Requirements

### Requirement: Runtime World Editor Copy And Debug Fixture Move
Runtime World Editor SHALL support copy and move operations for debug layout fixtures without presenting them as formal gameplay movement.

#### Scenario: Copy recreates selected fixture kinds at target anchor
- **GIVEN** one or more Runtime World Editor fixture entities are selected
- **WHEN** the user copies the selection to a target anchor cell
- **THEN** the editor creates new Development-only debug fixture entities with matching kind, offset, and direction
- **AND** for each `GameplayEffectSpecId` that was active on the source entity, the editor submits a `GameplayEffectApplyRequest` targeting the new entity through the same approved gameplay effect apply entry used by direct apply

#### Scenario: Move only affects debug fixtures
- **GIVEN** a selection contains entities
- **WHEN** the user moves the selection to a target anchor cell
- **THEN** only entities with `RuntimeDebugFixtureTag` may have `GridPosition` updated by the editor
- **AND** the operation is treated as Development-only layout editing, not formal behavior movement

### Requirement: Runtime World Editor Layout Documents
Runtime World Editor SHALL save, load, and place debug layout descriptions, and saved layout data SHALL describe fixture input plus the set of authoritative `GameplayEffectSpecId` currently active on each fixture, rather than current world authority state.

#### Scenario: Saved layout records fixture input and active gameplay effect spec ids
- **GIVEN** one or more debug fixture entities are selected
- **WHEN** the user saves a layout
- **THEN** the layout document records each entry's fixture kind, relative offset, direction, and the set of `GameplayEffectSpecId` that are currently active on that entity through `ActiveGameplayEffect`
- **AND** it does not record gameplay effect kind enum aliases
- **AND** it does not record port direction strings as a primary representation
- **AND** it does not replace Domain facts
- **AND** it does not replace Service request state
- **AND** it does not replace Presentation state

#### Scenario: Loaded layout previews and places at hover cell
- **GIVEN** a saved layout document exists
- **WHEN** the user loads it
- **THEN** the editor can preview the layout as ghost cells at the hover cell
- **AND** placing the layout creates Development-only debug fixture entities at the requested offsets
- **AND** for each recorded `GameplayEffectSpecId` on a layout entry, the editor submits a `GameplayEffectApplyRequest` against the placed entity through the same approved gameplay effect apply entry used by direct apply

#### Scenario: Loaded layout tolerates legacy port direction fields
- **GIVEN** a saved layout entry was produced before this change and only contains `EffectKind = "TemporaryPort"` plus a `PortDirection` string or a `PortDirections` list
- **WHEN** Runtime World Editor loads the layout
- **THEN** it maps the legacy port direction fields to the corresponding directional port `GameplayEffectSpecId` values and treats them as if they had been recorded in `ActiveSpecIds`
- **AND** it does not require the layout file to be re-saved before placing

#### Scenario: Loaded layout skips unregistered spec ids without failing placement
- **GIVEN** a saved layout entry contains a `GameplayEffectSpecId` that is not registered in `GameplayEffectStaticSpecRegistry`
- **WHEN** Runtime World Editor places the layout
- **THEN** the fixture entity is still created with kind, offset, and direction
- **AND** no `GameplayEffectApplyRequest` is submitted for the unregistered spec id
- **AND** the editor records a diagnostic note about the skipped spec id

### Requirement: Runtime World Editor Inspection
Runtime World Editor SHALL expose read-only inspection of selected layout entities, current world grid snapshots, and recent Move / Push request state.

#### Scenario: Selected entity inspection shows Move Push facts
- **GIVEN** an entity is selected
- **WHEN** the editor draws selected entity details
- **THEN** it can show entity id, fixture kind, `GridPosition`, `GridBlockerTag`, `PushableTag`, `BodyMemberOwner<RigidBodyScopeTag>`, stable id, and the list of `GameplayEffectSpecId` currently active on the entity through `ActiveGameplayEffect`
- **AND** it does not add, remove, or modify those facts

#### Scenario: Request inspection shows recent Move Push state
- **WHEN** the editor draws Move / Push request inspection
- **THEN** it can show the latest MoveRequest and PushRequest target, direction, ready tick, waiting state, terminal result, and terminal reason
- **AND** inspection does not write behavior, grid, body, tick, or presentation facts

#### Scenario: World snapshot lists current grid entities
- **WHEN** the editor draws its world snapshot section
- **THEN** it can list current usable grid entities and their fixture kind plus active gameplay effect spec ids
- **AND** this list is read from the active ECS world each draw rather than maintained as authority state

## REMOVED Requirements

### Requirement: Runtime World Editor Layout Port Metadata Remains Debug Input

**Reason**: 通用 layout schema 直接保存 entity 当前持有的 `GameplayEffectSpecId` 列表，并通过通用 `GameplayEffectApplyRequest` 入口加载，不再需要 port 专属 metadata 缓冲。`Saved layout records fixture input and active gameplay effect spec ids` 与 `Loaded layout previews and places at hover cell` 已经覆盖"layout 不写 GE 状态、加载时通过 ApplyRequest 走 GE 路径"的契约。

**Migration**: 旧 `Saved layout records port metadata only` / `Placed layout must use approved apply path for active port` 两条 scenario 行为已合并到 `Runtime World Editor Layout Documents` 中的新 scenario；旧 layout 文件由 `Loaded layout tolerates legacy port direction fields` 处理。

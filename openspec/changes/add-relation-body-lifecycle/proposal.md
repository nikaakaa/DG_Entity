# Change: 在 Relation 域新增 Body lifecycle

## Why

当前 `HardRelationTag` 只能派生旧的 rigid `RelationGroup` cache，行为、传力、push、位移仍缺少统一的作用单位。

Body 应作为 Relation 域下由关系事实维护出的 Domain 子模块实现，避免再分裂出一条和 Relation Graph 并行的实现路径。

## What Changes

- 新增 `relation-body` 能力，定义 Body entity、BodyMember、SingleEntityBody 和 HardBody 的最小生命周期契约。
- Body 代码放在 Relation 文件夹中：`Component/Domain/Relation/Body` 和 `System/Domain/Relation/Body`。
- 新增 `BodySourceTag` 作为第一版单体 Body 输入；单个可作用实体必须能拥有 `SingleEntityBodyTag` Body。
- `RelationEdge + HardRelationTag` 驱动 HardBody 的合并、保持和拆分；Tree parent 不参与 Body 成员计算。
- Body lifecycle 只读取 Relation Graph、EntityLifecycle、TickPipeline 和 TransientEventWriter，不直接写 `GridPosition`、`TreeChild` 或 `RelationEdge`。
- 新增 Body lifecycle transient events，用于 created / changed / merged / split / destroyed 的后续表现和行为回链。
- 保留现有 `RelationGroup` cache，暂不删除 Subject 命名和旧 presentation cue 引用。
- 不实现完整 motion resolve、push chain、Behavior VM、复杂 Body 状态迁移、网络回滚或表现层跟随策略。

## Impact

- Affected specs: `relation-body`
- Related specs: `relation-graph`, `entity-lifecycle`, `event-infrastructure`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/Body`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Body`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BodyLifecycleSystemTests.cs`
- Documentation:
  - 更新 `docs/Path/Domain/Body/body-path.md`，把目标代码路径改为 Relation 下的 Body 子模块。
  - 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，说明 Body lifecycle 读取 relation facts。
  - 更新 Tick、Destroy、Event、Subject、Behavior Runtime 等相关 Path 双向依赖。


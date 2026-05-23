# Change: 将 Relation Body 重构为泛型 Scope

## Why

当前 Relation Body 只有一套非泛型成员视图，`BodySourceTag`、`BodyDirtyTag`、`BodyTag` 都是全局唯一组件，无法表达同一个 entity 同时属于不同语义 Body 的需求。

行为层需要消费不同的行为作用最小单元，例如刚体位移 / 旋转使用的 rigid body，以及生命共享或伤害传播使用的 health body。Unity ECS 同一个 component 不能重复挂多份，因此 Body scope 必须通过泛型组件类型区分。

## What Changes

- **BREAKING**：删除旧非泛型 Relation Body lifecycle，不做兼容迁移。
- 新增泛型 Body scope 契约：`BodyTag<TScope>`、`BodySourceTag<TScope>`、`BodyDirtyTag<TScope>`。
- 保留非泛型 `BodyTag` 作为所有 Body entity 的统一查询标记，保留非泛型 `BodyMember` buffer。
- 新增第一批 Domain 公共 scope 类型：`RigidBodyScopeTag`、`HealthBodyScopeTag`。
- `RigidBodyScopeTag` 第一版读取 `HardEdgeTag` 作为传播边；`HealthBodyScopeTag` 第一版读取 `HealthEdgeTag` 作为传播边。
- `HealthBodyScopeTag` 第一版只用于验证泛型并行 Body 视图和 `HealthEdgeTag` 传播，不实现真实 Health commit、伤害结算或生命值权威事实写入。
- 同一个 member 在同一个 `TScope` 下最多属于一个 `Body<TScope>`，但可以同时属于不同 scope 的 Body。
- edge 只负责传播规则，entity 侧 `BodySourceTag<TScope>` 负责成员资格；edge 连到缺少 source 的 endpoint 时，该 scope 的传播截断。
- dirty、lifecycle event、destroy 响应按 scope 隔离，避免某一 scope 的变化重建或抖动其他 scope 的 Body。
- `SingleEntityBodyTag` 完全删除；单体 Body 由 `BodyMember.Length == 1` 判断，不保留调试标签。
- 不新增 runtime scope registry、EventBus、独立缓存管线、独立销毁路径或绕过 TickPipeline 的更新入口。

## Impact

- Affected specs: `relation-body`
- Related specs: `relation-graph`, `entity-lifecycle`, `event-infrastructure`
- Depends on active changes being archived or treated as baseline first:
  - `add-relation-body-lifecycle`
  - `refactor-relation-graph-boundary`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/Body/BodyComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/Body/GenericBodyComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/Body/BodyScopeComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/Body/BodyGenericComponentRegistrations.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/Body/GenericBodyEvents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/Body/BodyGenericEventRegistrations.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Body/ScopedBody*System.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Body/RigidBodyScopeSystems.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Body/HealthBodyScopeSystems.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BodyLifecycleSystemTests.cs`
- Documentation:
  - `docs/Goal/Domain/Relation/body-goal.md`
  - `docs/Path/Domain/Relation/body-path.md`
  - `docs/Path/Domain/Relation/relation-graph-path.md`
  - `docs/Path/Infrastructure/Tick/simulation-tick-path.md`
  - `docs/Path/Infrastructure/Destroy/deferred-destroy-path.md`
  - `docs/Path/Infrastructure/Event/transient-event-path.md`
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`

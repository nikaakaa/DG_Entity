# Change: Refactor Relation Body Dirty Hot Path

## Why

Profiler 样本显示 `GameplayRelationUpdateSystemGroup` 在普通帧和模拟 tick 峰值里都可能占用主线程，其中 `RigidBodyGraphDirtySystem` 是主要热点之一。当前问题不是 `BodyDirtyTag<TScope>` 清不掉，而是 dirty 的发现方式太重：

```text
ScopedBodyGraphDirtySystem<TScope, TEdgeTag>
-> 在 ActiveGameplay / Cleanup 授权时全量扫描 BodySourceTag、Body、BodyMember、GraphEdge
-> 通过全局一致性审计推断是否需要写 BodyDirtyTag<TScope>
```

同时当前 `SimulationTickDriverSystem` 在没有外部请求时也会创建默认 `Cleanup` 管线。Cleanup 作为延迟清理阶段本身没有问题，但 Relation Body graph dirty 不应因为空 Cleanup 管线存在，就每帧做 Graph / Body 全量审计。

这个 change 需要把 Relation Body dirty 热路径从“稳定 tick 体检”改为“输入变化触发”：Graph request、Body source command、销毁可用性变化负责标记 scoped dirty；Body lifecycle 仍然是唯一 materialize Body 的路径。

## What Changes

- 将 Relation Body graph dirty 从“每个 ActiveGameplay / Cleanup tick 全量审计 Graph / Body”改为“由 graph create / retag / destroy request 与 cleanup destroy event 触发 scoped dirty”。
- 在 Relation Body 模块内增加或改造 graph request dirty bridge，读取 `GraphCreateRequest`、`GraphRetagRequest`、`GraphDestroyRequest`，只写对应 scope 的 `BodyDirtyTag<TScope>`。
- 保持 Cleanup 的语义：只有 `EntityDestroyingEvent` 等真实销毁可用性变化影响 Body 时，Cleanup 才标记 Body dirty；空 Cleanup 管线不触发 Graph / Body 全量审计。
- 保持 Graph 分层边界：`GraphLifecycleSystem` 仍只写 `GraphEdge` 和 edge semantic tag，不写 `BodyDirtyTag<TScope>`。
- 将 `ScopedBodyMemberOwnerIndexSystem<TScope>` 从每个授权 tick 清空重建，改为只在 scoped Body lifecycle 实际 reconcile 后重建。
- 不引入局部 Body rebuild、不新增 long-lived graph/body authority cache、不新增 relation layer、不绕过 TickPipeline / EntityLifecycle / Body lifecycle。

## Impact

- Affected specs:
  - `relation-body`
  - `relation-graph`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyGraphDirtySystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyDirtyFromDestroySystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyLifecycleSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyMemberOwnerIndexSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/RigidBodyScopeSystems.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/HealthBodyScopeSystems.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Components/GenericBodyComponents.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BodyLifecycleSystemTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayBodyRelationAdapterTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs`
  - `docs/Path/Domain/Relation/body-path.md`
  - `docs/Path/Domain/Relation/relation-graph-path.md`
  - `docs/Path/Infrastructure/Tick/simulation-tick-path.md`

## Out Of Scope

- 不做 affected endpoint set、局部 connected component rebuild 或局部 Body entity patch。
- 不改 `GraphLifecycleSystem` 为 Body dirty 的拥有者。
- 不改 `GraphIncidentIndexBuildSystem` 的全量 rebuild 策略。
- 不改默认 Cleanup 管线是否每帧打开；本 change 只约束 Relation Body 重系统不把空 Cleanup 当作全量审计授权。
- 不改 RigidBody relation adapter 的 GE port 匹配语义。
- 不改 Behavior resolver、Movement reducer、Commit 或 Presentation 的 authority 边界。

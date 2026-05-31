# Change: Refactor Relation Body Local Reconcile

## Why

Profiler 显示模拟 tick 高峰中 `GameplayRelationUpdateSystemGroup` 仍有明显成本，其中 `RigidBodySourceDirtySystem` 和 Body lifecycle 相关链路会在测试场景里放大。上一轮 `refactor-relation-body-dirty-hot-path` 把稳定帧的 dirty 发现从全量审计收窄为输入变化触发，但一旦 `BodyDirtyTag<TScope>` 存在，`ScopedBodyLifecycleSystem<TScope, TEdgeTag>` 仍会从全 scope 的所有 `BodySourceTag<TScope>` 和所有 `GraphEdge + TEdgeTag` 重建连通分量。

这个 change 需要把 Body lifecycle 的真 dirty 成本从“整个 scope 全量 rebuild”降到“受影响旧 Body / source 邻域局部 reconcile”，优先支撑 80+ tile 的 MovePushDebug 场景继续扩容。

## What Changes

- 为 Relation Body 增加 scoped affected set：记录 source、edge、endpoint、old body 等会影响某个 `Body<TScope>` 的输入变化。
- 将 source command、graph request dirty bridge、destroy dirty source 写 coarse `BodyDirtyTag<TScope>` 的同时写入 affected set。
- 修改 Body lifecycle：存在 affected set 时，只收集受影响旧 Body 的成员与新增/变化 source 邻域，在该 candidate set 内按当前有效 `GraphEdge + TEdgeTag` 重算连通分量。
- 保留 fallback：如果只有 `BodyDirtyTag<TScope>` 但缺少 affected set，仍允许全 scope reconcile，保证旧测试和外部调试修复路径不 silent stale。
- 保持 `Body<TScope>` / `BodyMember` / `BodyMemberOwner<TScope>` 的 authority 边界；不新增 Graph authority cache，不绕过 EntityLifecycle，不让 Graph 或 Behavior 写 Body facts。

## Impact

- Affected specs:
  - `relation-body`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Components/GenericBodyComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Components/BodyGenericComponentRegistrations.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodySourceDirtySystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyGraphDirtySystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyDirtyFromDestroySystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyLifecycleSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyMemberOwnerIndexSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/RigidBodyScopeSystems.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/HealthBodyScopeSystems.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BodyLifecycleSystemTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorPropagationResolverTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs`
  - `docs/Path/Domain/Relation/body-path.md`
  - `docs/Path/Infrastructure/Tick/simulation-tick-path.md`

## Out Of Scope

- 不实现 Euler Tour Tree、Link-Cut Tree 或长期动态连通性数据结构。
- 不做跨 tick 的 Graph adjacency authority cache；临时邻接 lookup 只属于一次 lifecycle reconcile。
- 不改 `GraphLifecycleSystem` 为 Body dirty 或 affected set 的拥有者。
- 不改 `GameplayRigidBodyRelationAdapterSystem` 的 port 匹配策略。
- 不处理 `BehaviorConsequenceResolveSystemGroup` 内的 Movement reducer / solve / downstream request 热点。
- 不引入分帧调度器、后台线程预计算或新的 TickPipeline stage。

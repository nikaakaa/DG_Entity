# Change: Refactor Relation Body Derived Hot Path

## Why

`refactor-relation-body-local-reconcile` 已把 Body 真 dirty 后的全 scope rebuild 收窄到 affected neighborhood，但 tick 高峰里还剩三类结构性成本：`ScopedBodySourceDirtySystem<TScope>` 仍可在 ActiveGameplay 做 source/body coverage 全量扫描，`ScopedBodyMemberOwnerIndexSystem<TScope>` 仍会在 dirty 后清空并重建整个 owner index，`ScopedBodyLifecycleSystem<TScope, TEdgeTag>` 的局部连通计算仍会扫描 scope 下全部 edge。

这个 change 要把 Relation Body 这一层的剩余 hot path 一次性收口，让普通 gameplay tick 只为明确变化的 source、edge、old body 和 owner index delta 付费。

## What Changes

- 移除 `ScopedBodySourceDirtySystem<TScope>` 的自动 source/body coverage 审计热路径；正式运行时只由 source command、graph request dirty bridge、destroy dirty 写 `BodyDirtyTag<TScope>` 与 affected set。
- 调整 Relation Body / Graph incident index 的执行顺序：Graph request dirty bridge 先记录 Body affected set，Graph lifecycle 写权威 `GraphEdge`，Graph incident index 在 dirty 时重建，Body lifecycle 再读取当前 `GraphIncidentEdge` 做邻接遍历。
- 修改 Body lifecycle 的连通计算：affected local reconcile 和 full fallback 都优先从 candidate source 的 `GraphIncidentEdge` 出发，验证当前 `GraphEdge + TEdgeTag + EntityLifecycle`，不再为了 Body 连通性扫描全部 scope edge。
- 增加 owner index affected set：Body lifecycle 在 patch / create / retire Body 时记录 affected body 和 affected member，`ScopedBodyMemberOwnerIndexSystem<TScope>` 有 affected set 时只 patch 对应 `BodyMemberOwner<TScope>`。
- 保留安全 fallback：如果存在 owner index dirty 但缺少 owner affected set，仍允许全量 owner index rebuild；如果存在 BodyDirtyTag 但缺少 Body affected set，仍保留 Body full reconcile，但该路径只用于测试 helper 或内部诊断直接构造 dirty 的兜底，不作为 runtime 新入口。
- 不新增长期 Graph adjacency cache，不新增分帧调度器，不让 Graph / Behavior / Presentation 写 Body facts，不改变 Body scope / edge tag 语义。

## Impact

- Affected specs:
  - `relation-body`
  - `relation-graph`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Components/GenericBodyComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Components/BodyGenericComponentRegistrations.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodySourceDirtySystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyLifecycleSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyMemberOwnerIndexSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/RigidBodyScopeSystems.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/HealthBodyScopeSystems.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BodyLifecycleSystemTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorPropagationResolverTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayBodyRelationAdapterTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayRigidBodyRelationAdapterTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/EcsHotPathQueryHygieneTests.cs`
  - `docs/Path/Domain/Relation/body-path.md`
  - `docs/Path/Domain/Relation/relation-graph-path.md`
  - `docs/Path/Infrastructure/Tick/simulation-tick-path.md`

## Out Of Scope

- 不实现跨 tick 的 Graph adjacency authority cache。
- 不实现 Euler Tour Tree、Link-Cut Tree 或复杂动态连通性数据结构。
- 不实现分帧 Body reconcile、后台线程预计算或新的 TickPipeline stage。
- 不优化 `BehaviorConsequenceResolveSystemGroup` 内部 movement reducer / solve / downstream request。
- 不修改 `GameplayRigidBodyRelationAdapterSystem` 的 port 匹配策略或 stale port edge 自动清理语义。
- 不让测试、debug fixture、Presentation 或 adapter 直接写 `BodyMember` / `BodyMemberOwner<TScope>` 作为长期正式路径。

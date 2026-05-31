# Change: Refactor ECS Hot Path Query Hygiene

## Why

Profiler 当前 tick 高峰仍集中在 `TickServiceSystemGroup`，其中 `GameplayRelationUpdateSystemGroup` 和 `BehaviorConsequenceResolveSystemGroup` 内存在多处基础 ECS 热路径问题：系统 update 内反复 `CreateEntityQuery`、重复读取 `SimulationTick` singleton、helper 每次创建 dirty query、同一 tick 内重复 `ToEntityArray` 扫描候选 request / body / edge。

在做 Body 局部重建和更深算法优化前，应该先把这些基础查询和临时分配习惯收敛掉，避免后续性能判断被低层噪音干扰。

## What Changes

- 缓存热路径系统的长期 `EntityQuery`，避免每个授权 tick 内重复创建 / dispose 查询。
- 统一常用 singleton 读取，优先使用 `SystemAPI.GetSingleton`、缓存 query 或系统级 helper，避免每个 helper 自己创建 `SimulationTick` query。
- 减少同一系统同一 update 内的重复 `ToEntityArray` 和全量 dedupe 扫描，例如 MovePush downstream request 的 push request dedupe query。
- 收敛 dirty marker helper 的 query 创建方式，优先由调用系统缓存 query 或使用小型共享 helper，保持 marker 仍是派生状态，不变成新权威事实。
- 给 Relation Body 和 Movement consequence 热路径增加 EditMode 回归测试，确认 query hygiene 改造不改变 Body dirty、Body lifecycle、movement reduce / solve / downstream push 的输出语义。

## Impact

- Affected specs:
  - `gameplay-pipeline-contract`
  - `relation-body`
  - `behavior-movement-reducer`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodySourceDirtySystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyLifecycleSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyMemberOwnerIndexSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyGraphDirtySystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyDirtyFromDestroySystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Systems/GraphLifecycleSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Systems/GraphIncidentIndexBuildSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Systems/GraphIncidentIndexDirtyFromDestroySystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid/Systems/GridSpatialIndexBuildSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid/Components/GridSpatialIndexComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Systems/BehaviorMovementContributionReducerSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementSolveSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementPlanBuildSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushBlockedByPushableSystem.cs`
  - 相关 EditMode 测试和 Path 文档

## Out Of Scope

- 不实现 Body affected-set 局部重建。
- 不改变 `BodyDirtyTag<TScope>` 的语义。
- 不改变 TickPipeline system group 顺序。
- 不引入新 scheduler、分帧系统、EventBus、隐藏队列或新的权威缓存。
- 不把 Movement Reducer / Solve / Plan Build 改成 jobified 版本；本 change 只做 query / singleton / 临时枚举卫生。
- 不改变 MovePush downstream request 的 ready tick、dedupe key、causality 或 terminal 语义。

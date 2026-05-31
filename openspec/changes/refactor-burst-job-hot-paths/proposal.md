# Change: Refactor Burst Job Hot Paths

## Why

当前 profiler 高峰已经从 Body 全量 rebuild 转移到 Behavior consequence / resolver / rigid relation adapter 等 tick 热区。现有代码虽然有上一轮 collect / decide / apply 边界，但大部分热区仍是 `SystemBase` 内主线程 `EntityManager` 随机访问、`ToEntityArray(Allocator.Temp)` 枚举和同步循环，只有 `GridSpatialIndexBuildJob` 这一小块已经 `[BurstCompile]`，且仍以 `.Run()` 同步执行。

下一步需要把已经具备纯数据边界的系统真正接入 Burst / Unity Jobs：先把可 job 化的决策和派生索引构建放入 `[BurstCompile]` job，同帧完成并由原系统 apply 副作用，保留当前 TickPipeline、Relation Protocol、Behavior stage 和 authority 所有权。

## What Changes

- 将 Movement reduction / solve / plan draft 的纯数据决策封装为 `[BurstCompile]` job 入口，系统仍负责 collect 和 apply。
- 将 Target scoped body resolver 的请求读取和 body lookup 决策拆成 job 输入 / 输出，ECS 写入仍由 resolver 系统执行。
- 将 GameplayRigidBodyRelationAdapter 的 port 匹配决策拆成 job 输入 / 输出，Relation 写入仍通过现有 Relation Protocol / `RelationCrud` 请求路径。
- 将 Graph incident index rebuild 的计算阶段改为 job-ready / Burst job 输出端点 incident 记录，buffer 发布仍由 Graph 系统执行。
- 将 GridSpatialIndex build 从同步 `.Run()` 调整为 approved Unity Job 执行路径，并保留 dirty / fingerprint gate。
- 保留当前系统组顺序、tick gate、authority 写入边界、trace / terminal / lifecycle 写入边界。
- 不引入 unsafe 代码、自定义 scheduler、跨帧 JobHandle 总线、EventBus、隐藏队列、并行分帧 tick 或新的 authority cache。

## Impact

- Affected specs:
  - `behavior-service-modular-contracts`
  - `gameplay-pipeline-contract`
  - `behavior-movement-reducer`
  - `behavior-propagation-resolver`
  - `relation-protocol`
  - `relation-graph`
  - `grid-spatial-index`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Systems/BehaviorMovementContributionReducerSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementSolveSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementPlanBuildSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/Systems/Strategy/TargetScopedBody/TargetScopedBodyResolverSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/RigidBody/Systems/GameplayRigidBodyRelationAdapterSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Systems/GraphIncidentIndexBuildSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid/Systems/GridSpatialIndexBuildSystem.cs`
  - Related EditMode tests under `Client/DG_ECS_Client/Assets/Tests/EditMode`
- Documentation:
  - Update related `docs/Path` files after implementation to record which compute sections are Burst/job backed and which apply sections remain ECS side effects.

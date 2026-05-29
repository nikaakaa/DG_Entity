# Change: Refactor DOTS Burst Friendly Hot Paths

## Why

当前 GridSpatialIndex、Movement Reducer / Solve / PlanBuild 已经是后续组合体移动、旋转、绳子约束的热路径，但仍大量依赖 `SystemBase`、`EntityManager` 随机访问、`ToEntityArray(Allocator.Temp)`、managed system lookup 和带副作用的循环。这样短期能跑，但后续实体数量、组合体成员数量和约束数量上来后，很难逐步迁移到 Burst / Job，也容易把求解逻辑和 ECS 副作用继续绑死。

需要先做一轮小范围 DOTS/Burst 友好改造：把热路径拆成“ECS 收集 / Burst-friendly 纯数据决策 / ECS 应用副作用”，保留当前玩法语义和阶段顺序，为组合体旋转、绳子链接、MovementPermission / PushWeight 等后续规则留下 DOD 可扩展空间。

## What Changes

- 为 GridSpatialIndex 建立 Burst-friendly build job 边界：收集阶段仍可读 ECS，builder / job 阶段只消费 unmanaged input 和 Native 容器。
- 为 Movement Reducer 建立纯数据 reduction decider：把同 Body 同 tick contribution 的归约规则从 ECS 副作用循环中抽出，可单独 Burst 编译和测试。
- 为 Movement Solve 建立 job-ready solve input / output 边界：BodyMember、GridPosition、blocker、movement tag view 先收集成 unmanaged snapshot，再由纯数据 solve 决策输出 outcome。
- 为 Movement PlanBuild 建立 plan input snapshot 和 apply 分离：计划内容计算不直接依赖 `EntityManager`，ECS 应用阶段仍走现有 plan / conflict key / trace / terminal writer。
- 保留现有 TickPipeline、Behavior stage、Commit、ResultLifecycle、Relation 和 GE 边界，不新增 Motion 层、不新增 EventBus、不新增并行 Commit。
- 第一阶段只改热路径形态，不实现组合体旋转、绳子约束、AtomicPushChain、Attribute、完整 GA 或新的 GE executor。

## Impact

- Affected specs:
  - `grid-spatial-index`
  - `behavior-movement-reducer`
  - `behavior-service-modular-contracts`
  - `gameplay-pipeline-contract`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid/Systems/GridSpatialIndexBuildSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Systems/BehaviorMovementContributionReducerSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementSolveSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorMovementPlanBuildSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/MovementCapabilityQuery.cs`
  - EditMode tests under `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
  - Path docs under `docs/Path/Domain/Grid` and `docs/Path/Service/Behavior`

## Out Of Scope

- 不把所有 ECS 系统一次性改成 `ISystem`。
- 不要求第一阶段所有热路径都并行调度；允许先同步执行 Burst-friendly job / decider，再逐步并行化。
- 不改 RuntimeWorldEditor、Debug PlayerControl、Presentation Materialization。
- 不改 GE 生命周期和 Relation adapter 语义。
- 不新增组合体旋转、绳子链接、传送带、风、Rooted、PushWeight 或 Attribute 规则。
- 不绕过现有 Commit / ResultLifecycle / EntityLifecycle。

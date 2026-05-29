## Context

当前代码已经有一些 job-ready 方向：`GridSpatialIndexBuilder` 不直接读 `EntityManager`，`BehaviorPlanArbitrationDecider` 已经把决策和 ECS 应用分开。但 Movement 热路径仍把收集、决策、写 buffer、写 terminal、写 trace 混在同一个 `SystemBase` 循环里。组合体旋转和绳子约束如果继续沿用这种写法，会很快把规则复杂度、查询复杂度和副作用纠缠在一起。

本 change 先处理“可 Burst 化的形态”，不是追求一次性最大性能。验收重点是：热路径核心决策不依赖 `EntityManager`、不依赖 managed system lookup、不按 ECS query 顺序决定语义，且仍可通过 EditMode 测试验证。

## Goals

- GridSpatialIndex build 计算段可以被 `[BurstCompile]` 的 job 或静态函数覆盖。
- Movement reduction 规则可以用纯 unmanaged input / output 测试。
- Movement solve 的 blocker / member / tag 读取先变成 snapshot，再进入纯数据 solve。
- Movement plan build 的“要写哪些 displacement effect / conflict key / source association”先形成 plan draft，再由 apply 阶段写 ECS。
- 当前玩法语义、阶段顺序和权威事实写入不变。

## Non-Goals

- 不做全项目 ECS 1.4 `ISystem` 迁移。
- 不引入新的调度框架、runtime registry、JobHandle 总线或自定义 scheduler。
- 不把 Trace、TerminalWriter、PlanWriter 强行放进 Burst job；这些仍属于 ECS apply 副作用阶段。
- 不改 Presentation / RuntimeWorldEditor。
- 不解决所有 `EntityManager` 使用；只处理本 change 明确列出的热路径。

## Decisions

### Decision: 第一阶段采用 collect / decide / apply 三段式

每个热路径系统拆成：

```text
Collect：读取 ECS fact / buffer / view，写 unmanaged input snapshot
Decide：只读 snapshot，产出 unmanaged output / draft
Apply：根据 output 写 ECS buffer / component / terminal / trace
```

这样不会新增管线阶段，只是在现有 system 内部建立可测试和可 Burst 的决策边界。

### Decision: Burst-friendly 不等于立刻全并行

第一阶段允许同步调用 Burst-friendly job 或静态 decider。只有当数据边界稳定、测试覆盖完整后，再单独做并行调度和依赖链优化。这样能避免为了 JobHandle 调度过早改变 TickPipeline 语义。

### Decision: Movement query 输出语义 snapshot，不把 GE view 带入 Core

`MovementCapabilityQuery` 仍然是 GE / PushableTag 到 movement 语义的 adapter。Collect 阶段可以把 `CanTranslate`、`CanBePushed`、blocker body 等结果采样成 unmanaged input，Decide 阶段只看 movement 语义，不读取 `OwnedGameplayTag` 或具体 GE spec id。

### Decision: GridSpatialIndex 优先保持读 API 兼容

第一阶段不强制改所有消费者。`GridSpatialIndexBuildSystem.AsReadOnly()` 和 `GetBlockersAt` 等现有读取入口可以保留，但内部 build / query helper 要逐步让 Movement Solve 能拿到 unmanaged snapshot，减少 `World.GetExistingSystemManaged<GridSpatialIndexBuildSystem>()` 的直接依赖。

### Decision: 副作用仍在 apply 阶段

以下行为不进入 Burst job：

```text
AddBuffer / AddComponent / SetComponent
BehaviorRequestTerminalWriter.TrySet
BehaviorTraceWriter.Append
BehaviorConsequenceGridDisplacementPlanWriter.*
EntityLifecycle.TryRequestDestroy
```

这些属于现有权威边界和诊断边界，先保留在 apply 阶段。

## Risks / Trade-offs

- 风险：只拆边界但没有真实性能收益。缓解：每个 decider / job 都必须有测试，并在 Path 中记录下一步并行化入口。
- 风险：过度抽象形成新的通用 Motion 层。缓解：只命名为 Movement-specific input / output / decider，不新增 generic channel。
- 风险：snapshot 复制增加短期内存分配。缓解：优先使用 `NativeList` / persistent container 复用，测试覆盖小到大重建和 empty clear。
- 风险：Trace / terminal 不在 Burst job 内导致代码仍有 apply 循环。缓解：这是刻意保留的边界，避免 job 直接写 lifecycle / trace 副作用。

## Migration Plan

1. 先为 GridSpatialIndex builder 加 Burst-friendly job / wrapper，并保持现有测试通过。
2. 抽出 MovementReductionDecider，用现有 reducer 测试覆盖同向、反向、垂直、代表 source 选择。
3. 抽出 MovementSolveDecider 和 snapshot 类型，用现有 Movement solve 测试覆盖 blocker、pushable、translation locked、missing member grid。
4. 抽出 MovementPlanDraftBuilder，用现有 plan / commit 测试覆盖 effect、conflict key、source association。
5. 更新 Path 文档，记录哪些决策段已经 Burst-friendly，哪些 apply 副作用仍留在 ECS 阶段。

## Confirmed Decisions

- 已批准开始实现本 change，但第一阶段只拆 `collect / decide / apply` 和 Burst-friendly 数据边界，不新增 Motion 层、EventBus、自定义 scheduler、singleton snapshot authority 或新 pipeline stage。
- 第一阶段不把相关系统从 `SystemBase` 迁移到 `partial struct ISystem`；先抽 decider / job-ready 纯数据入口，保留现有系统形态。
- GridSpatialIndex 第一阶段不新增同 tick read-only singleton snapshot handle；保留现有 `AsReadOnly()` / query API，并把 build 计算段限制为 unmanaged input 和 Native 容器。
- 本 change 与 `refactor-ability-component-boundaries` 的交界以 `MovementCapabilityQuery` 为准；hot path decide 阶段只接收已采样的 movement semantics，不直接读取 `PushableTag`、`OwnedGameplayTag` 或具体 GE spec id。
- 第一阶段验收不要求真实并行调度；验收重点是决策段可 Burst-friendly、可 job-ready、可用 EditMode 测试覆盖，允许同步调用。
- `Movement Plan Draft` 只产出 unmanaged draft；`BehaviorConsequencePlan`、`BehaviorGridDisplacementEffect`、`BehaviorPlanConflictKey`、`BehaviorConsequencePlanSource`、terminal 和 Trace 仍由 ECS apply 阶段写入。

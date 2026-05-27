# Design: Behavior Plan Arbitration Data Boundary

## Context
`BehaviorPlanArbitrationSystem` 当前运行在 `BehaviorPlanArbitrationSystemGroup`，只在 `TickPipelineFlags.BehaviorVm` 授权下处理当前 tick 的 proposed plans。它的外部语义已经稳定：读取 `BehaviorConsequencePlan` 和 `BehaviorPlanConflictKey`，按 priority / stable sort / request id / plan id 选择 winner，写 accepted / rejected plan status，给 loser request 和相关 source request 写 terminal，并追加 Trace。

问题不是行为边界错误，而是实现 seam 太浅。核心仲裁计算和 ECS 读取 / 写入混在一起：

```text
EntityManager collect
-> pairwise conflict compare
-> plan buffer mutation
-> terminal writes
-> source propagation
-> Trace append
```

后续要做性能优化时，必须先把 arbitration decision 从 ECS 结构写入中拆出来。

## Goals
- 保持现有 Plan Arbitration 外部语义、组件契约、系统组顺序和 TickPipeline 授权不变。
- 把 winner / loser 选择拆成可单独测试的纯数据 decision 逻辑。
- 让 apply 阶段集中处理 ECS 写入、Trace 和 terminal propagation。
- 为后续 Burst / IJob / conflict-key bucketing 提供稳定 seam。

## Non-Goals
- 不引入 Burst / IJob / `IJobParallelFor`。
- 不修改 winner 规则：priority 高者胜，stable sort 小者胜，request id 小者胜，plan id 小者胜。
- 不新增 conflict key kind，不改变 `BehaviorPlanConflictKey` 数据语义。
- 不修改 request-result lifecycle，不创建 `BehaviorResult`。
- 不移动 Plan Arbitration 到新的 pipeline，也不新增 EventBus / hidden queue。
- 不让 Plan Arbitration 写 `GridPosition`、Tree、Graph、Body、Destroy、GE、Presentation 或 BehaviorRuntime 权威事实。

## Decisions
- Decision: 使用 `BehaviorPlanArbitrationInput` 表达单个 proposed plan 的仲裁输入。
  Reason: 输入只需要 request entity、request id、plan id、plan index、priority、stable sort 和本 plan 的 conflict keys；这些字段可以从 ECS collect 阶段一次性复制出来。
- Decision: 使用 `BehaviorPlanArbitrationDecision` 表达每个 proposed plan 的结果。
  Reason: apply 阶段只需要知道 accepted / rejected、plan index、loser detail 和是否要给 request/source 写 terminal。
- Decision: 先保留等价的确定性 pairwise 比较，不强制分桶优化。
  Reason: 本 change 的目标是数据 seam，不把语义重构和算法优化绑在一起；后续可在同一 decision seam 内替换为 conflict-key bucketing。
- Decision: source terminal propagation 仍留在 apply 阶段。
  Reason: 它需要检查 source request entity lifecycle、terminal 状态并写 Trace / terminal，属于 ECS side effect，不属于纯 decision。
- Decision: Trace 留在 apply 阶段。
  Reason: Trace 是诊断副作用，不应参与 winner 选择，也不应阻塞后续 Burst 化 decision。

## Data Flow
```text
TickPipelineEvent(BehaviorVm)
-> collect proposed plan ECS data
-> BehaviorPlanArbitrationInput[] + BehaviorPlanArbitrationConflictKey[]
-> BehaviorPlanArbitrationDecider.Decide(inputs, conflictKeys)
-> BehaviorPlanArbitrationDecision[]
-> apply plan status / arbitrated tag / terminal / source propagation / Trace
```

## Risks / Trade-offs
- 风险：纯 decision 测试通过，但 collect 阶段漏掉现有过滤条件。
  缓解：保留系统级 EditMode 回归测试，覆盖 generated tick、stage filter、terminal、already arbitrated、effect count 和 conflict key 行为。
- 风险：decision 类型太多，变成浅包装。
  缓解：只抽仲裁需要的输入和输出，不抽 request-result lifecycle、Trace、source propagation。
- 风险：后续 Burst 化时发现 `Entity` / id 类型不适合。
  缓解：decision 输入优先使用 unmanaged ECS-friendly 字段；本 change 不承诺立刻 Burst，只建立可迁移 seam。

## Open Questions
无。当前范围限定为 Plan Arbitration 内部数据边界，不改变外部行为。

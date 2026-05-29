## Context

当前 Move / Push 已经通过标准行为管线落地：

```text
BehaviorRequest
-> declaration / resolver
-> BehaviorMovementContribution
-> Movement Contribution Reducer
-> Movement Solve
-> Movement Plan Build
-> Plan Arbitration
-> Commit
-> Result Lifecycle
```

`Movement Contribution Reducer` 只负责同 tick、同 body 的 cardinal movement contribution 聚合，不实现 rope、rotate、rebound、GE、Tag 或 Attribute 聚合。现有 `RopeEdgeTag` 属于 Domain / Relation Graph 的 edge tag，表达长期关系事实；Behavior 模块可以读取它，但不能在未批准 authority boundary 下创建或删除它。

本 change 只定义不可形变 rope constraint 的模块契约：它作为 Movement 业务族内的 concrete module adapter，在 Movement Reducer 前读取当前 tick movement contribution 和 rope graph snapshot，输出 rope correction movement contribution。它不是独立 `RopeRequest`，也不是 GE lifecycle 的一部分。

## Goals

- 定义 RopeConstraint 模块在 Behavior / Movement 管线里的位置。
- 定义 RopeConstraint 与 GE / Tag / capability、Relation Graph、Movement Reducer、Plan Arbitration、Commit 的边界。
- 定义模块化静态配置可声明什么、不能声明什么。
- 定义 v0 的不可形变曼哈顿 rope constraint 语义边界和失败 / unresolved 策略。
- 为后续实现拆出足够细的代码、测试、文档和手动验证任务。

## Non-Goals

- 不实现代码。
- 不实现完整 rope 行为、RopeRequest、抓取 / 发射绳子、attach / detach 操作。
- 不创建、不删除、不 retag `GraphEdge` 或 `RopeEdgeTag`。
- 不新增 Relation Graph commit boundary。
- 不实现连续物理、力学张力、弹性、断绳、摆动、旋转或 diagonal correction。
- 不把 Movement Reducer 改成 Rope / Damage / Tag / Relation 的通用 aggregator。
- 不让 GE 执行 rope graph 遍历、距离约束求解或 movement contribution 写入。
- 不新增私有 TickPipeline、EventBus、隐藏队列、runtime mutable handler registry、private commit 或 private result lifecycle。

## Decisions

### Decision: RopeConstraint 是 Movement 模块，不是独立行为

RopeConstraint v0 不新增 request type，也不要求 VM 发起 `RopeRequest`。它由已有 Move / Push 或后续已批准 movement producer 产生的 `BehaviorMovementContribution` 触发：

```text
Movement producer
-> BehaviorMovementContribution
-> RopeConstraint module
-> rope correction BehaviorMovementContribution
-> Movement Contribution Reducer
```

RopeConstraint 可以作为静态配置 / catalog 里的 module declaration 被声明，但运行时 concrete execution 仍通过 approved ECS system group 接入，不通过中心 switch 或 runtime handler registry 执行。

### Decision: Ropeable 是能力输入，不是求解器

`ropeable` 语义表示 endpoint 是否允许被 rope constraint 修正。它可以来自 GE 派生 tag、兼容 tag 或后续 approved capability view，但 RopeConstraint 只能通过 `RopeCapabilityQuery` 这类只读查询边界读取。

GE 可以提供：

```text
OwnedGameplayTag(Ropeable)
GameplayModifierAggregate 中后续批准的 rope 参数
```

GE 不可以：

```text
遍历 RopeEdgeTag graph
计算曼哈顿距离约束
写 BehaviorMovementContribution
写 GridPosition / GraphEdge / RopeEdgeTag
```

### Decision: 只读已有 RopeEdgeTag 图

RopeConstraint v0 只读取已存在的 `GraphEdge + RopeEdgeTag`。创建、删除、断裂、保存加载、跨 subtree 外部引用和 retag 都属于 Relation Graph authority 或后续 rope relation change，不属于本模块契约。

### Decision: v0 使用曼哈顿不可形变相邻约束

v0 rope constraint 使用曼哈顿距离：

```text
abs(dx) + abs(dy) <= ropeLength
```

v0 固定 `ropeLength = 1`，只表达两个 endpoint 必须保持紧密相邻。它不从 edge data component、静态配置或运行时输入读取长度。

当 movement contribution 会导致某条 rope edge endpoint 距离超过 1 时，RopeConstraint 可以计算 cardinal correction candidate。v0 不做 diagonal correction，不做连续长度，不做弹性。

### Decision: 主动端 / 被动端是传播轮次内的角色

主动端不是长期身份。每一轮传播中：

```text
已有 proposed movement / movement contribution 的 endpoint = 主动端
通过 RopeEdgeTag 被该 proposed movement 影响的另一端 = 被动端
```

如果主动端移动后会让 rope distance 超过 1，且被动端可移动，RopeConstraint 可以给被动端生成同方向 correction movement contribution。该 correction 在下一轮传播中也可以成为新的主动输入，用于贪吃蛇式链式传播。

如果两端同 tick 都有 proposed movement，则先用 snapshot 判断两端移动后的距离：

```text
距离仍 <= 1 -> 约束满足，不生成 correction
距离 > 1 -> v0 视为不兼容主动位移，输出 unresolved / terminal
```

### Decision: 任一端不可移动会阻止相关 rope 位移

v0 不使用“只有一端可动则另一端力度 *2”的力模型。不可形变相邻约束下，只要相关 rope edge 的任一 endpoint 不可移动，且 proposed movement 会违反距离 1，RopeConstraint 必须阻止相关位移，输出 approved terminal / unresolved / Trace，不生成绕过不可移动端的 correction。

### Decision: 固定预算避免死循环

RopeConstraint v0 使用 fixed iteration budget 和 visited / snapshot 语义，避免环和分叉导致死循环。超过预算、同 endpoint correction 冲突、垂直方向无法确定或拓扑无法稳定时，输出 unresolved / terminal / Trace，不写 movement contribution。

### Decision: Rope correction 最终交给 Movement Reducer

RopeConstraint 不创建 final plan。可移动 correction 必须转换为 `BehaviorMovementContribution`，再交给已有 Movement Reducer / Solve / Plan / Arbitration / Commit。

```text
rope correction
-> BehaviorMovementContribution
-> Movement Contribution Reducer
-> Movement Solve
-> GridDisplacement plan
-> Plan Arbitration
-> Commit
```

因此同一 body 上玩家 movement、push、rope correction 或未来 approved movement producer 的冲突仍由 Movement Reducer 处理，最终 GridPosition 写冲突仍由 Plan Arbitration 和 Commit 处理。

## Risks / Trade-offs

- 风险：RopeConstraint 被误解为 GE 或独立行为。
  - 缓解：spec 明确 GE 只提供能力 / 参数，RopeConstraint 是 Movement module，不新增 request。
- 风险：RopeConstraint 读写 Relation Graph 形成隐藏 authority。
  - 缓解：v0 只读 `RopeEdgeTag`，不创建 / 删除 / retag edge。
- 风险：多节点 rope graph v0 求解不完整。
  - 缓解：采用 fixed iteration budget，复杂冲突 unresolved；先保证确定性和不越界。
- 风险：配置驱动被塞入运行时 rope 值。
  - 缓解：静态配置只声明 module / input / output / reason / stage 契约，不包含 endpoint、方向、距离、blocker、winner 或 correction。

## Open Questions

- v0 阻止相关位移时，最终 terminal detail 命名使用 `RopeConstraintBlocked`、`RopeConstraintUnresolved`，还是复用现有 `ConsequenceBlocked` / `ConsequenceFailed` reason 并只在 detail 中区分？实现阶段需要保持 request-result lifecycle 路径，不新增 result owner。

## Context

`behavior-runtime-kernel` 已经证明 runtime entity 可以等待一个 `RequestId`，并在 `BehaviorVm` tick 中被匹配的 `BehaviorResult` 唤醒。但它没有运行栈、行为定义引用、步骤策略、RequestId 确定性分配，也不能表示一次技能 / 行为实例执行到哪里。

当前决策是：本层不是 GE / effect / commit，也不是行为树解释器。它是 GA-like 的技能 / 行为程序运行时。行为树、AI 选择、世界条件求解、resolver、arbitration、effect application 都是后续外部层或上层表达。

## Goals / Non-Goals

Goals:

- 建立一个 runtime entity 表示一次技能 / 行为实例执行。
- 允许一个 Owner 同时拥有多个 runtime。
- 把运行栈作为 `DynamicBuffer<BehaviorStackFrame>` 存在 runtime entity 上。
- 让 runtime 引用第一版由 ECS entity + buffer 表达的 `BehaviorDefinition`，后续再接 Luban / 配置生成数据，而不是把行为树作为底层默认模型。
- 支持简单技能一帧栈，复杂行为后续多帧栈。
- 支持配置驱动的步骤推进策略：同 tick 继续、下一 tick、等待 N tick、等待 request、finish、fail。
- 支持确定性预算，避免同 tick 无限推进。
- 支持确定性 `BehaviorRequestId`：`RuntimeId + LocalSequence`。
- 支持 `BehaviorRequest` / `BehaviorResult` 的 yield / resume 回链。
- 支持基础 interrupt 状态，但不取消已经发出的世界请求。

Non-Goals:

- 不实现行为树、selector、sequence、decorator 或 if 条件语义。
- 不实现 resolver 读取 Tree / Graph / Body / Tile / Contact。
- 不实现 claim arbitration、slot 互斥、priority 或冲突裁决。
- 不新增 `Motion` / `Plan` 层，不做 move / push / force 求解。
- 不实现 GE-like effect application，不写属性、buff、位移或任何 Domain 权威事实。
- 不写 `GridPosition`、`TreeChild`、`GraphEdge`、`BodyMember`、`PendingDestroy` 或 `DestroyRequest`。
- 不把玩家输入系统接到 runtime；只保留后续 start/control request 边界。
- 不提供可玩场景端到端入口。
- 不实现 `BehaviorResult` 生命周期 / consumed / cleanup；后续单独开 `behavior-result-lifecycle`。

## Decisions

### Decision: Runtime 是 GA-like 技能 / 行为实例

`BehaviorRuntime` 表示一次正在执行的行为实例，类似 UE GAS 中 GA 的运行时，不是 GE。

```text
BehaviorRuntime = 技能 / 行为怎么执行、执行到哪里、等待什么
Effect / Commit = 世界事实怎么变化、属性 / buff / 位移如何提交
```

本 change 不实现 GE-like effect。runtime 只能发 request，不能写最终事实。

### Decision: 运行栈存在 runtime entity 上

栈不放在 Owner / tile / 世界实体上。推荐形态：

```text
Entity(runtime)
  BehaviorRuntime { Owner, Anchor, State }
  BehaviorRuntimeId
  BehaviorDefinitionRef
  BehaviorRequestSequence
  DynamicBuffer<BehaviorStackFrame>
```

`Owner` 是行为归属，`Anchor` 是生命周期或空间锚点。角色技能通常 `Owner = Anchor = 角色`；tile 行为可以 `Anchor = tile entity`。运行现场仍属于 runtime entity。

这样可以支持：

```text
一个 Owner 同时有多个 runtime
同一个 tile 同时有多个行为
runtime 被打断但 Owner 仍然存在
runtime 完成后延迟清理以处理 stale result
```

### Decision: BehaviorDefinition 是配置，不是默认行为树

`BehaviorDefinition` 是 Luban / 配置生成的行为定义。第一版明确用 ECS entity + buffer 表达，方便 EditMode 测试和最小闭环；BlobAsset 或表驱动缓存后续迁移，不进入本 change。

底层不要默认叫行为树。简单技能通常是线性 step：

```text
CastStart
Request
WaitResult
Finish
```

复杂 AI / 复合行为树以后可以编译或翻译成同一套 definition / stack / request / result 接口。

### Decision: Step 推进由配置策略决定

每个 step 可以声明推进策略：

```text
SameTick
NextTick
WaitTicks
WaitRequest
Finish
Fail
```

result 恢复后是否 same-tick 继续也由当前 step / 栈顶策略和确定性预算决定，不在 kernel 中写死。

为避免无限循环，至少需要：

```text
RuntimeMaxStepsPerTick
WorldMaxBehaviorStepsPerTick
```

### Decision: RequestId 采用 RuntimeId + LocalSequence

不使用随机数、GUID 或 Entity.Index 作为长期确定性 id。推荐：

```text
BehaviorRuntimeId
BehaviorRequestSequence.Next
BehaviorRequestId { RuntimeId, LocalSequence }
```

`BehaviorRuntimeId` 优先由 `BehaviorStartRequest` 携带到 runtime 创建入口。runtime 创建系统只消费并落地该 id，不从 Unity `Entity.Index` 派生长期 id，为未来网络 / 回放的请求侧预分配确定性 id 留出边界。

`CreatedTick` 可作为排序 / 调试字段，但不作为唯一性核心。

### Decision: Result 是跨 tick 状态

`BehaviorResult` 是 request/result 回链状态，不是 transient event。它需要支持跨 tick 等待、晚到结果、stale result 判断和确定性消费。

Result 生命周期 / consumed / cleanup 不纳入本 change；后续单独开 `behavior-result-lifecycle`。本 change 只约束 result 如何恢复 runtime，以及 terminal runtime 如何忽略 stale result。

### Decision: Interrupt 先只影响 runtime 状态

第一版 interrupt 只把 runtime 置为 `Interrupted`，并让后续旧 result 不再继续推进该 runtime。

不在本 change 做：

```text
取消已经发出的世界请求
向外部系统广播 cancel
打断 slot 仲裁
```

这些属于后续 request lifecycle / arbitration / effect 边界。

### Decision: Slot / Arbitration 后续独立实现

一个 Owner 可以同时跑多个 runtime。是否允许并行不是 runtime 自己决定，而由后续 slot / claim / arbitration 表达：

```text
MovementSlot
ActionSlot
CastSlot
ReactionSlot
AiSlot
```

本 change 不实现 slot，只保留 runtime 可以并存的前提。

## Risks / Trade-offs

- Risk: 不做 if / 行为树会让复杂 AI 暂时无法表达。
  Mitigation: 当前目标是技能 / 行为程序运行时；行为树作为上层泛型树系统后续复用 runtime 接口。
- Risk: 同 tick continuation 会引入无限循环风险。
  Mitigation: 第一版必须实现 deterministic budget，并测试预算耗尽时停止推进。
- Risk: `RuntimeId + LocalSequence` 需要 runtime 创建入口稳定。
  Mitigation: 本 change 同步定义 `BehaviorStartRequest` 携带 `BehaviorRuntimeId`，runtime 创建时消费该 id，避免使用 Entity.Index。
- Risk: 不取消外部请求会让 Interrupted runtime 收到旧 result。
  Mitigation: result recovery 必须忽略 terminal runtime；取消协议后续独立实现。

## Migration Plan

1. 保留当前 `BehaviorRuntime` / `BehaviorWaitRequest` / `BehaviorResult` 语义。
2. 新增 `BehaviorStartRequest` 携带的 runtime id、definition ref、request sequence 和 stack frame。
3. 新增第一版 ECS entity + buffer 形态的最小 behavior definition / step 配置数据。
4. 新增 runtime advancement system，按 `BehaviorVm` tick 和 step 策略推进。
5. 新增 request step 的 request id 分配与 `BehaviorRequest` 创建。
6. 新增 wait tick / wait request 的恢复边界。
7. 用 EditMode 测试验证 stack、deterministic id、same-tick budget、wait ticks、request yield、result resume 和 interrupt。

## Open Questions

- Result cleanup 的 consumed 标记、清理时机、stale result 保留窗口不在本 change 决定；后续单独开 `behavior-result-lifecycle`。

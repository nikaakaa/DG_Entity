## Context

当前行为服务链路已经落地：

```text
BehaviorRequest
-> Resolver
-> BehaviorResolved*
-> BehaviorClaimCandidate
-> BehaviorClaimArbitration
-> BehaviorAcceptedClaimIntent 或 BehaviorRequestTerminal
-> BehaviorRequestResultLifecycleSystem
-> BehaviorResult
```

`BehaviorAcceptedClaimIntent` 只表示 request 获得资源锁尝试权，不是最终成功，也不是可直接提交的世界事实。当前文档中的下一步是：

```text
Rigid Move Consequence Resolve v0
-> Commit / Trace v0
```

但 Commit 边界本身可以先规划并落地最小契约。为了不创建未批准的后果求解分裂路径，Commit v0 只消费显式待提交计划，测试中可以直接构造该计划；真正的 Move / Push / Rebound 求解仍留给后续 change。

同时，活跃 change `add-behavior-program-result-branching` 正在规划 GA result branch。Commit v0 只负责最终结果回链，不决定 Program Runtime 的下一步。

## Goals / Non-Goals

Goals:

- 定义 Commit v0 是唯一允许写行为后果权威事实的 Service / Behavior 边界。
- 第一版只提交 `GridPosition` 变化。
- Commit 只消费已批准、已求解、未提交、未 terminal 的待提交计划。
- Commit 成功后通过 request-result lifecycle 回链最终 `BehaviorResult(Succeeded)`。
- Commit 失败后通过 request-result lifecycle 回链 `BehaviorResult(Failed)` 或已有失败 kind。
- Commit 不依赖 ECS query 顺序做业务选择。
- Commit 不承载 GA result branch。

Non-Goals:

- 不实现 Rigid Move Consequence Resolve。
- 不实现 push、rebound、rope、多计划冲突或 Plan Arbitration。
- 不实现 Trace / tick delta / rollback。
- 不实现 tag、attribute、effect 或 structure commit。
- 不把 `BehaviorAcceptedClaimIntent` 直接提交为事实。
- 不新增独立事件总线、结果输出 entity 或绕过 request-result lifecycle 的 runtime 唤醒路径。

## Decisions

### Decision: Commit 消费待提交计划，不消费 accepted intent 写事实

Commit v0 的输入应是后果求解 / 计划仲裁产出的显式计划，例如：

```text
BehaviorGridPositionCommitPlan
  RequestId
  Target
  FromCell
  ToCell
  PlanTick
  SourceStableSortKey
```

计划必须和原 `BehaviorRequest` 关联，并且 request 仍处于未 terminal 状态。Commit 系统可以校验 request 上是否有 `BehaviorAcceptedClaimIntent` 或等价通过标记，但不能仅凭 accepted intent 推导要写什么事实。

### Decision: Commit 成功仍走 request-result lifecycle

Commit 成功后在原 request entity 上写：

```text
BehaviorRequestTerminal(ResultKind = Succeeded, Reason = None 或 CommitSucceeded, ResultEmitted = 0)
BehaviorCommitApplied(...)
```

随后由 `BehaviorRequestResultLifecycleSystem` 统一创建 `BehaviorResult`。这样 Program Runtime、result close / consumed、ReadyTick 和 cleanup 语义保持一致。

### Decision: Commit 只在 Commit tick 阶段写事实

Commit 系统只在 `TickPipelineEvent.Flags` 包含 `Commit` 时运行。`BehaviorVm` 阶段可以生成请求、解析、仲裁和计划，但不能写 `GridPosition`。GridSpatialIndex 继续在 TickEnd 或已授权阶段重建快照。

### Decision: 第一版只做 GridPosition

第一版只提交 `GridPosition`，因为当前 Grid 事实和空间索引已经存在，且 roadmap 中 Commit v0 明确是“只写 GridPosition，并通过 request-result lifecycle 产生 BehaviorResult”。

后续扩展需要单独 proposal：

```text
Tag / Attribute / Effect commit
Tree / Graph structure commit
Destroy commit
Trace / tick delta
Plan Arbitration
```

### Decision: Commit 失败不写部分事实

如果计划目标不可用、request 已 terminal、缺少 accepted intent、计划 tick 不匹配、当前值不符合 expected `FromCell`，Commit 必须失败并不写任何 `GridPosition`。失败只标记 terminal，最终 result 由 lifecycle 创建。

## Risks / Trade-offs

- Trade-off: 先定义计划契约会比直接写 GridPosition 多一层数据。收益是 Commit 与 Consequence Resolve 解耦，后续 move / push / rebound 不会把事实写入口散到多个系统。
- Risk: 在 Consequence Resolve 未实现前，Commit v0 看起来像“孤立系统”。缓解：实现阶段用 EditMode 直接构造待提交计划，只验证 Commit 契约，不声称形成完整移动闭环。
- Risk: Commit 成功 result 和 GA result branch 并行开发时字段会冲突。缓解：Commit 只写 `BehaviorRequestTerminal` / `BehaviorResult` 现有结果语义；`ReasonId` 或 LastResult 由 `add-behavior-program-result-branching` 管理。
- Risk: 多个计划同时写同一 entity。缓解：Commit v0 要求输入已通过计划仲裁；如果同 tick 检测到同一 target 的多个未提交计划，确定性失败或只允许上游产生单计划，不能靠 query 顺序选 winner。

## Migration Plan

1. 新增 Commit 计划和状态组件。
2. 新增 Commit system group 和 GridPosition commit system。
3. 将 Commit system group 接入 TickCommitSystemGroup，明确通过 `Commit` tick 授权写事实；request-result lifecycle 仍在后续 BehaviorVm 授权阶段统一生成 `BehaviorResult`。
4. 成功提交时写 `GridPosition` 与 terminal success。
5. 失败时只写 terminal failure。
6. 补充 EditMode 测试覆盖成功、失败、tick 授权、生命周期回链和权威事实边界。
7. 更新 Goal / Path 和手动验证步骤。

## Open Questions

- Commit 成功的 terminal reason 是否需要新增 `CommitSucceeded`，还是保持 `None` 并用 `BehaviorResultKind.Succeeded` 表达成功即可？建议第一版不新增成功 reason，避免和 result branch 的 `ReasonId` 契约打架。
- Commit plan 的来源标记是否需要区分 test-only、consequence resolve、plan arbitration？建议第一版只保留简单 `SourceId` / `PlanTick`，Trace 后续再扩展。

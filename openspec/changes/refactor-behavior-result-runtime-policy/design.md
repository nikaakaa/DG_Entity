# Design

## Context

`BehaviorResultResolveSystem` 在 `BehaviorVm` 阶段把 ready `BehaviorResult` 喂回 `BehaviorRuntime`，必要时把不可消费的 result 标 `BehaviorResultClosed`。`BehaviorRequestResultCleanupSystem` 在 `Cleanup` 阶段先扫一次孤儿 result 标 closed（`CloseOrphanResults`），再销毁 consumed / closed 的 result 和 terminal-emitted 的 request。两套代码都在判断同一件事：当前 tick `BehaviorResult` 与某个 `BehaviorRuntime` 的关系是否仍然成立。

两份代码的分支结构几乎完全相同：

```
找不到 Runtime                              → Closed(RuntimeMissing)
runtime.State 是 terminal                   → Closed(RuntimeTerminal)
runtime.State == WaitingForRequest 且 wait 不匹配 → Closed(RequestMismatch)
其他 (Running / WaitingForTick / 等)        → Closed(RuntimeNotWaiting)
```

差别只是被调用的时机和未到 `ReadyTick` 时的处理方式：Resolve 看到 `ReadyTick > currentTick` 就跳过，不打标记；Cleanup 也跳过。决策是一份，时机是两个。

`Cleanup` 现在的命名只反映销毁，不反映决策，让重叠更不显眼。

## Goals / Non-Goals

- Goals
  - 把 "Result 与 Runtime 是否还有关系" 的决策抽成单点共享函数。
  - 让 Resolve 和 Cleanup 各自只在自己时机调一次决策，不再各自维护一份 if/else。
  - 重命名 Cleanup → Retirement，使 "打 Closed 标记 + 销毁 retired entity" 在同一收尾语义下统一。
  - 保持现有 tick / flag 时序、ResultKind / Reason 集合和测试断言。
- Non-Goals
  - 不接 `EntityLifecycle.TryRequestDestroy` 替换直接 `DestroyEntity`（保留独立改造空间）。
  - 不改变 Lifecycle 的 ReadyTick 推导规则（`request.CreatedTick == currentTick ? currentTick + 1 : currentTick`）。
  - 不引入新的 ResultKind / CloseReason 枚举值。
  - 不调整系统所在 system group / UpdateBefore / UpdateAfter。
  - 不改 Trace、Push 派生、Plan / Commit 等其他职责不明问题（属于另一组 change）。

## Decisions

### Decision 1: 共享决策表的形状

新增 `BehaviorResultRuntimePolicy.Decide`：

```csharp
public enum BehaviorResultDecision : byte
{
    TooEarly,
    Deliver,
    Close
}

public static class BehaviorResultRuntimePolicy
{
    public static BehaviorResultDecision Decide(
        EntityManager entityManager,
        Entity resultEntity,
        BehaviorResult result,
        uint currentTick,
        out Entity runtimeEntity,
        out BehaviorWaitRequest wait,
        out BehaviorResultCloseReason closeReason);
}
```

- 已 `BehaviorResultConsumed` / `BehaviorResultClosed` 的 result：调用方不应再把它送进 `Decide`，由 Resolve / Retirement 自己在外层先过滤（保留现状）。
- `result.ReadyTick > currentTick` → `TooEarly`，`runtimeEntity = Entity.Null`、`closeReason = None`。
- 找不到 runtime → `Close(RuntimeMissing)`。
- runtime terminal（`Finished` / `Failed` / `Interrupted`）→ `Close(RuntimeTerminal)`。
- runtime 非 `WaitingForRequest`、或缺 `BehaviorWaitRequest` → `Close(RuntimeNotWaiting)`。
- runtime `WaitingForRequest` 且 wait `RequestId` ≠ result `RequestId` → `Close(RequestMismatch)`。
- 其他 → `Deliver`，`runtimeEntity` / `wait` 输出。

返回的 `wait` 让 Resolve 不必再单独读一次 `BehaviorWaitRequest`。

### Decision 2: 调用点

- Resolve：循环里直接调 `Decide`。`TooEarly` → `continue`；`Deliver` → 调原 `ResolveResult` 路径 + `MarkResultConsumed`；`Close` → `MarkResultClosed(closeReason)`。
- Retirement.RetireOrphanResults：循环里调 `Decide`。`TooEarly` → 跳过；`Close` → `MarkResultClosed(closeReason)`；`Deliver` → 跳过并记录一条诊断 trace（理论不应出现，因为 Resolve 在同 tick 早跑过）。诊断不上 assert，只在结构层用 `BehaviorTraceWriter.Append` 记录到 retirement 关联实体可读处或写日志，避免阻塞流水线。

### Decision 3: 重命名而不是拆分

把 `BehaviorRequestResultCleanupSystem` 重命名为 `BehaviorRequestResultRetirementSystem`，仍然包含 `RetireOrphanResults` + `CleanupConsumedRequests` + `CleanupConsumedResults` + `CleanupClosedResults`。理由：

- 拆成两个系统会引入额外的 system group 边界与 UpdateBefore / UpdateAfter 关系，收益不抵成本。
- 决策抽出后，`RetireOrphanResults` 已不再重复实现决策，仅是"在 retirement 时机问一遍 policy"，跟销毁同属"收尾"语义。
- 命名同时覆盖 "把还活着的 retire（标 closed）" 与 "把 retired 的清掉" 两步，名实相符。

### Decision 4: 不接 DeferredDestroy

`BehaviorRequestResultRetirementSystem` 仍直接 `EntityManager.DestroyEntity(...)`。理由：

- 现有 `Count<BehaviorRequest>()` / `Count<BehaviorResult>()` 测试断言依赖立即销毁（销毁延迟一帧会让若干 EditMode 测试偏差）。
- Behavior 内部 entity 当前没有外部 reference 需要 `EntityDestroying` / `EntityDestroyed` 事件。
- 该统一可作为后续独立 OpenSpec 推进，不绑在本次决策抽离上。

## Risks / Trade-offs

- 风险：抽函数时漏一个分支或写反 `terminal vs non-terminal` 判断 → 行为偏离现状。
  - 缓解：先把现状两份代码并列，再写出决策表，最后对照实现；新增 `BehaviorResultRuntimePolicyTests` 覆盖每个分支。
- 风险：Retirement 系统重命名导致引用 `BehaviorRequestResultCleanupSystem` 的测试 / 文档断链。
  - 缓解：搜索 EditMode 测试 / Path 文档全量替换；重命名后 `openspec validate --strict --no-interactive` 与现有测试套全跑一次。
- 取舍：Retirement 内 `Deliver` 分支是诊断性的，不抛 assert。这避免主链路被 retirement 时序异常打断，但代价是这条诊断仅用于发现 Resolve / Retirement 顺序回归。

## Migration Plan

1. 添加 `BehaviorResultRuntimePolicy` 与单测。
2. 改 `BehaviorResultResolveSystem` 调 policy；run EditMode 测试套全绿后再继续。
3. 重命名 `BehaviorRequestResultCleanupSystem` → `BehaviorRequestResultRetirementSystem`，文件名 / 类名 / 引用同步更新；改 `RetireOrphanResults` 调 policy。
4. 更新 Path 文档引用、双向链接。
5. 全量跑 `openspec validate --all --strict --no-interactive` + EditMode 测试套。

回滚：纯重构，按 git 单提交回滚即可。

## Open Questions

- Retirement 的 `Deliver` 诊断分支是否要写 trace？倾向 `BehaviorTraceWriter.Append` 关联到 result 的 `RequestEntity`（如还存在），写一条 `RequestLifecycle / Failed`，Detail = `RetireDeliverDiagnosis`。如果 `RequestEntity` 已销毁则跳过。本次实现中保持这一形式；如有反对意见可在实现阶段调整。

# Change: 抽出 BehaviorResultRuntimePolicy 并重命名 Cleanup 为 Retirement

## Why

当前 `BehaviorResultResolveSystem` 与 `BehaviorRequestResultCleanupSystem.CloseOrphanResults` 各自实现了一份 "Result 与 Runtime 是否还有关系" 的决策逻辑，分支结构几乎一字不差（`RuntimeMissing` / `RuntimeTerminal` / `RuntimeNotWaiting` / `RequestMismatch`）。一旦 Runtime 状态机扩展或 wait 语义变化，必须同步修改两处，漏改一处就会让 Resolve 与孤儿 retirement 行为分裂。同时 `BehaviorRequestResultCleanupSystem` 当前承担两件事：给孤儿 `BehaviorResult` 打 `BehaviorResultClosed` 标记（决策），以及销毁已 consumed / closed 的 request / result（清理）。系统名字只反映清理，不反映决策，加深了与 Resolve 的语义重叠。

## What Changes

- 抽出共享的纯函数 / 决策表 `BehaviorResultRuntimePolicy.Decide(...)`，给定 `BehaviorResult` 与 simulation tick，返回 `TooEarly / Deliver / Close(reason)` 三态决策与匹配的 runtime entity。
- `BehaviorResultResolveSystem` 改为调用 `BehaviorResultRuntimePolicy.Decide`，根据返回值分别 `continue` / 喂 runtime + `MarkResultConsumed` / `MarkResultClosed(reason)`。不改变它当前的 tick / flag 时序。
- `BehaviorRequestResultCleanupSystem` 重命名为 `BehaviorRequestResultRetirementSystem`，并把 `CloseOrphanResults` 改写为调用同一份 `BehaviorResultRuntimePolicy.Decide`：`TooEarly` 跳过、`Close(reason)` 标记 closed、`Deliver` 视为诊断异常（理论上 Resolve 应已处理）。系统仍在 `Cleanup` flag 下跑，仍直接 `EntityManager.DestroyEntity(...)` 销毁 consumed / closed entity，不接 `EntityLifecycle.TryRequestDestroy` 以避免影响现有 `Count<BehaviorRequest>` / `Count<BehaviorResult>` 测试时序。
- 调整文档：`docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 引用新的系统名，记录决策点单点化与 retirement 命名。
- 不引入新 tick flag、不改变现有 ResultKind / Reason 集合、不改变 Lifecycle 创建 Result 的 ReadyTick 计算、不接 DeferredDestroy。

## Impact

- Affected specs: `behavior-request-lifecycle`
- Affected code:
  - `Service/Behavior/Pipeline/Result/Systems/BehaviorResultResolveSystem.cs`
  - `Service/Behavior/Pipeline/Request/Lifecycle/Systems/BehaviorRequestResultCleanupSystem.cs`（重命名为 `BehaviorRequestResultRetirementSystem.cs`）
  - 新增 `Service/Behavior/Pipeline/Result/BehaviorResultRuntimePolicy.cs`
- Affected tests:
  - `BehaviorRequestLifecycleTests`、`BehaviorClaimArbitrationTests`、`BehaviorClaimCandidateTests`、`BehaviorConsequencePlanTests`、`BehaviorCommitTests`、`BehaviorMovePushTests`、`MovePushDebugPlayerControlTests`、`RuntimeWorldEditorTests` 引用 `Count<BehaviorResult>()` 的断言：保持原 tick / flag 时序，断言不应需要调整。
  - 新增 `BehaviorResultRuntimePolicyTests`，对 Decide 决策表逐分支单测。
- Affected docs: `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 双向链接保持。

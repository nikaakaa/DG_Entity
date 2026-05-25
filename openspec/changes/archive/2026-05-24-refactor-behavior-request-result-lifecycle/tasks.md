## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始改 C# 实现。
- [x] 0.2 确认本 change 只重构 request/result 生命周期，不实现 claim、arbitration、commit 业务。
- [x] 0.3 确认后续与生命周期相关的修正统一写入本 change，不另开分裂路径。

## 1. 红线测试：真实系统顺序

- [x] 1.1 新增 EditMode 测试，使用真实 `TickServiceSystemGroup` 或等价系统组顺序跑 Behavior VM 服务阶段。
- [x] 1.2 测试 runtime 在 tick T 创建 request 后，resolver / lifecycle 能在同 tick T 处理该 request。
- [x] 1.3 测试 lifecycle 在 tick T 产出的 result 不会在 tick T 再恢复同一 runtime。
- [x] 1.4 测试 tick T+1 的 `BehaviorVm` 授权会消费 tick T 已 ready 的 matching result。
- [x] 1.5 保留局部 `ReadyTick` 测试，证明即使手动错序调用 result resolve，也不会消费未 ready result。

## 2. 系统顺序重构

- [x] 2.1 调整 `BehaviorResultResolveSystem`，使其在 `BehaviorProgramRuntimeAdvanceSystem` 之前消费上一轮 ready result。
- [x] 2.2 调整 `BehaviorProgramRuntimeAdvanceSystem`，使其在 resolver 主系统之前创建本 tick request。
- [x] 2.3 调整 `BehaviorPropagationResolverSystem` 和 concrete strategy systems，保证它们在 runtime advance 后、lifecycle 前运行。
- [x] 2.4 调整 `BehaviorRequestResultLifecycleSystem`，使其在 resolver strategy systems 后、cleanup 前运行。
- [x] 2.5 调整 `BehaviorRequestResultCleanupSystem`，使其在 lifecycle 后运行且不早于 result resolve。
- [x] 2.6 运行真实系统顺序测试，确认调度顺序与设计一致。

## 3. Result 消费与关闭语义

- [x] 3.1 定义 result 关闭状态和关闭原因，或明确复用现有 consumed 状态的临时语义。
- [x] 3.2 让 kernel 对 waiting runtime 的 matching ready result 执行正常 consumed。
- [x] 3.3 让 kernel 对 terminal runtime 的 matching ready result 执行 close，不恢复 runtime。
- [x] 3.4 让 cleanup 对 orphan ready result 执行 close 或清理，不永久保留。
- [x] 3.5 测试 `Finished`、`Failed`、`Interrupted` runtime 的 stale result 会被关闭或清理。
- [x] 3.6 测试找不到 runtime / 找不到 waiting request 的 orphan result 会被关闭或清理。
- [x] 3.7 测试没有 `BehaviorVm` 授权时 result 不会被 consumed 或 closed。

## 4. Request cleanup 语义

- [x] 4.1 移除不可观察的 `BehaviorRequestProcessed`，或改成两阶段可观察状态。
- [x] 4.2 测试 terminal request 只有在其 final result consumed 或 closed 后才会被 cleanup。
- [x] 4.3 测试 cleanup 不恢复 runtime。
- [x] 4.4 测试 cleanup 不写 `GridPosition`、`TreeChild`、`GraphEdge`、`BodyMember`、`PendingDestroy`。

## 5. Duplicate 与 conflict

- [x] 5.1 定义同 `RequestId` 已有 result 的幂等判断规则。
- [x] 5.2 定义同 `RequestId` 已有 result 但 kind/reason 冲突时的显式 conflict 状态。
- [x] 5.3 修改 lifecycle duplicate suppression，禁止静默吞掉冲突。
- [x] 5.4 测试一致 duplicate 不重复发 result。
- [x] 5.5 测试冲突 duplicate 会标记 conflict，且不会恢复 runtime 或清理 request。

## 6. Resolver 失败细节

- [x] 6.1 为 terminal outcome 增加 resolver 细节字段，或使用等价结构保留 `BehaviorResolveStatus`。
- [x] 6.2 修改 resolver 输出，使 `MissingTarget`、`MissingScopeBody`、`NoCandidate`、`MissingStrategy`、`AmbiguousStrategy`、`MissingScope`、`AmbiguousScope` 能进入最终 result reason/detail。
- [x] 6.3 测试各 resolver 失败状态的最终 `BehaviorResult` 能区分具体失败细节。
- [x] 6.4 确认 resolver 仍不直接创建 `BehaviorResult`，只标记 request terminal。

## 7. 回归测试

## 7. 组件目录归属

- [x] 7.1 新建或确认 `Component/Service/Behavior/Runtime/` 目录只承载 runtime 执行状态、定义、栈、等待状态和 request sequence。
- [x] 7.2 新建或确认 `Component/Service/Behavior/Request/` 目录承载 `BehaviorRequest`、`BehaviorRequestId`、`BehaviorRequestTypeId`。
- [x] 7.3 将 `BehaviorResultKind`、`BehaviorResult` 作为 request 回链放入 Request 目录，暂不提前拆独立 Result 目录。
- [x] 7.4 将 `BehaviorRequestTerminal`、`BehaviorRequestTerminalReason`、result consumed/closed、lifecycle conflict 等生命周期组件放入 Request 目录下的 lifecycle 组件文件。
- [x] 7.5 确认 Resolver 目录不包含 `BehaviorRequest` / `BehaviorResult` 公共 envelope，只保留 resolver 声明、候选和输出组件。
- [x] 7.6 更新 asmdef / AOT generic registration / meta 文件影响，保证 Unity 导入和编译稳定。
- [x] 7.7 运行相关编译和 EditMode 测试，确认目录拆分没有改变行为。

## 8. 回归测试

- [x] 8.1 运行 `BehaviorRequestLifecycleTests`。
- [x] 8.2 运行 `BehaviorRuntimeKernelTests`。
- [x] 8.3 运行 `BehaviorProgramRuntimeFoundationTests`。
- [x] 8.4 运行 `BehaviorPropagationResolverTests`。
- [x] 8.5 运行全量 Unity EditMode 测试。

## 9. 文档

- [x] 9.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 的系统顺序、组件目录归属、result close、duplicate conflict 和测试清单。
- [x] 9.2 检查 `docs/Path/Infrastructure/Event/transient-event-path.md` 是否需要同步 result lifecycle 与 transient event 的边界说明。
- [x] 9.3 递归检查相关 Path 双向依赖。
- [x] 9.4 运行 Path dependency checker。

## 10. 验证

- [x] 10.1 运行 `openspec validate refactor-behavior-request-result-lifecycle --strict --no-interactive`。
- [x] 10.2 已在 Path 文档写清手动端到端验证步骤：在 Unity 中创建一个两步行为，第一步生成 request，确认 tick T 产生 request 和 final result，tick T 不恢复 runtime，tick T+1 才按 matching result 恢复。
- [x] 10.3 已在 Path 文档写清手动端到端验证步骤：创建 terminal runtime、orphan result、duplicate conflict 场景，确认不会恢复 runtime，且 cleanup 后没有长期残留 request/result。

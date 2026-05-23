## 0. 前置确认

- [ ] 0.1 确认本 change 已被用户批准后再开始实现。
- [ ] 0.2 确认本 change 只实现最小 Behavior Runtime Kernel v0。
- [ ] 0.3 确认本 change 不实现 RequestId 分配。
- [ ] 0.4 确认本 change 不生成 BehaviorRequest / MoveRequest。
- [ ] 0.5 确认本 change 不实现 tick wait、same-tick continuation、strategy 注册、resolver、rigid 位移、push、仲裁、Motion Resolve 或 Commit。

## 1. 组件与目录

- [ ] 1.1 在 `Component/Service/Behavior` 下新增 Behavior runtime kernel 组件文件。
- [ ] 1.2 新增 `BehaviorRuntime`，记录 owner 或等价最小运行时归属。
- [ ] 1.3 新增 `BehaviorRuntimeState`，表达 Running / WaitingForRequest / Finished / Failed / Interrupted。
- [ ] 1.4 新增 `BehaviorRequestId` 或等价 request id 值类型。
- [ ] 1.5 新增 `BehaviorWaitRequest`，记录等待中的 RequestId。
- [ ] 1.6 新增 `BehaviorResult`，记录 RequestId、result kind、reason。
- [ ] 1.7 确认所有新增 ECS component 满足 unmanaged 约束。

## 2. Result 匹配恢复

- [ ] 2.1 新增 Behavior result resolve system，挂在 Service / Behavior 对应系统组。
- [ ] 2.2 system 必须要求 `TickPipelineEvent` 存在。
- [ ] 2.3 只有 `TickPipelineEvent.Flags` 包含 `BehaviorVm` 时，system 才处理 Result。
- [ ] 2.4 runtime 为 `WaitingForRequest` 且 RequestId 匹配 Result 时恢复状态。
- [ ] 2.5 `Succeeded` Result 使 runtime 恢复到 `Running`。
- [ ] 2.6 `Failed` / `Rejected` / `Blocked` Result 使 runtime 进入 `Failed`。
- [ ] 2.7 RequestId 不匹配的 Result 不改变 runtime 状态。
- [ ] 2.8 `Finished` / `Failed` / `Interrupted` runtime 忽略旧 Result。
- [ ] 2.9 无 `BehaviorVm` flag 时，Result 不恢复 runtime。

## 3. 权威事实边界

- [ ] 3.1 kernel 不直接写 `GridPosition`。
- [ ] 3.2 kernel 不直接写 `TreeChild`。
- [ ] 3.3 kernel 不直接写 `GraphEdge`。
- [ ] 3.4 kernel 不直接写 `BodyMember`。
- [ ] 3.5 kernel 不直接写 `PendingDestroy` 或 `DestroyRequest`。
- [ ] 3.6 kernel 不调用 `TransientEventWriter`。
- [ ] 3.7 kernel 不调用 `EntityLifecycle.TryRequestDestroy`。
- [ ] 3.8 kernel 不创建 Relation CRUD 的并行入口。

## 4. EditMode 测试

- [ ] 4.1 测试 `BehaviorRuntime_StartsInRunningState`。
- [ ] 4.2 测试 `BehaviorRuntime_MatchingResultResumesWaitingRuntime`。
- [ ] 4.3 测试 `BehaviorRuntime_DifferentResultIsIgnored`。
- [ ] 4.4 测试 `BehaviorRuntime_FailedResultFailsWaitingRuntime`。
- [ ] 4.5 测试 `BehaviorRuntime_RejectedResultFailsWaitingRuntime`。
- [ ] 4.6 测试 `BehaviorRuntime_BlockedResultFailsWaitingRuntime`。
- [ ] 4.7 测试 `BehaviorRuntime_TerminalStateIgnoresStaleResult`。
- [ ] 4.8 测试 `BehaviorRuntime_ResultWaitsWithoutBehaviorVmFlag`。
- [ ] 4.9 测试 `BehaviorRuntime_DoesNotWriteWorldFactsDirectly`。

## 5. 文档

- [ ] 5.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，记录 kernel v0 已实现路径、组件、流程和未实现内容。
- [ ] 5.2 如需要，新增 `docs/Path/Service/Behavior/behavior-runtime-kernel-path.md`。
- [ ] 5.3 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md`，说明 `BehaviorVm` flag 被 kernel v0 用于 Result 恢复授权。
- [ ] 5.4 更新 `docs/Path/Infrastructure/Event/transient-event-path.md`，说明 Behavior Result v0 是跨 tick 等待状态，不依赖 transient event 存活。
- [ ] 5.5 递归检查并维护 Path 双向依赖。

## 6. 验证

- [ ] 6.1 运行相关 Unity EditMode 测试。
- [ ] 6.2 运行全量 Unity EditMode 测试。
- [ ] 6.3 运行 Path dependency checker。
- [ ] 6.4 运行 `openspec validate add-behavior-runtime-kernel --strict --no-interactive`。
- [ ] 6.5 提供手动端到端验证步骤：创建 WaitingForRequest runtime，写入匹配 Result，推进 BehaviorVm tick 后确认 runtime 恢复；写入不匹配 Result 或无 BehaviorVm tick 时确认 runtime 不恢复；终态 runtime 收到旧 Result 不恢复。

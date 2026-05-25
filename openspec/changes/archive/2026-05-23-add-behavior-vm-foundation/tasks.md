## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认本 change 实现 GA-like Behavior Program Runtime Foundation，不实现 GE-like effect / commit。
- [x] 0.3 确认本 change 不实现行为树、if 条件求解、selector、sequence 或 decorator。
- [x] 0.4 确认本 change 不实现 resolver 读取 Tree / Graph / Body / Tile / Contact。
- [x] 0.5 确认本 change 不实现 arbitration、slot、Plan / Motion、move、push、force 或 commit。
- [x] 0.6 确认本 change 不直接写 Domain 权威事实或 Destroy 权威事实。
- [x] 0.7 确认本 change 不提供可玩场景端到端入口，验证以 Unity EditMode 和源码边界检查为准。
- [x] 0.8 确认本 change 不实现 Result consumed / cleanup；后续单独开 `behavior-result-lifecycle`。

## 1. 运行时实体与栈

- [x] 1.1 新增或整理 Runtime 目录下的行为程序运行时组件文件。
- [x] 1.2 新增 `BehaviorRuntimeId`。
- [x] 1.3 扩展或新增 `BehaviorRuntime`，记录 Owner、Anchor、State。
- [x] 1.4 新增 `BehaviorDefinitionRef` 或等价配置引用。
- [x] 1.5 新增 `BehaviorStackFrame` buffer，存储 Program / Step / Return / LocalBase 等执行现场。
- [x] 1.6 新增 `BehaviorRequestSequence`，记录 runtime-local request sequence。
- [x] 1.7 确认栈只存 runtime entity，不存 Owner / Anchor / Tile entity。
- [x] 1.8 测试一个 Owner 可同时拥有多个 runtime，且栈互不干扰。
- [x] 1.9 确认所有新增 ECS component / buffer 满足 unmanaged 约束。

## 2. 行为定义与步骤策略

- [x] 2.1 新增第一版 `BehaviorDefinition` ECS entity 标记或等价配置定义组件。
- [x] 2.2 新增 `BehaviorStep` dynamic buffer 或等价 step 配置数据。
- [x] 2.3 新增 `BehaviorStepAdvanceMode`，表达 SameTick / NextTick / WaitTicks / WaitRequest / Finish / Fail。
- [x] 2.4 新增 runtime 每 tick 最大 step 预算字段或配置。
- [x] 2.5 新增 world 行为推进最大 step 预算字段或配置。
- [x] 2.6 确认第一版 BehaviorDefinition 使用 ECS entity + buffer，不使用 BlobAssetReference 作为本 change 的实现目标。
- [x] 2.7 确认第一版 BehaviorDefinition 可由 EditMode 测试直接构造，后续再接 Luban 表。
- [x] 2.8 确认不引入行为树、if、selector、sequence 作为第一版 step 语义。

## 3. 确定性 RequestId

- [x] 3.1 定义 `BehaviorStartRequest` 携带 `BehaviorRuntimeId`。
- [x] 3.2 runtime 创建时从 `BehaviorStartRequest` 落地 `BehaviorRuntimeId`。
- [x] 3.3 确认 runtime id 不从 Unity Entity.Index、随机数或 GUID 派生。
- [x] 3.4 定义 `BehaviorRequestId` 使用 RuntimeId + LocalSequence。
- [x] 3.5 创建 request 时使用 runtime 的 `BehaviorRequestSequence.Next`。
- [x] 3.6 创建 request 后 deterministic 地递增 local sequence。
- [x] 3.7 可选记录 `CreatedTick` 用于排序 / 调试，但不作为唯一性核心。
- [x] 3.8 测试 request id 不依赖 Unity Entity.Index、随机数或 GUID。

## 4. Request yield

- [x] 4.1 新增 `BehaviorRequest`。
- [x] 4.2 新增最小 `BehaviorRequestKind` 或 Intent / Payload 字段。
- [x] 4.3 request step 执行时创建 `BehaviorRequest` entity。
- [x] 4.4 request step 执行时给 runtime 写入 `BehaviorWaitRequest`。
- [x] 4.5 request step 执行时把 runtime 设为 `WaitingForRequest`。
- [x] 4.6 request step 不解析目标、不仲裁、不提交事实。

## 5. Tick wait

- [x] 5.1 新增 `BehaviorWaitTick`。
- [x] 5.2 wait tick step 使用 `SimulationTick.Value + N` 记录 ResumeTick。
- [x] 5.3 `SimulationTick.Value` 未达到 ResumeTick 时 runtime 不恢复。
- [x] 5.4 `SimulationTick.Value` 达到 ResumeTick 且 `BehaviorVm` 授权时 runtime 可恢复 Running。
- [x] 5.5 不使用 Unity frame 或本地递减计数表达 wait tick。

## 6. Advancement system

- [x] 6.1 新增 Behavior program runtime advancement system。
- [x] 6.2 system 必须 `RequireForUpdate<TickPipelineEvent>`。
- [x] 6.3 只有 `TickPipelineEvent.Flags` 包含 `BehaviorVm` 时才推进 runtime。
- [x] 6.4 只推进 `BehaviorRuntime.State == Running` 的 runtime。
- [x] 6.5 SameTick step 可在同 tick 继续，但受 runtime / world 预算限制。
- [x] 6.6 NextTick step 记录下一步后停止本 tick 推进。
- [x] 6.7 Finish step 把 runtime 设为 `Finished`。
- [x] 6.8 Fail step 把 runtime 设为 `Failed`。
- [x] 6.9 budget 耗尽时停止推进，避免无限循环。

## 7. Result resume

- [x] 7.1 保持 `BehaviorResult` 作为跨 tick 状态组件。
- [x] 7.2 匹配 result 可恢复 `WaitingForRequest` runtime。
- [x] 7.3 result 恢复后是否同 tick 继续由配置策略和预算决定。
- [x] 7.4 terminal runtime 忽略 stale result。
- [x] 7.5 Result 生命周期 / consumed / cleanup 不纳入本 change，记录为后续 `behavior-result-lifecycle` 独立切片。

## 8. Interrupt

- [x] 8.1 新增或扩展 `BehaviorControlRequest` 表达 interrupt。
- [x] 8.2 interrupt 只把 runtime 设为 `Interrupted`。
- [x] 8.3 interrupt 不直接取消外部 world request。
- [x] 8.4 interrupt 不销毁 Owner / Anchor。
- [x] 8.5 interrupted runtime 收到旧 result 时不恢复。

## 9. 权威事实边界

- [x] 9.1 Program Runtime 不直接写 `GridPosition`。
- [x] 9.2 Program Runtime 不直接写 `TreeChild`。
- [x] 9.3 Program Runtime 不直接写 `GraphEdge`。
- [x] 9.4 Program Runtime 不直接写 `BodyMember`。
- [x] 9.5 Program Runtime 不直接写 `PendingDestroy` 或 `DestroyRequest`。
- [x] 9.6 Program Runtime 不调用 `TransientEventWriter`。
- [x] 9.7 Program Runtime 不调用 `EntityLifecycle.TryRequestDestroy`。
- [x] 9.8 Program Runtime 不调用 Relation Protocol CRUD。

## 10. EditMode 测试

- [x] 10.1 测试 `BehaviorProgramRuntime_StackLivesOnRuntimeEntity`。
- [x] 10.2 测试 `BehaviorProgramRuntime_OwnerCanHaveMultipleRuntimeStacks`。
- [x] 10.3 测试 `BehaviorProgramRuntime_SameTickStepContinuesWithinBudget`。
- [x] 10.4 测试 `BehaviorProgramRuntime_NextTickStepStopsCurrentTick`。
- [x] 10.5 测试 `BehaviorProgramRuntime_BudgetStopsInfiniteContinuation`。
- [x] 10.6 测试 `BehaviorProgramRuntime_WaitTicksUsesSimulationTick`。
- [x] 10.7 测试 `BehaviorProgramRuntime_RuntimeIdUsesStartRequestValue`。
- [x] 10.8 测试 `BehaviorProgramRuntime_RequestIdUsesRuntimeLocalSequence`。
- [x] 10.9 测试 `BehaviorProgramRuntime_RequestStepCreatesRequestAndWaits`。
- [x] 10.10 测试 `BehaviorProgramRuntime_ResultResumeCanSameTickContinueWhenConfigured`。
- [x] 10.11 测试 `BehaviorProgramRuntime_ResultResumeWaitsWhenStrategyRequiresNextTick`。
- [x] 10.12 测试 `BehaviorProgramRuntime_InterruptSetsInterrupted`。
- [x] 10.13 测试 `BehaviorProgramRuntime_DoesNotWriteWorldFactsDirectly`。

## 11. 文档

- [x] 11.1 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`，记录 GA-like Program Runtime、运行栈、配置驱动推进和 GE/effect 边界。
- [x] 11.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，记录下一步 Program Runtime 路径、边界和未实现内容。
- [x] 11.3 更新 Tick Path，说明 BehaviorVm flag 后续授权 result recovery、tick wait resume 和 program advancement。
- [x] 11.4 更新 Event Path，说明 Program Runtime 不新增 event 分发路径，BehaviorResult 仍为跨 tick 状态。
- [x] 11.5 更新 Relation / Body 相关 Path，说明 Program Runtime 不消费 Domain relation 视图，resolver 后续独立实现。
- [x] 11.6 递归检查并维护 Path 双向依赖。

## 12. 验证

- [x] 12.1 运行相关 Unity EditMode 测试。
- [x] 12.2 运行全量 Unity EditMode 测试。
- [x] 12.3 运行 Path dependency checker。
- [x] 12.4 运行 `openspec validate add-behavior-vm-foundation --strict --no-interactive`。
- [x] 12.5 明确验证限制：本 change 仍无玩家输入、resolver、arbitration、commit 或场景玩法入口；用户无需手动端到端测试，当前可验证项是 Unity EditMode 测试和源码边界检查。

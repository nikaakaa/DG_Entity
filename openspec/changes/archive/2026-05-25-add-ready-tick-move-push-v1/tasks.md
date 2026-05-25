## 0. 前置确认

- [x] 0.1 确认 `refactor-behavior-service-explicit-boundaries` 已完成、测试并归档。
- [x] 0.2 确认本 change 只实现分 tick Move / Push request 连锁。
- [x] 0.3 确认本 change 不实现同 tick `AtomicPushChain`。
- [x] 0.4 确认本 change 不实现 `PushBackfill` / 回传提交。
- [x] 0.5 确认本 change 不让 source request 等待 downstream request 成败。
- [x] 0.6 确认本 change 不实现传送带、风场、自动球或 PushOnEnter。
- [x] 0.7 确认本 change 不实现 PushVector 合成 / 抵消。
- [x] 0.8 确认本 change 不新增 EventBus、独立 Motion 层或 Commit 旁路。
- [x] 0.9 确认本 change 使用数据驱动 ECS 写法，不写 `MoveController.Push()` 或对象递归调用链。

## 1. Request 类型与输入契约

- [x] 1.1 定义 move request type id 的测试 / v1 常量。
- [x] 1.2 定义 push request type id 的测试 / v1 常量。
- [x] 1.3 定义 `BehaviorPushRequestInput` 或等价 typed input。
- [x] 1.4 `BehaviorPushRequestInput` 记录 direction。
- [x] 1.5 `BehaviorPushRequestInput` 记录 source request id。
- [x] 1.6 `BehaviorPushRequestInput` 记录 source entity 或 push source。
- [x] 1.7 `BehaviorPushRequestInput` 记录 causality 样本或最小调试字段。
- [x] 1.8 确认 push input 不是权威事实，Commit 不读取它。

## 2. 后续 PushRequest 调度数据

- [x] 2.1 定义 `BehaviorRequestReadyTick` 或等价 gate 组件。
- [x] 2.2 ready tick gate 组件记录 ready tick。
- [x] 2.3 ready tick gate 组件只附着在标准 `BehaviorRequest` 上。
- [x] 2.4 定义后续 push request 的 source / causality 组件或字段。
- [x] 2.5 source / causality 数据记录 source request id。
- [x] 2.6 source / causality 数据记录 source entity 或 push source。
- [x] 2.7 source / causality 数据记录最小调试样本。
- [x] 2.8 定义等价 push request 的 stable sort / deterministic tie-break 所需字段。
- [x] 2.9 确认不存在独立请求载体、buffer 或队列。
- [x] 2.10 确认跨 tick push 所需输入全部以 ECS component / buffer 表达。

## 3. Request ready tick gate

- [x] 3.1 新增或扩展 request gate 系统处理 ready tick。
- [x] 3.2 request gate system 运行在 `BehaviorRequestGateSystemGroup` 或等价 request gate stage。
- [x] 3.3 request gate system 只在 `TickPipelineEvent.Flags` 包含 `BehaviorVm` 时处理。
- [x] 3.4 ready tick 未到时阻止 request 进入 declaration / resolver / claim / consequence / plan / commit。
- [x] 3.5 ready tick 到达时允许标准 `BehaviorRequest` 进入后续行为 stage。
- [x] 3.6 request gate 不创建第二份 request。
- [x] 3.7 request gate 不解析目标、不生成 claim、不生成 plan、不写 `GridPosition`。
- [x] 3.8 request gate 对没有 ready tick gate 组件的 request 保持现有行为。
- [x] 3.9 request gate 对已 terminal request 不做恢复或重开。
- [x] 3.10 增加测试覆盖未到 ready tick 的 request 不被 declaration 消费。
- [x] 3.11 增加测试覆盖到达 ready tick 的 request 继续进入后续 stage。

## 4. Request declaration

- [x] 4.1 新增或扩展 move request declaration 系统。
- [x] 4.2 move declaration 添加显式 `BehaviorGridDisplacementInput`。
- [x] 4.3 move declaration 添加 target scoped body resolver marker。
- [x] 4.4 move declaration 添加 `BehaviorResolveScope<RigidBodyScopeTag>`。
- [x] 4.5 move declaration 添加 claim candidate 所需声明。
- [x] 4.6 新增或扩展 push request declaration 系统。
- [x] 4.7 push declaration 从 `BehaviorPushRequestInput` 转成 grid displacement direction input。
- [x] 4.8 push declaration 添加 target scoped body resolver marker。
- [x] 4.9 push declaration 添加 `BehaviorResolveScope<RigidBodyScopeTag>`。
- [x] 4.10 declaration 不解析目标、不生成 claim、不写事实。

## 5. Move consequence resolve

- [x] 5.1 审查现有 rigid body grid displacement rule，确认可复用空格移动分支。
- [x] 5.2 扩展或新增 move consequence resolve 系统处理 pushable blocker。
- [x] 5.3 目标格为空时仍生成当前 request 的 grid displacement plan。
- [x] 5.4 目标格不可推动 blocker 时写 `BehaviorRequestTerminal(Blocked, ConsequenceBlocked)`。
- [x] 5.5 目标格 pushable blocker 时不生成当前 move 的 downstream 位移 plan。
- [x] 5.6 目标格 pushable blocker 时创建标准 `BehaviorRequest(Push)`。
- [x] 5.7 后续 `BehaviorRequest(Push)` 附加 ready tick gate，默认 `ReadyTick = currentTick + 1`。
- [x] 5.8 当前 move request 写 `BehaviorRequestTerminal(Succeeded, PushRequestCreated)` 或等价 detail。
- [x] 5.9 当前 move request 不等待 downstream push result。
- [x] 5.10 move consequence resolve 不写 `GridPosition`、Tree、Graph、Body、Destroy 或 GameplayTag 权威事实。
- [x] 5.11 move consequence resolve 不直接调用 downstream push resolve。

## 6. Push consequence resolve

- [x] 6.1 push request 到 ready tick 后重新走 resolver / claim。
- [x] 6.2 push 目标格为空时生成当前 push request 的 grid displacement plan。
- [x] 6.3 push 目标格不可推动 blocker 时写 blocked terminal。
- [x] 6.4 push 目标格 pushable blocker 时创建下一跳标准 `BehaviorRequest(Push)`。
- [x] 6.5 当前 push request 不等待下一跳 push result。
- [x] 6.6 downstream push 后续失败时不回滚 upstream request。
- [x] 6.7 push consequence resolve 按当前 tick 的 GridSpatialIndex 和 GridPosition 重新判定。
- [x] 6.8 push consequence resolve 不读取调度 tick 的旧 blocker 快照。
- [x] 6.9 push consequence resolve 不写权威事实。
- [x] 6.10 push consequence resolve 不通过对象本地状态或隐藏队列保存传播链。

## 7. 后续 push request 去重

- [x] 7.1 定义后续 push request 等价 key。
- [x] 7.2 key 包含 ready tick。
- [x] 7.3 key 包含 request type id。
- [x] 7.4 key 包含 push subject 或 push entry。
- [x] 7.5 key 包含 direction。
- [x] 7.6 key 包含 source kind 或等价来源分类。
- [x] 7.7 创建后续 request 前合并等价 push 输出。
- [x] 7.8 代表选择使用 deterministic 顺序。
- [x] 7.9 记录非权威 causality 样本。
- [x] 7.10 去重不增加移动距离。
- [x] 7.11 去重不改变 direction。
- [x] 7.12 v1 不做相反方向抵消。

## 8. Plan / Commit 边界保护

- [x] 8.1 增加测试证明 downstream 位移不进入当前 request plan。
- [x] 8.2 增加测试证明 Plan Arbitration 只处理当前 tick 已生成 plan。
- [x] 8.3 增加测试证明 Commit 不消费 ready tick / causality / dedupe 数据。
- [x] 8.4 增加测试证明 downstream push 仍通过 accepted plan 写 `GridPosition`。
- [x] 8.5 增加测试证明 source request 成功不会因为 downstream blocked 回滚。
- [x] 8.6 增加测试证明后续 push request 由显式 component 承载 ready tick、direction 和 source。

## 9. EditMode 测试

- [x] 9.1 新增 `BehaviorMovePushTests.cs`。
- [x] 9.2 测试 move 到空格生成 plan 并 commit 移动。
- [x] 9.3 测试 move 到不可推动 blocker 返回 blocked。
- [x] 9.4 测试 move 到 pushable blocker 创建带 ready tick 的标准 `BehaviorRequest(Push)`。
- [x] 9.5 测试 move 到 pushable blocker 不在当前 plan 中写 downstream displacement。
- [x] 9.6 测试后续 push request 未到 ready tick 不进入 declaration / resolver / claim / consequence / plan / commit。
- [x] 9.7 测试后续 push request 到 ready tick 后通过 request gate。
- [x] 9.8 测试 ready push 重新经过 resolver / claim / consequence / plan / commit。
- [x] 9.9 测试 push 到空格移动 push subject。
- [x] 9.10 测试 push 到不可推动 blocker blocked。
- [x] 9.11 测试 push 到 pushable blocker 创建下一跳带 ready tick 的标准 `BehaviorRequest(Push)`。
- [x] 9.12 测试 downstream push 使用 ready tick 时的当前 GridPosition / GridSpatialIndex。
- [x] 9.13 测试 downstream blocked 不回滚 upstream succeeded + push-created outcome。
- [x] 9.14 测试等价后续 push request 去重。
- [x] 9.15 测试相反方向后续 push request 不做 vector cancellation。
- [x] 9.16 测试 request gate 不写权威事实。
- [x] 9.17 测试 move / push consequence resolve 不写权威事实。
- [x] 9.18 测试 Commit 仍是唯一 `GridPosition` 写入口。
- [x] 9.19 测试跨 tick push 不依赖独立请求载体、queue 或 controller 调用链。

## 10. 相关回归测试

- [x] 10.1 运行 `BehaviorMovePushTests`。
- [x] 10.2 运行 `BehaviorConsequencePlanTests`。
- [x] 10.3 运行 `BehaviorCommitTests`。
- [x] 10.4 运行 `BehaviorRequestLifecycleTests`。
- [x] 10.5 运行 `BehaviorProgramRuntimeFoundationTests`。
- [x] 10.6 运行 `BehaviorClaimCandidateTests`。
- [x] 10.7 运行 `BehaviorClaimArbitrationTests`。
- [x] 10.8 运行 `BehaviorPropagationResolverTests`。

## 11. 文档更新

- [x] 11.1 更新 `docs/Goal/Service/Behavior/move-push-business-goal.md`。
- [x] 11.2 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`。
- [x] 11.3 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`。
- [x] 11.4 新增或更新 `docs/Path/Service/Behavior/move-push-business-path.md`。
- [x] 11.5 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`。
- [x] 11.6 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`。
- [x] 11.7 递归检查相关 Path 的 `依赖了谁` / `被谁依赖` 双向链路。

## 12. 验证

- [x] 12.1 运行 Path dependency checker。
- [x] 12.2 运行 `openspec validate add-ready-tick-move-push-v1 --strict --no-interactive`。
- [x] 12.3 运行 `openspec validate --all --strict --no-interactive`。
- [x] 12.4 运行全量 Unity EditMode 测试。
- [x] 12.5 如果无法运行 Unity 测试，记录原因和用户手动运行步骤。

## 13. 手动端到端验证

- [x] 13.1 创建 actor，actor 前方为空，输入 move，确认 actor 在 Commit tick 后移动一格。
- [x] 13.2 创建 actor，actor 前方是不可推动 blocker，输入 move，确认 actor 不动且 request blocked。
- [x] 13.3 创建 actor，actor 前方是 pushable box，输入 move，确认当前 tick 创建带 ready tick 的标准 push request，actor 不直接递归推动整条链。
- [x] 13.4 推进到 ready tick，确认 box 的 push request 重新进入行为链。
- [x] 13.5 box 前方为空时，确认 box 在自己的 Commit tick 后移动。
- [x] 13.6 在 ready tick 前移动 box 或改变 blocker，确认后续 push 按新事实重新判定。
- [x] 13.7 创建两个连续 pushable，确认每个 request 只推进一跳或一个明确步骤，不在一个 request 中一次性提交整条链。
- [x] 13.8 确认 downstream blocked 不回滚 upstream succeeded + push-created outcome。
- [x] 13.9 确认整个流程没有绕过 TickPipeline、Plan Arbitration、Commit 或 EntityLifecycle。
- [x] 13.10 确认 Inspector / Entity Debugger 中可以看到标准 `BehaviorRequest(Push)`、ready tick、direction 和 source 数据。


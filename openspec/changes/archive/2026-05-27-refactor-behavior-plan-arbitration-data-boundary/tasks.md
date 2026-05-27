## 1. 前置确认
- [x] 1.1 读取本 change 的 proposal / design / tasks / spec delta。
- [x] 1.2 确认用户已经用 apply 阶段请求进入实现。
- [x] 1.3 运行 `openspec show behavior-consequence-plan --type spec`，确认修改现有 capability。
- [x] 1.4 确认本 change 不实现 Burst / IJob / conflict-key bucketing / 新 conflict key kind / 新 pipeline / 新 EventBus。

## 2. 数据边界
- [x] 2.1 定义 `BehaviorPlanArbitrationInput`，只包含仲裁选择所需字段。
- [x] 2.2 定义每个 input 的 conflict key 快照表达，避免 decision 阶段访问 `EntityManager` 或 DynamicBuffer。
- [x] 2.3 定义 `BehaviorPlanArbitrationDecision`，表达 accepted / rejected、plan index 和 loser detail。
- [x] 2.4 定义纯数据 decider 入口，接收 input 列表和 conflict key 列表，输出 decision 列表。
- [x] 2.5 确认 decider 不访问 `EntityManager`、不读写 ECS component / buffer、不追加 Trace。

## 3. 系统重构
- [x] 3.1 保留 `BehaviorPlanArbitrationSystem` 的 `TickPipelineFlags.BehaviorVm` 授权判断。
- [x] 3.2 collect 阶段继续跳过 terminal request。
- [x] 3.3 collect 阶段继续跳过已有 `BehaviorConsequencePlanArbitrated` 的 request。
- [x] 3.4 collect 阶段继续遵守 `BehaviorRequestStageFilter.IsReadyForStage`。
- [x] 3.5 collect 阶段继续只收集当前 tick 的 `BehaviorConsequencePlanGenerated`。
- [x] 3.6 collect 阶段继续只收集 Proposed / GridDisplacement / same request id / 有 effect 的 plan。
- [x] 3.7 collect 阶段复制该 plan 对应的 `BehaviorPlanConflictKey`，不让 decider 回读 buffer。
- [x] 3.8 decision 阶段保持同 request 多 plan deterministic rejected。
- [x] 3.9 decision 阶段保持 WriteGridPosition / OccupyGridCell / MoveTarget 冲突判断。
- [x] 3.10 decision 阶段保持 priority / stable sort / request id / plan id winner 规则。
- [x] 3.11 apply 阶段继续写 accepted / rejected plan status。
- [x] 3.12 apply 阶段继续写 `BehaviorConsequencePlanArbitrated`。
- [x] 3.13 apply 阶段继续给 loser request 写 `BehaviorRequestTerminal(Rejected, PlanRejected)`。
- [x] 3.14 apply 阶段继续传播 loser plan 的 source request terminal，且不覆盖已 terminal source。
- [x] 3.15 apply 阶段继续追加 PlanAccepted / PlanRejected Trace，且 Trace 不参与 decision。

## 4. EditMode 测试
- [x] 4.1 新增 decider 级测试：非冲突 plans 全部 accepted。
- [x] 4.2 新增 decider 级测试：相同 conflict key 选择确定性 winner。
- [x] 4.3 新增 decider 级测试：同 request 多 plan rejected。
- [x] 4.4 保留系统级测试：现有 same target / same cell / move target conflict 行为不变。
- [x] 4.5 保留系统级测试：rejected reduction plan 传播到 associated sources，且不覆盖已 terminal source。
- [x] 4.6 保留系统级测试：Plan Arbitration 不写 `GridPosition` / Tree / Graph / Body / Destroy / BehaviorResult。
- [x] 4.7 复跑 `BehaviorConsequencePlanTests`。
- [x] 4.8 复跑 `BehaviorCommitTests`。
- [x] 4.9 复跑 `BehaviorMovePushTests`。
- [x] 4.10 复跑 `BehaviorServiceModularContractTests` 中 Plan Arbitration stage 相关测试。

## 5. 文档更新
- [x] 5.1 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`，记录 collect input -> decision -> apply 流程。
- [x] 5.2 说明本 change 是 job-ready 数据边界，不是 Burst / IJob 实现。
- [x] 5.3 递归检查依赖 Plan Arbitration 的 Behavior / Commit / Movement / Trace Path，确认外部契约不需要扩散修改。
- [x] 5.4 运行 Path dependency consistency checker。

## 6. 自动验证
- [x] 6.1 运行 Unity EditMode 测试 `BehaviorConsequencePlanTests`。
- [x] 6.2 运行 Unity EditMode 测试 `BehaviorCommitTests`。
- [x] 6.3 运行 Unity EditMode 测试 `BehaviorMovePushTests`。
- [x] 6.4 运行 Unity EditMode 测试 `BehaviorServiceModularContractTests`。
- [x] 6.5 运行 `openspec validate refactor-behavior-plan-arbitration-data-boundary --strict --no-interactive`。
- [x] 6.6 运行 `openspec validate --all --strict --no-interactive`。

## 7. 手动端到端验证
- [x] 7.1 创建两个当前 tick proposed GridDisplacement plan，它们写入不同 target 和不同 target cell。
- [x] 7.2 推进 BehaviorVm 授权 tick，确认两个 plan 都变为 Accepted。
- [x] 7.3 创建两个当前 tick proposed GridDisplacement plan，它们写入同一 target 或同一 target cell。
- [x] 7.4 推进 BehaviorVm 授权 tick，确认 winner 由 priority / stable sort / request id / plan id 决定，loser 变为 Rejected。
- [x] 7.5 给 loser plan 添加 associated source request，确认 source request 收到 PlanRejected terminal。
- [x] 7.6 推进 Commit tick，确认只有 accepted plan 可能写 GridPosition。
- [x] 7.7 推进 request-result lifecycle，确认最终 BehaviorResult 仍由 lifecycle 创建。
- [x] 7.8 确认没有新增 EventBus、hidden queue、private commit path、Burst job 或 Presentation 路径。

## 8. 完成收尾
- [x] 8.1 确认所有任务真实完成后，再把 checklist 全部改为 `- [x]`。
- [x] 8.2 最终说明列出数据边界、运行过的测试、手动验证方式和未实现范围。

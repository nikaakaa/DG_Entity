## 0. 前置确认

- [x] 0.1 确认 `refactor-behavior-service-stage-boundaries` 已完成并通过 OpenSpec 校验。
- [x] 0.2 确认本 change 只做边界显式化，不实现完整 params 系统。
- [x] 0.3 确认本 change 不实现 push / rebound / rope / rotate。
- [x] 0.4 确认本 change 不新增行为入口、事件分发、缓存或提交路径。

## 1. Claim 当前格语义重命名

- [x] 1.1 将 `BehaviorClaimResourceKind.GridCell` 重命名为 `CurrentGridCell`。
- [x] 1.2 更新 `BehaviorClaimCandidateSystem` 中 resolved member 当前格 candidate 写入。
- [x] 1.3 更新 `BehaviorClaimArbitrationSystem` 中 candidate detail / conflict key 格式化逻辑。
- [x] 1.4 更新所有 EditMode 测试里的 claim resource kind 引用。
- [x] 1.5 增加或更新测试，证明 `CurrentGridCell` 使用 member 当前格，不代表目标格。
- [x] 1.6 增加或更新测试，证明 target cell 冲突仍由 `BehaviorPlanConflictKey` 表达。

## 2. 移除 Payload 方向 fallback

- [x] 2.1 修改 `BehaviorRigidBodyGridDisplacementResolveSystem.TryReadDirection`，只读取 `BehaviorGridDisplacementInput`。
- [x] 2.2 保持缺少 direction 时写 `BehaviorRequestTerminal(MissingDirection)`。
- [x] 2.3 更新现有 consequence plan / commit 相关测试，所有成功位移都显式添加 `BehaviorGridDisplacementInput`。
- [x] 2.4 增加测试，证明只有 `BehaviorRequest.Payload` 不会产生 grid displacement plan。
- [x] 2.5 增加测试，证明显式 `BehaviorGridDisplacementInput` 仍能产生 effect 和 conflict key。

## 3. 内部 stage group 命名收敛

- [x] 3.1 将 `BehaviorRequestDeclarationSystemGroup` 重命名为表达 Runtime / Request 内部 declaration stage 的名称。
- [x] 3.2 将 `BehaviorTagPolicySystemGroup` 重命名为表达 request gate / execution policy stage 的名称。
- [x] 3.3 将 `BehaviorClaimMappingSystemGroup` 重命名为表达 Claim Arbitration 内部 candidate build stage 的名称。
- [x] 3.4 如需要，将 `BehaviorResolverDeclarationSystemGroup` 重命名为表达 Resolver 内部 declaration validation stage 的名称。
- [x] 3.5 更新所有生产代码 `UpdateInGroup` / `UpdateAfter` / `UpdateBefore` 引用。
- [x] 3.6 更新所有测试创建 system group 的引用。
- [x] 3.7 使用 `rg` 确认旧 group 名称不再出现在生产代码和测试中。

## 4. 文档更新

- [x] 4.1 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md` 中内部 stage 名称和 payload 语义。
- [x] 4.2 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md` 中 `CurrentGridCell` / plan conflict 边界。
- [x] 4.3 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 中代码路径、流程、已知问题和测试清单。
- [x] 4.4 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md` 中显式方向输入和手动验证步骤。
- [x] 4.5 递归检查相关 Path 的 `依赖了谁` / `被谁依赖` 双向链路。

## 5. 自动验证

- [x] 5.1 运行 `BehaviorClaimCandidateTests`。
- [x] 5.2 运行 `BehaviorClaimArbitrationTests`。
- [x] 5.3 运行 `BehaviorConsequencePlanTests`。
- [x] 5.4 运行 `BehaviorCommitTests`。
- [x] 5.5 运行 `BehaviorServiceModularContractTests`。
- [x] 5.6 运行 `BehaviorTagPolicyTests`。
- [x] 5.7 运行 `BehaviorProgramRuntimeFoundationTests` 中受 system group 名称影响的用例。
- [x] 5.8 运行 Path dependency checker。
- [x] 5.9 运行 `openspec validate refactor-behavior-service-explicit-boundaries --strict --no-interactive`。
- [x] 5.10 运行 `openspec validate --all --strict --no-interactive`。

## 6. 手动端到端验证步骤

- [x] 6.1 记录用户验证步骤：在场景中构造一个 rigid body 行为 runtime，让 request 显式携带 `BehaviorGridDisplacementInput(Direction = +X)`。
- [x] 6.2 记录用户验证步骤：推进 BehaviorVm tick，确认 Runtime / Request 内部 declaration stage 补齐 resolver / claim 所需组件。
- [x] 6.3 记录用户验证步骤：确认 request gate / execution policy stage 只 gate request，不写权威事实。
- [x] 6.4 记录用户验证步骤：确认 Claim Candidate 只生成 `CurrentGridCell` / slot 等执行资源候选。
- [x] 6.5 记录用户验证步骤：确认 Consequence Resolve 生成 plan / effect / `BehaviorPlanConflictKey`。
- [x] 6.6 记录用户验证步骤：确认 Plan Arbitration 处理目标格或 MoveTarget 冲突。
- [x] 6.7 记录用户验证步骤：确认 Commit 写 `GridPosition`，Result Lifecycle 统一生成 `BehaviorResult`。
- [x] 6.8 记录用户验证步骤：再构造一个只有 legacy `Payload`、没有 `BehaviorGridDisplacementInput` 的 request，确认不会生成 displacement plan，并以 `MissingDirection` 终止。

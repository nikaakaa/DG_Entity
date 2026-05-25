## 0. 前置确认

- [x] 0.1 确认 `add-behavior-consequence-plan-v0` 已完成、测试并归档后再实现本 change。
- [x] 0.2 确认本 change 只收敛 Behavior Service 阶段边界。
- [x] 0.3 确认本 change 不实现 push chain。
- [x] 0.4 确认本 change 不重命名 `BehaviorVm`。
- [x] 0.5 确认本 change 不重命名 `BehaviorPropagationResolver`。
- [x] 0.6 确认本 change 不迁移 `Payload / Param0`。
- [x] 0.7 确认本 change 不实现完整 GameplayTag / Effect / Attribute 系统。

## 1. Spec 收敛

- [x] 1.1 修改 `behavior-service-modular-contracts`，定义七个 Behavior Service 主阶段。
- [x] 1.2 修改 `behavior-service-modular-contracts`，定义 request declaration 是 Runtime / Request 内部 stage。
- [x] 1.3 修改 `behavior-service-modular-contracts`，定义 Resolver declaration / count reset 是 Resolver 内部 stage。
- [x] 1.4 修改 `behavior-service-modular-contracts`，定义 claim mapping 是 Claim Arbitration 内部 candidate build stage。
- [x] 1.5 修改 `behavior-claim-candidate`，说明 claim candidate 不表达目标格 plan conflict。
- [x] 1.6 修改 `behavior-claim-candidate`，说明 `GridCell` v0 不是目标格写入冲突模型。
- [x] 1.7 修改 `behavior-tag-policy`，说明 tag policy 是 request gate / execution policy。
- [x] 1.8 修改 `behavior-tag-policy`，说明 tag policy 不写权威 tag facts。

## 2. 文档更新

- [x] 2.1 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md` 的主链路图。
- [x] 2.2 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md` 的 Claim / Plan 职责说明。
- [x] 2.3 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，把 RequestDeclaration / ClaimMapping / TagPolicy 降级为内部 stage。
- [x] 2.4 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`，说明目标格冲突入口是 conflict key。
- [x] 2.5 更新 `docs/Path/Service/Behavior/behavior-commit-path.md`，确认 Commit 只消费 accepted plan / effect。
- [x] 2.6 递归检查相关 Path 的 `依赖了谁` / `被谁依赖` 双向链路。

## 3. 代码边界整理

- [x] 3.1 审查 `BehaviorServiceSystemGroups.cs`，确认 group 只表达 DOTS 排序 stage，不新增主层。
- [x] 3.2 审查 request declaration 系统，确认不解析目标、不生成 claim、不写权威事实。
- [x] 3.3 审查 resolver declaration / count reset 系统，确认仅做 Resolver 内部校验。
- [x] 3.4 审查 claim mapping 系统，确认只写 `BehaviorClaimCandidate`。
- [x] 3.5 审查 claim arbitration 系统，确认只消费 claim candidate 并输出 accepted intent / terminal。
- [x] 3.6 审查 tag policy 系统，确认只 gate request 或 interrupt runtime，不写权威 tag facts。
- [x] 3.7 确认目标格、写入事实和 MoveTarget 冲突只通过 Plan conflict key 进入 Plan Arbitration。

## 4. EditMode 测试

- [x] 4.1 更新 `BehaviorServiceModularContractTests`，验证 request declaration 是 Runtime / Request 内部 stage。
- [x] 4.2 更新 `BehaviorServiceModularContractTests`，验证 claim mapping 是 candidate build stage。
- [x] 4.3 更新 claim candidate 测试，验证 candidate build 不处理目标格 plan conflict。
- [x] 4.4 更新 claim arbitration 测试，验证 arbitration 不读取 plan conflict key。
- [x] 4.5 更新 tag policy 测试，验证 policy gate 不写 GameplayTag / Grid / Tree / Graph / Body / Destroy facts。
- [x] 4.6 增加或更新 consequence plan 测试，验证目标格冲突由 conflict key 处理。

## 5. 验证

- [x] 5.1 运行 `BehaviorServiceModularContractTests`。
- [x] 5.2 运行 `BehaviorClaimCandidateTests`。
- [x] 5.3 运行 `BehaviorClaimArbitrationTests`。
- [x] 5.4 运行 `BehaviorTagPolicyTests`。
- [x] 5.5 运行 `BehaviorConsequencePlanTests`。
- [x] 5.6 运行 `BehaviorCommitTests`。
- [x] 5.7 运行 Path dependency checker。
- [x] 5.8 运行 `openspec validate refactor-behavior-service-stage-boundaries --strict --no-interactive`。
- [x] 5.9 如果本地无法运行 Unity 测试，记录原因和用户手动运行步骤。

## 6. 手动端到端验证

- [x] 6.1 构造一个行为 runtime 发出 request。
- [x] 6.2 通过 request declaration 补齐 resolver marker / scope / typed input，确认 runtime 不知道具体 resolver。
- [x] 6.3 让 resolver 输出 Body / Member。
- [x] 6.4 让 claim mapping 只生成 ActionSlot / MotionSlot 等执行资源 candidate。
- [x] 6.5 让 claim arbitration 产出 `BehaviorAcceptedClaimIntent`。
- [x] 6.6 让 consequence resolve 生成 plan / effect / conflict key。
- [x] 6.7 让 Plan Arbitration 处理目标格或 MoveTarget 冲突。
- [x] 6.8 让 Commit 写 `GridPosition`，并确认 Result Lifecycle 统一产生 `BehaviorResult`。
- [x] 6.9 确认过程中没有新增独立 Motion 层、EventBus、Presentation 写事实路径或绕过 Commit 的事实写入。

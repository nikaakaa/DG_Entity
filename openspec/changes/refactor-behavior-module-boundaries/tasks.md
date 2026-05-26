## 1. 前置确认
- [x] 1.1 确认本 change 只做命名、目录、文档和边界测试，不实现 GE / Modifier / Attribute / Effect lifecycle。
- [x] 1.2 确认本 change 不新增 request 入口、EventBus、独立 Motion 队列或 Commit 旁路。
- [x] 1.3 检查 `refactor-behavior-claim-boundary` 是否已完成代码和自动测试。
- [x] 1.4 检查 `refactor-behavior-param0-boundary` 是否已完成代码和自动测试。
- [x] 1.5 如果上述 change 未完成，先记录冲突并只做不冲突的目录 / 文档准备。

## 2. 目录命名收口
- [x] 2.1 将 `Service/Behavior/Arbitration` 迁移为 `Service/Behavior/Claim`，保留 `.meta`。
- [x] 2.2 更新所有引用旧 `Arbitration` 目录的文档路径。
- [x] 2.3 评估是否保留 `BehaviorClaimArbitrationSystem` 类型名；如重命名，单独更新所有 `UpdateBefore/After` 和测试引用。
- [x] 2.4 新建或迁移 `Service/Behavior/Plan` 目录，承载 plan data、effect、conflict key 和 plan arbitration。
- [x] 2.5 将 `BehaviorPlanArbitrationSystem` 从 Consequence 目录迁移到 Plan 目录。
- [x] 2.6 评估是否将 `BehaviorConsequencePlanComponents.cs` 拆分为 Plan 数据文件和 Rule input 文件；如拆分，保持行为等价。
- [x] 2.7 保留 `Service/Behavior/Consequence` 目录作为规则 / 后果求解位置，不在本 change 中重命名为 `Rule`。
- [x] 2.8 不创建 GE runtime 组件，也不创建 `EffectReserved`、`Effect` 或 `GameplayEffect` 空目录；只在文档中预留 seam。

## 3. System group 命名与顺序
- [x] 3.1 检查 `BehaviorServiceSystemGroups.cs` 的主阶段顺序仍为 Runtime / Request -> Resolver -> Claim -> Rule / Consequence -> Plan -> Commit -> Result。
- [x] 3.2 将 `BehaviorRuntimeRequestDeclarationSystemGroup` 重命名为 `BehaviorRequestDeclarationSystemGroup`。
- [x] 3.3 更新所有系统 `UpdateInGroup` / `UpdateBefore` / `UpdateAfter` 对 request declaration group 的引用。
- [x] 3.4 增加或更新 EditMode 测试，验证 request declaration 仍在 resolver 前运行。
- [x] 3.5 增加或更新 EditMode 测试，验证 Claim Candidate Build 仍在 resolver strategy 后、Claim Arbitration 前运行。
- [x] 3.6 增加或更新 EditMode 测试，验证 Plan Arbitration 仍在 Rule / Consequence 后、Commit 前运行。

## 4. Claim 与 Plan 职责回归测试
- [x] 4.1 测试无默认 `MotionSlot` 的 Move / Push 不会在 Claim 阶段提前输掉。
- [x] 4.2 测试显式 `ActionSlot` 冲突仍由 Claim Arbitration 选择 winner / loser。
- [x] 4.3 测试两个 Move 请求进入同一目标格时，冲突由 Plan Arbitration 处理。
- [x] 4.4 测试 Claim loser 只写 `BehaviorRequestTerminal(ArbitrationFailed)`，不创建 `BehaviorResult`。
- [x] 4.5 测试 Plan loser 只写 `BehaviorRequestTerminal(PlanRejected)`，不创建 `BehaviorResult`。
- [x] 4.6 测试 Resolver failure、Policy gate blocked、Claim failed、Plan rejected、Commit failed 都通过 request-result lifecycle 生成最终 result。
- [x] 4.7 测试 Claim、Rule、Plan、Commit 均不写未批准的权威事实。

## 5. GE 预留约束
- [x] 5.1 在 Goal / Path 文档中说明 GE 是未来 Effect 模块，不属于 GA Runtime、Resolver、Claim 或 Plan Arbitration。
- [x] 5.2 明确本 change 不新增 `GameplayEffect` runtime fact、modifier、duration 或 attribute 写入。
- [x] 5.3 明确未来 GE 必须通过独立 OpenSpec 接入 Rule / Plan / Commit 或权威 tag / attribute fact。
- [x] 5.4 如新增 reserved 目录，增加 README 或 Path 说明其不可作为事实写入路径。

## 6. 文档更新
- [x] 6.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 的模块边界和代码路径。
- [x] 6.2 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`，拆清 Rule / Consequence 与 Plan。
- [x] 6.3 更新 `docs/Path/Service/Behavior/behavior-commit-path.md` 的上游依赖路径。
- [x] 6.4 更新 `docs/Path/Service/Behavior/move-push-business-path.md` 的 Claim / Plan 路径和手动验证步骤。
- [x] 6.5 更新相关 `docs/Goal/Service/Behavior` 文档，说明 Behavior Service 是战斗执行管线，不等同于 GA 或 GE。
- [x] 6.6 递归检查并更新所有受影响 Path 的 `依赖了谁` / `被谁依赖` 双向链接。
- [x] 6.7 运行 Path link checker 并修复错误。

## 7. 自动测试
- [x] 7.1 运行 `BehaviorServiceModularContractTests`。
- [x] 7.2 运行 `BehaviorClaimCandidateTests`。
- [x] 7.3 运行 `BehaviorClaimArbitrationTests`。
- [x] 7.4 运行 `BehaviorConsequencePlanTests`。
- [x] 7.5 运行 `BehaviorCommitTests`。
- [x] 7.6 运行 `BehaviorMovePushTests`。
- [x] 7.7 运行 `BehaviorProgramRuntimeFoundationTests`。
- [x] 7.8 运行 `BehaviorPropagationResolverTests`。

## 8. OpenSpec 与验证
- [x] 8.1 运行 `openspec validate refactor-behavior-module-boundaries --strict --no-interactive`。
- [x] 8.2 运行 `openspec validate --all --strict --no-interactive`，如其他活跃 change 导致失败则记录原因。
- [ ] 8.3 用户手动验证 MovePushDebug Empty Move：Move 不经过默认 MotionSlot 也能由 Plan / Commit 移动。
- [ ] 8.4 用户手动验证 MovePushDebug Push Box：downstream PushRequest 仍走标准 request 链路。
- [ ] 8.5 用户手动验证两个同 tick Move 冲突：失败发生在 Plan Arbitration，而不是 Claim 默认 MotionSlot。
- [x] 8.6 手动检查 Project 视图中文件夹命名表达 Claim、Rule / Consequence、Plan、Commit 职责。


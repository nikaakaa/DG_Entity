## 1. OpenSpec

- [x] 1.1 阅读 `openspec/project.md`、相关 current specs 和相关 Path 文档。
- [x] 1.2 确认活跃 change 与本 change 没有目录或 capability 冲突。
- [x] 1.3 创建 change `add-behavior-config-driven-boundaries`。
- [x] 1.4 编写 `proposal.md`，明确不是碰撞规则配置，也不是单纯 request id 配表化。
- [x] 1.5 编写 `design.md`，记录 VM 配置、request declaration 配置、两级聚合边界和 MovePush ownership 决策。
- [x] 1.6 编写 `behavior-program-runtime` spec delta。
- [x] 1.7 编写 `behavior-service-modular-contracts` spec delta。
- [x] 1.8 编写 `behavior-consequence-plan` spec delta。
- [x] 1.9 编写 `behavior-move-push` spec delta。
- [x] 1.10 运行 `openspec validate add-behavior-config-driven-boundaries --strict --no-interactive`。
- [x] 1.11 获得用户批准后才进入实现阶段。

## 2. Behavior Definition Config Source

- [x] 2.1 阅读 `BehaviorProgramComponents.cs`、`BehaviorProgramRuntimeAdvanceSystem.cs`、`BehaviorDefinitionValidator.cs`。
- [x] 2.2 定义第一版配置来源边界：面向 Luban / 生成配置，落地为 ECS/baked runtime definition 或等价 runtime data。
- [x] 2.3 明确测试内 builder 只作为 EditMode 测试工具，不作为正式运行时配置来源。
- [x] 2.4 新增或调整配置到 `BehaviorDefinition`、`BehaviorStep`、`BehaviorResultTransition` 的转换入口。
- [x] 2.5 保持 VM core 只消费 ECS definition / blob runtime data，不解析 Luban 原始表、文本、反射 metadata 或 editor object。
- [x] 2.6 保持 VM core 不读取 MovePush、Movement、Plan 或 Commit 具体类型。
- [x] 2.7 补 EditMode 测试：Luban-like 配置数据可生成 WaitRequest -> Branch -> Finish / Fail 的 definition。
- [x] 2.8 补 EditMode 测试：配置 definition validator 能报告 branch / jump / transition 目标错误。
- [x] 2.9 补 EditMode 测试：配置驱动 runtime 不写权威世界事实。

## 3. Request Declaration Config Boundary

- [x] 3.1 阅读 `BehaviorRequestComponents.cs`、`BehaviorMovePushRequestDeclarationSystems.cs`、`BehaviorResolverContractWriter.cs`。
- [x] 3.2 明确本 change 不落地 request declaration 配置 adapter，避免与现有 MovePush declaration 并行成第二入口。
- [x] 3.3 记录后续如果要配置化 request declaration，必须单独 OpenSpec 决定替换现有模块声明入口或作为 authoring / baking 入口生成现有 typed input。
- [x] 3.4 保持 `BehaviorRequest` envelope 不新增无类型 payload / Param 字段。
- [x] 3.5 保持 VM core 不依赖 MovePush request id、MoveDirection、BehaviorPushRequestInput 或 resolver 具体策略。
- [x] 3.6 保留现有 EditMode 测试证明 Runtime request 经统一 declaration / resolver / claim 管线，不新增 declaration 配置入口。
- [x] 3.7 补 EditMode 测试：配置驱动 runtime 不创建 contribution、plan、result 或权威事实。
- [x] 3.8 补 EditMode 测试：Request/Core 仍不包含 MovePush 具体实现。
- [x] 3.9 确认第一版不配置 resolver / scope / typed movement input / claim / policy；ActionSlot、MotionSlot、TagPolicy、cooldown、cost、interrupt policy 留给后续 change。

## 4. Module Reducer / Solver Aggregation Boundary

- [x] 4.1 阅读 `BehaviorMovementContributionReducerSystem.cs`、`BehaviorMovementSolveSystem.cs`、`BehaviorMovementPlanBuildSystem.cs`。
- [x] 4.2 记录 Runtime 配置只能创建 request envelope 和 branch，不创建 module input 或 request declaration typed input。
- [x] 4.3 确认本 change 不新增 test-only configured movement producer。
- [x] 4.4 保留现有 EditMode 测试：同一 Body 多个 movement input 仍由 Movement Reducer 合并。
- [x] 4.5 补 EditMode 测试：Runtime 配置不能直接生成 GridDisplacement final plan 绕过 reducer / solver。
- [x] 4.6 补 EditMode 测试：reducer / solver 不写 GridPosition、BehaviorResult 或 VM runtime state。

## 5. Plan / Arbitration / Commit Aggregation Boundary

- [x] 5.1 阅读 `BehaviorPlanComponents.cs`、`BehaviorPlanArbitrationSystem.cs`、`BehaviorGridPositionCommitSystem.cs`。
- [x] 5.2 明确 final consequence 必须输出 typed plan effect + conflict key。
- [x] 5.3 保留现有 EditMode 测试：MovePush 请求产出的 final plan 仍经过 Plan Arbitration。
- [x] 5.4 补 EditMode 测试：冲突 final plan 由 conflict key 选择 winner，不按行为类型或配置顺序选择。
- [x] 5.5 补 EditMode 测试：Commit 是 GridPosition 权威写入入口，配置和 Plan Arbitration 不写 GridPosition。
- [x] 5.6 补 EditMode 测试：Commit 成功 / 失败仍只写 terminal，由 request-result lifecycle 创建 BehaviorResult。

## 6. MovePush Ownership Decision

- [x] 6.1 阅读 `BehaviorMovePushBlockedByPushableSystem.cs` 和 `BehaviorMovePushTests.cs`。
- [x] 6.2 第一版保持当前 `BlockedByPushable -> PushRequestCreated` 自动 propagation。
- [x] 6.3 补测试证明 VM 配置只 branch `PushRequestCreated` result，不重复创建 PushRequest。
- [x] 6.4 补 EditMode 测试：同一个 source blocked-by-pushable 不会同时由 MovePush handler 和 VM branch 双发 PushRequest。
- [x] 6.5 文档记录：如果未来改为 VM 显式 Push step，需要单独 OpenSpec 或修订本 change 后禁用自动 downstream push。

## 7. Documentation

- [x] 7.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，记录行为配置只拥有 VM 编排。
- [x] 7.2 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`，记录两个聚合点中的最终后果聚合边界。
- [x] 7.3 更新 `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`，记录 module reducer / solver 是同作用对象多输入聚合点。
- [x] 7.4 更新 `docs/Path/Service/Behavior/move-push-business-path.md`，记录 MovePush downstream push ownership 决策。
- [x] 7.5 更新 `docs/Path/Service/Gameplay/gameplay-pipeline-contract-path.md`，记录配置不能绕过 Plan / Commit 写权威事实。
- [x] 7.6 递归检查相关 Path 的 `依赖了谁` / `被谁依赖` 双向链。

## 8. Validation

- [x] 8.1 运行 `openspec validate add-behavior-config-driven-boundaries --strict --no-interactive`。
- [x] 8.2 运行 Unity EditMode 测试 `BehaviorProgramRuntimeFoundationTests`，用户确认通过。
- [x] 8.3 运行 Unity EditMode 测试 `BehaviorServiceModularContractTests`，用户确认通过。
- [x] 8.4 运行 Unity EditMode 测试 `BehaviorMovePushTests`，用户确认通过。
- [x] 8.5 运行 Unity EditMode 测试 `BehaviorConsequencePlanTests`，用户确认通过。
- [x] 8.6 运行 Unity EditMode 测试 `BehaviorCommitTests`，用户确认通过。
- [x] 8.7 Unity 测试已由用户确认通过，无需记录无法运行原因。
- [x] 8.8 手动验证：配置一个行为定义 `MoveRequest -> BranchOnLastResult -> Finish / Fail`，确认 VM 只发 request 和 branch，不写权威事实。
- [x] 8.9 手动验证：配置驱动 Runtime 只发 Move request envelope；Move request 仍经现有 declaration、resolver、Movement Reducer、Plan Arbitration、Commit。
- [x] 8.10 手动验证：同一 Body 多输入仍先由 Movement Reducer 聚合，再进入 final plan。
- [x] 8.11 手动验证：两个 final plan 冲突时由 Plan Arbitration 决定 winner，Commit 才写 GridPosition。
- [x] 8.12 完成后只 stage 本 change 相关文件。
- [x] 8.13 完成后创建 git commit。

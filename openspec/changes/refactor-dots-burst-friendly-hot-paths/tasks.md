## 1. OpenSpec

- [x] 1.1 阅读 `openspec/project.md`、相关 current specs、相关 Path 文档，确认 Burst 化不新增管线或权威事实。
- [x] 1.2 创建 change `refactor-dots-burst-friendly-hot-paths`。
- [x] 1.3 编写 `proposal.md`，明确第一阶段只处理 GridSpatialIndex 和 Movement 热路径。
- [x] 1.4 编写 `design.md`，明确 collect / decide / apply 三段式和非目标。
- [x] 1.5 编写 `grid-spatial-index`、`behavior-movement-reducer`、`behavior-service-modular-contracts`、`gameplay-pipeline-contract` spec deltas。
- [x] 1.6 运行 `openspec validate refactor-dots-burst-friendly-hot-paths --strict --no-interactive`。
- [x] 1.7 已获得用户批准，按 `design.md` 的 Confirmed Decisions 开始实现。

## 2. GridSpatialIndex Burst-friendly Build

- [x] 2.1 阅读 `GridSpatialIndexBuildSystem.cs` 和 `GridSpatialIndexTests.cs`。
- [x] 2.2 给 `GridSpatialIndexBuilder.Build` 或等价 build job 添加 Burst-friendly 入口。
- [x] 2.3 保持 builder 不访问 `EntityManager`、DynamicBuffer 或 managed system。
- [x] 2.4 保持 `GridSpatialIndexBuildSystem` 只负责 ECS collect 和 state publish。
- [x] 2.5 确认 empty rebuild、小到大 rebuild、negative chunk、same-cell ordering 语义不变。
- [x] 2.6 补 EditMode 测试证明 Burst-friendly build 入口与现有 builder 输出一致。

## 3. Movement Reduction Decider

- [x] 3.1 阅读 `BehaviorMovementContributionReducerSystem.cs` 和相关 reducer 测试。
- [x] 3.2 新增 unmanaged reduction input / source snapshot 类型。
- [x] 3.3 抽出 `BehaviorMovementReductionDecider` 或等价静态 decider。
- [x] 3.4 decider 只消费 contribution snapshot，不读写 `EntityManager`。
- [x] 3.5 reducer system collect contribution，调用 decider，再 apply reduction buffer / source buffer / terminal / trace。
- [x] 3.6 补 EditMode 测试覆盖 decider 的同向、反向、垂直、代表 source 选择。
- [x] 3.7 保持 reducer 不新增 Motion 层、不写 `GridPosition`、不创建 `BehaviorResult`。

## 4. Movement Solve Snapshot And Decider

- [x] 4.1 阅读 `BehaviorMovementSolveSystem.cs`、`MovementCapabilityQuery.cs` 和 Movement solve 测试。
- [x] 4.2 新增 unmanaged solve input，包含 member from/to cell、external blocker、blocker pushable、translation locked 等已采样语义。
- [x] 4.3 抽出 `BehaviorMovementSolveDecider` 或等价静态 decider。
- [x] 4.4 decider 不读取 `OwnedGameplayTag`、`PushableTag`、`GridSpatialIndexBuildSystem` 或 `EntityManager`。
- [x] 4.5 solve system collect Body / Grid / GridSpatialIndex / MovementCapabilityQuery 数据，调用 decider，再 apply outcome / blocker buffer / terminal / trace。
- [x] 4.6 移除 solve 决策段对 `World.GetExistingSystemManaged<GridSpatialIndexBuildSystem>()` 的依赖；如短期仍需读取 index，只允许在 collect 阶段读取。
- [x] 4.7 补 EditMode 测试覆盖 CanMove、BlockedByObstacle、BlockedByPushable、TranslationLocked、MissingGridSpatialIndex、MissingMemberGridPosition。

## 5. Movement Plan Draft

- [x] 5.1 阅读 `BehaviorMovementPlanBuildSystem.cs`、`BehaviorConsequenceWriters.cs` 和 plan / commit 测试。
- [x] 5.2 新增 unmanaged plan draft input / output 类型。
- [x] 5.3 抽出 Movement plan draft builder，计算 moved members、from/to cell、source association，不写 ECS。
- [x] 5.4 PlanBuild system collect outcome / body member / grid facts，调用 draft builder，再 apply `BehaviorConsequencePlan`、`BehaviorGridDisplacementEffect`、`BehaviorPlanConflictKey`、`BehaviorConsequencePlanSource` 和 Trace。
- [x] 5.5 补 EditMode 测试覆盖多 member displacement、missing member grid、source association、非 representative source 不提前 terminal。

## 6. Documentation

- [x] 6.1 更新 `docs/Path/Domain/Grid/grid-spatial-index-path.md`，记录 Burst-friendly build 边界。
- [x] 6.2 更新 `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`，记录 reduction / solve / plan draft 的 collect-decide-apply 流程。
- [x] 6.3 更新 `docs/Path/Service/Behavior/move-push-business-path.md`，确认 MovePush 仍只是 Movement producer / downstream handler。
- [x] 6.4 更新 `docs/Path/Service/Gameplay/gameplay-pipeline-contract-path.md`，记录 Burst-friendly 改造不新增 pipeline stage。
- [x] 6.5 递归检查上下游 Path 的 `依赖了谁` / `被谁依赖`。
- [x] 6.6 运行 Path 双向依赖检查。

## 7. Validation

- [x] 7.1 运行 `openspec validate refactor-dots-burst-friendly-hot-paths --strict --no-interactive`。
- [x] 7.2 运行 EditMode 测试 `GridSpatialIndexTests`。
- [x] 7.3 运行 EditMode 测试 `BehaviorMovePushTests`。
- [x] 7.4 运行 EditMode 测试 `BehaviorConsequencePlanTests`。
- [x] 7.5 运行 EditMode 测试 `BehaviorCommitTests`。
- [x] 7.6 运行 EditMode 测试 `GameplayPipelineContractTests`。
- [x] 7.7 Unity 测试已可运行，无需记录无法运行原因。
- [x] 7.8 已记录用户手动验证：MovePushDebug 中 Actor 空格移动、撞墙 blocked、撞 PushBox 生成 downstream PushRequest 的行为不变。
- [x] 7.9 已记录用户手动验证：组合体移动仍通过标准 Body / Movement / Plan / Commit 链路，不产生第二套 Motion path。
- [x] 7.10 完成后只 stage 本 change 相关文件。
- [x] 7.11 完成后创建 git commit。

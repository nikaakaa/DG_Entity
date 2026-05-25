## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认本 change 是通用 Plan 层，不是特定 Move 行为。
- [x] 0.3 确认 Plan 层位于 Service / Behavior，不新增独立 Motion 层。
- [x] 0.4 确认 v0 只实现 Grid displacement effect。
- [x] 0.5 确认 v0 的 rigid body grid displacement rule 只是 Plan 层验证 rule。
- [x] 0.6 确认 v0 不实现 push、rebound、rope、rotate。
- [x] 0.7 确认 Plan resolve 不写权威事实。
- [x] 0.8 确认 Commit 仍是唯一 GridPosition 写入口。
- [x] 0.9 确认旧 `BehaviorGridPositionCommitPlan` 不保留为长期入口，本 change 直接迁移移除。
- [x] 0.10 确认 `PlanKind` v0 只定义 `GridDisplacement`。
- [x] 0.11 确认 loser detail v0 写入 `BehaviorRequestTerminal.Detail`，Trace 后续单独 change。
- [x] 0.12 确认 v0 有统一 Plan 聚合点，不允许 Move / Push / Rope / Rotate 各自建立独立提交入口。
- [x] 0.13 确认 Plan Arbitration 不看行为类型，只看 conflict key 和稳定排序。
- [x] 0.14 确认 future rule 之间不直接互调，必须通过统一 plan context 聚合互动。

## 1. Plan 数据契约

- [x] 1.1 定义 `BehaviorConsequencePlan`。
- [x] 1.2 定义 plan id 或等价稳定标识。
- [x] 1.3 定义 plan 的 `RequestId`、`PlanKind`、`Priority`、`CreatedTick`。
- [x] 1.4 定义 `BehaviorConsequencePlanStatus`。
- [x] 1.5 定义 `BehaviorGridDisplacementEffect` 或等价 effect buffer。
- [x] 1.6 effect 记录 `Target`、`FromCell`、`ToCell`。
- [x] 1.7 effect 记录 plan / request 关联。
- [x] 1.8 定义 plan arbitration loser detail 的最小数据。
- [x] 1.9 定义 `BehaviorPlanConflictKey`。
- [x] 1.10 定义 v0 conflict key kind：`WriteGridPosition`。
- [x] 1.11 定义 v0 conflict key kind：`OccupyGridCell`。
- [x] 1.12 定义 v0 conflict key kind：`MoveTarget`。
- [x] 1.13 确认 rule 写入 conflict key，Plan Arbitration 不临时猜行为类型。
- [x] 1.14 确认数据结构不包含权威事实写入状态。
- [x] 1.15 确认 v0 一个 request 只允许一个 proposed plan。

## 2. System group 顺序

- [x] 2.1 新增 `BehaviorConsequenceResolveSystemGroup`。
- [x] 2.2 新增 `BehaviorPlanArbitrationSystemGroup`。
- [x] 2.3 Consequence Resolve 运行在 Claim Arbitration 之后。
- [x] 2.4 Plan Arbitration 运行在 Consequence Resolve 之后。
- [x] 2.5 Commit 运行在 Plan Arbitration 之后。
- [x] 2.6 Request-result lifecycle 仍在 Commit 之后。
- [x] 2.7 确认相关 system group 只在 `TickPipelineEvent` 授权下运行。

## 3. Rigid body grid displacement 验证 rule

- [x] 3.1 新增 rigid body grid displacement resolve system。
- [x] 3.2 系统只处理有 `BehaviorAcceptedClaimIntent` 的 request。
- [x] 3.3 系统读取 `BehaviorResolvedBody` / `BehaviorResolvedMember`。
- [x] 3.4 系统读取 request 上的方向输入。
- [x] 3.5 缺少方向输入时标记 request terminal failed。
- [x] 3.6 缺少 resolved body 时标记 request terminal failed。
- [x] 3.7 body member 缺少 `GridPosition` 时标记 request terminal failed。
- [x] 3.8 body member 缺少可查询空间事实时按 v0 规则失败或跳过，并在 design / docs 中记录。
- [x] 3.9 系统读取 `GridSpatialIndex` 判断目标 cell blocker。
- [x] 3.10 系统忽略同一 Body 成员旧格作为 blocker。
- [x] 3.11 外部 blocker 命中时标记 request terminal blocked。
- [x] 3.12 目标 cell 可用时创建一个 plan。
- [x] 3.13 为每个 member 创建一个 Grid displacement effect。
- [x] 3.14 为每个 displacement effect 写入 `WriteGridPosition` conflict key。
- [x] 3.15 为每个目标 cell 写入 `OccupyGridCell` conflict key。
- [x] 3.16 为每个被移动 target 或 resolved body 写入 `MoveTarget` conflict key。
- [x] 3.17 系统不写 `GridPosition`、Tree、Graph、Body、Destroy 或 GameplayTag 权威事实。

## 4. Plan Arbitration v0

- [x] 4.1 只处理同 tick proposed plan。
- [x] 4.2 同一 request 多 plan 按 v0 规则 deterministic failed 或 rejected。
- [x] 4.3 同一 request 多 proposed plan deterministic failed。
- [x] 4.4 同一 `WriteGridPosition` key 多 plan 冲突时选择 winner。
- [x] 4.5 同一 `OccupyGridCell` key 多 plan 冲突时选择 winner。
- [x] 4.6 同一 `MoveTarget` key 多 plan 冲突时选择 winner。
- [x] 4.7 winner 选择顺序为 priority、stable sort、request id、plan id。
- [x] 4.8 任一 key 冲突失败时整个 plan rejected。
- [x] 4.9 非冲突 plan 可并行 accepted。
- [x] 4.10 loser request 写 `BehaviorRequestTerminal`。
- [x] 4.11 loser detail 记录非权威冲突信息。
- [x] 4.12 Plan Arbitration 不看行为类型。
- [x] 4.13 Plan Arbitration 不写 `GridPosition`，不创建 `BehaviorResult`。

## 5. Commit 接入

- [x] 5.1 调整 Commit 消费 accepted plan 的 Grid displacement effect。
- [x] 5.2 Commit 重新校验 target 可用性。
- [x] 5.3 Commit 重新校验 target 当前 `GridPosition == FromCell`。
- [x] 5.4 Commit 原子提交同一 plan 的所有 effects。
- [x] 5.5 任一 effect 校验失败时不写任何 partial `GridPosition`。
- [x] 5.6 Commit 成功后写 `BehaviorRequestTerminal(Succeeded)`。
- [x] 5.7 Commit 失败后写 `BehaviorRequestTerminal(Failed, CommitFailed)`。
- [x] 5.8 Commit 不直接创建 `BehaviorResult`。
- [x] 5.9 移除旧 `BehaviorGridPositionCommitPlan`。
- [x] 5.10 迁移旧 Commit 测试到新 plan / effect 契约。
- [x] 5.11 确认 Commit 不再接受旧单 target plan。

## 6. EditMode 测试

- [x] 6.1 新增 `BehaviorConsequencePlanTests.cs`。
- [x] 6.2 测试 plan 数据可以表达一个 request 多 displacement effect。
- [x] 6.3 测试未 accepted request 不生成 plan。
- [x] 6.4 测试 rigid body displacement 为每个 member 生成 effect。
- [x] 6.5 测试自身旧格不算 blocker。
- [x] 6.6 测试外部 blocker 导致 blocked terminal。
- [x] 6.7 测试缺少方向输入导致 failed terminal。
- [x] 6.8 测试缺少 member `GridPosition` 导致 failed terminal。
- [x] 6.9 测试 Plan Arbitration 接受非冲突 plan。
- [x] 6.10 测试同 target displacement 冲突 deterministic winner。
- [x] 6.11 测试同目标 cell displacement 冲突 deterministic winner。
- [x] 6.12 测试同 MoveTarget 冲突 deterministic winner。
- [x] 6.13 测试 Plan Arbitration 不依赖行为类型字段。
- [x] 6.14 测试同 request 多 proposed plan deterministic failed。
- [x] 6.15 测试 loser 通过 request-result lifecycle 回链。
- [x] 6.16 测试 Commit 原子写入多个 member 的 `GridPosition`。
- [x] 6.17 测试 Commit 任一 effect 失败时不写 partial fact。
- [x] 6.18 测试 Consequence / Plan Arbitration 不写权威事实。
- [x] 6.19 更新 `BehaviorCommitTests` 覆盖新 plan 接口。

## 7. 文档

- [x] 7.1 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`。
- [x] 7.2 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`。
- [x] 7.3 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`。
- [x] 7.4 更新 `docs/Path/Service/Behavior/behavior-commit-path.md`。
- [x] 7.5 更新 `docs/Path/Domain/Grid/grid-spatial-index-path.md`。
- [x] 7.6 如新增 Path 文档，补充 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`。
- [x] 7.7 递归检查所有被修改 Path 的 `依赖了谁` / `被谁依赖` 双向链路。

## 8. 验证

- [x] 8.1 运行 `BehaviorConsequencePlanTests`。
- [x] 8.2 运行 `BehaviorCommitTests`。
- [x] 8.3 运行 Behavior Runtime / Resolver / Claim / Arbitration 相关 EditMode 测试。
- [x] 8.4 运行 GridSpatialIndex 相关 EditMode 测试。
- [x] 8.5 运行全量 Unity EditMode 测试。
- [x] 8.6 运行 Path dependency checker。
- [x] 8.7 运行 `openspec validate add-behavior-consequence-plan-v0 --strict --no-interactive`。
- [x] 8.8 如果本地无法运行 Unity 测试，记录原因和用户手动运行步骤。

## 9. 手动端到端验证

- [x] 9.1 创建两个 rigid body source entity，并通过 `HardEdgeTag` 组成同一个 `Body<RigidBodyScopeTag>`。
- [x] 9.2 给两个 member 添加 `GridPosition + GridPresenceTag + GridBlockerTag + StableEntityId`。
- [x] 9.3 创建一个 BehaviorRequest，并让 resolver 输出该 rigid body 与 members。
- [x] 9.4 让 request 通过 claim arbitration，获得 `BehaviorAcceptedClaimIntent`。
- [x] 9.5 给 request 添加方向输入，推进 Behavior / Plan 授权 tick。
- [x] 9.6 确认生成一个 plan、多个 displacement effects 和对应 conflict keys。
- [x] 9.7 推进 Plan Arbitration，确认 plan accepted。
- [x] 9.8 推进 Commit，确认两个 member 的 `GridPosition` 同 tick 原子更新。
- [x] 9.9 放置外部 blocker 到目标 cell，重复流程，确认 request blocked 且两个 member 都不移动。
- [x] 9.10 确认 Runtime 根据 `BehaviorResult` 可进入 success / blocked 分支。

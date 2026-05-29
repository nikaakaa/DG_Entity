## 1. Scope 与现状确认

- [x] 1.1 阅读 `behavior-service-modular-contracts`、`behavior-static-config`、`behavior-program-runtime` 当前 spec。
- [x] 1.2 阅读 `behavior-consequence-plan`、`behavior-commit`、`behavior-structured-trace` 当前 spec。
- [x] 1.3 搜索 Pipeline common 中的 `MovePush`、`MoveDirection`、`BehaviorMovePush`、`PushRequestCreated`、`GridDisplacement`、`GridPosition`、`RigidBodyScopeTag` 引用。
- [x] 1.4 列出哪些引用是稳定流程 / approved concrete adapter，哪些是需要迁移的业务残留。
- [x] 1.5 确认本 change 不新增 Damage、Tag、Attribute、Relation、Destroy、GE 或新玩法效果。
- [x] 1.6 确认本 change 不引入 runtime handler registry、反射扫描、EventBus、隐藏队列或私有 commit / result path。

## 2. Trace 开关

- [x] 2.1 新增 `BehaviorTraceSettings` 或等价 singleton/config component，表达 Trace enabled / disabled。
- [x] 2.2 修改 `BehaviorTraceWriter.Append`，Trace disabled 时快速返回且不创建 `BehaviorTraceRecord` buffer。
- [x] 2.3 确认没有调用方需要自己判断 Trace 开关。
- [x] 2.4 更新 Runtime World Editor / debug inspection：缺少 trace buffer 时正常显示无 trace，不影响 request inspection。
- [x] 2.5 新增或更新 EditMode 测试：Trace enabled 时仍写入结构化记录。
- [x] 2.6 新增或更新 EditMode 测试：Trace disabled 时不创建 trace buffer。
- [x] 2.7 新增或更新 EditMode 测试：同一 Move / Push 场景在 Trace enabled 与 disabled 下 terminal、BehaviorResult、plan status、GridPosition 等价。

## 3. Trace 业务 id 所有权

- [x] 3.1 新增 `BehaviorTraceStageId` / `BehaviorTraceKindId` 或等价 id 字段，保留稳定流程 stage 表达。
- [x] 3.2 将 MovePush-owned trace kind / label 移到 MovePush 模块或 generated static config。
- [x] 3.3 从 Pipeline common trace enum / switch 中移除 `MovePush` 与 `PushRequestCreated` 业务名，或将其降级为模块 id 数据。
- [x] 3.4 更新 MovePush trace 写入，使用模块-owned trace id / label。
- [x] 3.5 更新 Runtime World Editor trace 展示，按 id / label 展示，不要求 Pipeline common 认识 MovePush 名称。
- [x] 3.6 新增或更新 EditMode 测试：Pipeline Trace common 不包含 MovePush-specific trace kind。
- [x] 3.7 新增或更新 EditMode 测试：MovePush push-created trace 仍可被 debug inspection 识别为诊断记录。

## 4. Plan 数据 id 化与 owner 收口

- [x] 4.1 将中心 `BehaviorConsequencePlanKind.GridDisplacement` 迁为 `BehaviorPlanKindId` 或等价 id，保留 `BehaviorConsequencePlanStatus` 作为稳定流程状态。
- [x] 4.2 将 `BehaviorPlanConflictKeyKind` 的业务扩展语义迁为 `BehaviorPlanConflictKeyKindId` 或直接依赖 `FactKindId + EffectKindId + target`。
- [x] 4.3 将 `GridPositionFact`、`WriteGridPositionEffect`、`OccupyGridCellEffect`、`MoveTargetEffect` 的 named owner 移到 Movement/Grid module static ids 和 generated static config。
- [x] 4.4 保持 Plan Arbitration 继续只读 plan metadata、conflict key、priority、stable sort、request id 和 plan id。
- [x] 4.5 新增或更新 EditMode 测试：Plan Arbitration 不比较 Move / Push / GridDisplacement 业务名。
- [x] 4.6 新增或更新 EditMode 测试：两个不同 typed effect 只要 conflict key 相同，仍由 Plan Arbitration 决定 winner。

## 5. Grid effect writer 与 Commit adapter 迁移

- [x] 5.1 将 `BehaviorConsequenceGridDisplacementPlanWriter` 迁到 Movement/Grid module-owned adapter 路径，或重命名为明确的 Movement/Grid adapter writer。
- [x] 5.2 将 `BehaviorGridDisplacementEffect` 的 owner 明确为 Movement/Grid final effect，Pipeline 只依赖 generic plan / conflict key。
- [x] 5.3 将 `BehaviorGridPositionCommitSystem` 迁到 Movement/Grid 或 Domain/Grid commit adapter owner 路径，仍挂在 `BehaviorCommitSystemGroup`。
- [x] 5.4 确认 Commit adapter 只提交已 accepted 的 matching typed effect，不自建 plan arbitration。
- [x] 5.5 确认 Commit adapter 成功 / 失败仍通过 `BehaviorRequestTerminalWriter` 与 request-result lifecycle 回链。
- [x] 5.6 更新测试命名或断言，表达它是 GridPosition commit adapter，不是 Pipeline 唯一 commit。
- [x] 5.7 新增或更新 EditMode 测试：Pipeline Commit common 不直接引用 `GridPosition` 或 `BehaviorGridDisplacementEffect`，除非该文件已经迁出 Pipeline。

## 6. Presentation bridge owner 收口

- [x] 6.1 将 grid displacement motion bridge 的 owner 明确为 Movement/Grid presentation adapter，仍只读 Commit 后 accepted/applied effect。
- [x] 6.2 确认 Presentation bridge 不写 request terminal、BehaviorResult、plan status 或 GridPosition。
- [x] 6.3 更新 Runtime World Editor / Presentation Path 文档，说明 Trace disabled 时 UI 缺少 timeline 但行为与 motion cue 不受影响。
- [x] 6.4 新增或更新 EditMode 测试：Trace disabled 不影响 motion presentation cue 产生。
- [x] 6.5 将读取 `GridPosition + GridPresenceTag + StableEntityId` 的 node emission owner 明确为 Movement/Grid presentation adapter，Pipeline 不保留 concrete Presentation adapter 目录。

## 7. Pipeline 抽象架构守卫测试

- [x] 7.1 新增或更新 EditMode 架构扫描测试：`Service/Behavior/Pipeline/Runtime` 不引用 concrete module typed input。
- [x] 7.2 新增或更新 EditMode 架构扫描测试：`Service/Behavior/Pipeline/Trace` 不包含 MovePush-specific trace kind。
- [x] 7.3 新增或更新 EditMode 架构扫描测试：`Service/Behavior/Pipeline/Plan` 不声明 module-owned Grid static ids。
- [x] 7.4 新增或更新 EditMode 架构扫描测试：`Service/Behavior/Pipeline/Commit` 不拥有 concrete GridPosition commit adapter。
- [x] 7.5 新增或更新 EditMode 架构扫描测试：`Service/Behavior/Pipeline` 不包含 `BehaviorMovePushRequestTypes`、`MoveDirection`、`BehaviorPushRequestInput`。
- [x] 7.6 确认架构扫描允许 approved closed generic resolver scope registration 文件存在，并记录原因。

## 8. 工具 / 配置

- [x] 8.1 如新增 TraceKind / PlanKind / EffectKind / AuthorityFact id，需要更新 `IdRegistry` Excel 表。
- [x] 8.2 使用 Python 写入或更新 Excel 配置数据，不手工编辑 xlsx 二进制。
- [x] 8.3 更新 Luban schema / generated catalog 生成器，确保新增 id 可生成到 C# static config。
- [x] 8.4 更新工具层测试，验证 id owner、kind、numericId 与 generated catalog 一致。
- [x] 8.5 确认配置表不包含运行时方向、target、winner、当前 cell 或当前 blocker。

## 9. 文档

- [x] 9.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，记录 Pipeline 每段只拥有流程协议。
- [x] 9.2 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`，记录 final effect id / conflict key / Plan Arbitration 收口。
- [x] 9.3 更新 `docs/Path/Service/Behavior/behavior-commit-path.md`，记录 Commit stage 与 concrete commit adapter 的关系。
- [x] 9.4 更新 `docs/Path/Service/Behavior/behavior-structured-trace-path.md`，记录 Trace debug-only、可关闭、关闭后 no-op。
- [x] 9.5 更新 `docs/Path/Service/Behavior/move-push-business-path.md`，记录 MovePush / Movement/Grid 作为 module adapter 接入。
- [x] 9.6 更新 `docs/Path/Build/runtime-folder-layout-path.md`，记录 Pipeline / Modules / StaticConfig 文件夹编排。
- [x] 9.7 检查并修复相关 Path 的 `依赖了谁` / `被谁依赖` 双向链。

## 10. Unity EditMode 测试

- [x] 10.1 通过 Unity MCP 运行 `BehaviorStructuredTraceTests`。
- [x] 10.2 通过 Unity MCP 运行 `BehaviorConsequencePlanTests`。
- [x] 10.3 通过 Unity MCP 运行 `BehaviorCommitTests`。
- [x] 10.4 通过 Unity MCP 运行 `BehaviorMovePushTests`。
- [x] 10.5 通过 Unity MCP 运行 `BehaviorProgramRuntimeFoundationTests`。
- [x] 10.6 通过 Unity MCP 运行 `BehaviorServiceModularContractTests`。
- [x] 10.7 通过 Unity MCP 运行 `RuntimeWorldEditorTests`。
- [x] 10.8 通过 Unity MCP 运行 `MovePushDebugPlaytestTests`。
- [x] 10.9 Unity MCP 已恢复，本轮已通过 MCP 运行本 change 相关 EditMode 测试；未跑 batchmode 测试。

## 11. 手动端到端验证

- [ ] 11.1 手动验证：Trace enabled 时 Runtime World Editor 仍能显示 Move / Push request trace timeline。
- [ ] 11.2 手动验证：Trace disabled 时 Runtime World Editor 不因无 trace buffer 报错，Move / Push 功能结果不变。
- [ ] 11.3 手动验证：空格移动、撞墙、推箱子、PushRequest 下一 tick 标准管线结果不变。
- [ ] 11.4 手动验证：同一 Body 多输入仍由 Movement Reducer 聚合，再进入 final plan。
- [ ] 11.5 手动验证：两个 final plan 冲突仍由 Plan Arbitration 决定 winner，Commit adapter 只写 accepted plan。
- [ ] 11.6 手动验证：正式/性能配置关闭 Trace 后，普通 Full Tick 不再创建新的 `BehaviorTraceRecord` buffer。

## 12. Final Validation

- [x] 12.1 运行 `openspec validate refactor-behavior-pipeline-abstraction-boundaries --strict --no-interactive`。
- [x] 12.2 运行相关工具层测试。
- [x] 12.3 确认没有未批准的分裂路径、私有 commit、私有 result lifecycle 或 EventBus。
- [ ] 12.4 所有任务真实完成后，再把 checklist 改成 `- [x]`。

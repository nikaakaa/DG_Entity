## 1. 前置确认
- [x] 1.1 读取本 change 的 `proposal.md`、`design.md`、`tasks.md` 和 spec deltas。
- [x] 1.2 确认用户已批准本 proposal，且 apply 阶段可以开始。
- [x] 1.3 运行 `openspec show remove-behavior-pipeline-deprecated-residue --json --deltas-only` 检查 delta 范围。
- [x] 1.4 确认本 change 不实现 Trace、GE、Attribute / Tag Aggregator、MovementPermission、PushWeight、AtomicPushChain 或 PushBackfill。
- [x] 1.5 确认本 change 不新增 EventBus、Channel、独立 Motion 层、私有 Commit、私有 ResultLifecycle 或新 behavior request 入口。

## 2. Payload 残留盘点
- [x] 2.1 用 `rg "\bPayload\b" Client/DG_ECS_Client/Assets/Game/Runtime/AOT Client/DG_ECS_Client/Assets/Tests/EditMode docs/Path docs/Goal openspec/specs` 列出 active payload 引用。
- [x] 2.2 区分 runtime code、test helper、Path、Goal、current spec 中的 payload 引用。
- [x] 2.3 确认 archive 历史记录不属于本次清理范围。
- [x] 2.4 确认每个 payload 引用都有替代语义：删除、改用 `Priority`、改用 typed input，或改为文档说明“已移除”。

## 3. 删除 Request / Step Payload
- [x] 3.1 从 `BehaviorRequest` 移除 `Payload` 字段。
- [x] 3.2 从 `BehaviorStep` 移除 `Payload` 字段。
- [x] 3.3 从 `BehaviorProgramRuntimeAdvanceSystem` 移除 step payload 到 request payload 的复制。
- [x] 3.4 从 MovePush downstream request 创建代码移除 `Payload = 0`。
- [x] 3.5 从 Presentation debug request 创建代码移除 `Payload = 0`。
- [x] 3.6 确认 request envelope 仍包含 `RequestId`、`Runtime`、`Owner`、`Anchor`、`Actor`、`Target`、`RequestTypeId`、`CreatedTick`、`Priority`。
- [x] 3.7 确认 priority 仍由显式 `Priority` 字段提供，不依赖 payload 替代。

## 4. 更新 Payload 相关测试
- [x] 4.1 更新 `BehaviorProgramRuntimeFoundationTests`，不再设置或断言 request payload。
- [x] 4.2 更新 `BehaviorServiceModularContractTests`，把“payload 不作为 Param0”改成“request core 不存在 payload，typed input 表达参数”。
- [x] 4.3 更新 `BehaviorClaimCandidateTests`，保留“不用 legacy payload 生成 claim”的语义但不构造 payload 字段。
- [x] 4.4 更新 `BehaviorClaimArbitrationTests`，确保 priority 测试只使用 `Priority`。
- [x] 4.5 更新 `BehaviorConsequencePlanTests`，把 `LegacyPayloadDoesNotProvideDirection` 改为 typed input 缺失测试。
- [x] 4.6 更新 `BehaviorCommitTests`、`BehaviorMovePushTests`、`BehaviorPropagationResolverTests`、`BehaviorRequestLifecycleTests`、`BehaviorTagPolicyTests` 中的 request 构造。
- [x] 4.7 运行 `rg "\bPayload\b" Client/DG_ECS_Client/Assets/Game/Runtime/AOT Client/DG_ECS_Client/Assets/Tests/EditMode`，确认 runtime 和 EditMode 测试不再引用 payload。

## 5. 清理 Aggregator 命名残留
- [x] 5.1 用 `rg "Movement Aggregator|BehaviorMovementAggregator|BehaviorMovementAggregate|behavior-movement-aggregator|MovementAggregate" Client/DG_ECS_Client/Assets/Game/Runtime/AOT Client/DG_ECS_Client/Assets/Tests/EditMode docs/Path docs/Goal openspec/specs` 列出 active 残留。
- [x] 5.2 确认 Movement Core active 文件和类型只使用 Reducer / Reduction 命名。
- [x] 5.3 更新 `BehaviorMovePushTests` 中的命名边界断言，保留“不存在旧 Aggregator 类型/文件”的保护。
- [x] 5.4 更新 Path / Goal / current specs 中仍把当前 movement reducer 称为 Aggregator 的句子。
- [x] 5.5 保留未来 GE / Attribute / Tag Aggregator 的明确未来语义说明，但不得把当前 Movement reducer 称为 GE Aggregator。
- [x] 5.6 确认 `docs/Path/Service/Behavior/behavior-movement-aggregator-path.md` 不存在，且当前使用 `behavior-movement-reducer-path.md`。

## 6. 清理排序声明和 warning
- [x] 6.1 复查 `BehaviorServiceSystemGroups.cs`、`BehaviorRequestResultLifecycleSystem.cs`、`BehaviorRequestResultCleanupSystem.cs`、`BehaviorProgramRuntimeAdvanceSystem.cs`、`BehaviorResultResolveSystem.cs` 的 `UpdateBefore` / `UpdateAfter`。
- [x] 6.2 移除或修正 Unity 报告无效的 `BehaviorRequestResultLifecycleSystem -> BehaviorRequestResultCleanupSystem` 排序声明。
- [x] 6.3 移除或修正 Unity 报告无效的 `BehaviorProgramRuntimeAdvanceSystem -> BehaviorResultResolveSystem` 排序声明。
- [x] 6.4 确认 Runtime / Request、Resolver、Claim、Consequence Resolve、Plan Arbitration、Commit、Result Lifecycle 主链路顺序不变。
- [x] 6.5 增加或更新真实 `TickServiceSystemGroup` / 等价 harness 测试，验证 current tick request 可以进入 downstream terminal，且 same tick result 不递归恢复 runtime。
- [x] 6.6 运行相关测试后检查 Unity Console，不应再出现上述 invalid ordering warning。

## 7. Path / Goal / OpenSpec 文档更新
- [x] 7.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，删除 active payload 字段描述，说明参数走 typed input / 未来参数系统。
- [x] 7.2 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`，把 legacy payload 方向测试改成缺失 typed direction 测试。
- [x] 7.3 更新 `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`，确认当前 reducer 命名和 v0 债务描述准确。
- [x] 7.4 更新 `docs/Path/Service/Behavior/behavior-commit-path.md` 和 `move-push-business-path.md` 中受 payload / ordering / reducer 命名影响的语句。
- [x] 7.5 递归检查受影响 Path 的 `依赖了谁` / `被谁依赖` 双向链接。
- [x] 7.6 更新相关 `docs/Goal/Service/Behavior` 中 active legacy payload 或旧 aggregator 残留；如果局部编码异常无法安全改写，记录保留原因和替代 Path 事实。
- [x] 7.7 更新 `openspec/specs` 或当前 change delta 对应的 requirement，使归档后 current specs 不再要求 legacy payload。

## 8. 自动测试
- [x] 8.1 运行 Unity EditMode 测试 `BehaviorProgramRuntimeFoundationTests`。
- [x] 8.2 运行 Unity EditMode 测试 `BehaviorServiceModularContractTests`。
- [x] 8.3 运行 Unity EditMode 测试 `BehaviorClaimCandidateTests`。
- [x] 8.4 运行 Unity EditMode 测试 `BehaviorClaimArbitrationTests`。
- [x] 8.5 运行 Unity EditMode 测试 `BehaviorConsequencePlanTests`。
- [x] 8.6 运行 Unity EditMode 测试 `BehaviorCommitTests`。
- [x] 8.7 运行 Unity EditMode 测试 `BehaviorMovePushTests`。
- [x] 8.8 运行 Unity EditMode 测试 `BehaviorPropagationResolverTests`。
- [x] 8.9 运行 Unity EditMode 测试 `BehaviorRequestLifecycleTests`。
- [x] 8.10 运行 Unity EditMode 测试 `BehaviorTagPolicyTests`。

## 9. OpenSpec 与静态验证
- [x] 9.1 运行 `openspec validate remove-behavior-pipeline-deprecated-residue --strict --no-interactive`。
- [x] 9.2 运行 `openspec validate --all --strict --no-interactive`。
- [x] 9.3 运行 payload active 搜索，确认只在历史 archive 或本 change 文档中出现允许残留。
- [x] 9.4 运行 aggregator active 搜索，确认旧 Movement Aggregator 只在历史 archive 或迁移说明中出现允许残留。
- [x] 9.5 运行 Path dependency checker；如工具不可用，记录人工双向依赖检查结果。

## 10. 手动端到端验证
- [x] 10.1 在 Unity 中运行 `DG Entity/Debug/Setup Move Push Playtest`。
- [ ] 10.2 Play `BootStrap` 进入 `MovePushDebug`。
- [ ] 10.3 放置 `Actor(0,0)`，前方为空，执行 Move Right + Full Tick，确认 Actor 到 `(1,0)`。
- [ ] 10.4 放置 `Wall(1,0)`，执行 Move Right + Full Tick，确认 Actor 不动且 request blocked。
- [ ] 10.5 放置 `PushBox(1,0)`，执行 Move Right + Full Tick，确认只创建 ready tick PushRequest，Actor / PushBox 不动。
- [ ] 10.6 再 Full Tick 一次，确认 PushRequest 按当前事实推动 PushBox 到 `(2,0)`。
- [ ] 10.7 检查 Unity Console，确认没有本 change 覆盖的 invalid ordering warning。

> 说明：10.2-10.7 未勾选。MCP 中尝试 Play 后 Unity 停在 `is_playing=true / is_changing=true` 的 playmode transition，Default ECS World 可见但 PlayerLoop 未推进 `TickDriverRequest`，因此没有完成真实手动端到端验证。等 Unity Editor 正常进入稳定 Play 状态后按上述步骤手动确认。

## 11. 完成收尾
- [ ] 11.1 确认所有任务真实完成后，再把 checklist 改为 `- [x]`。
- [x] 11.2 最终说明列出删除了哪些残留、跑了哪些测试、还有哪些刻意未清的 v0 债务。

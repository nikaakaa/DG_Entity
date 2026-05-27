## 1. 前置确认
- [x] 1.1 确认本 change 只做 Consequence 模块接入合同，不实现 Rooted、GE 消费、GA -> GE bridge、Damage、Attribute 或运行时可变 handler registry。
- [x] 1.2 检查 `refactor-behavior-module-boundaries` 的目录 / 阶段命名是否已完成或是否存在冲突。
- [x] 1.3 读取 `behavior-consequence-plan`、`behavior-service-modular-contracts`、`behavior-movement-reducer` 和 `behavior-move-push` 当前 specs。
- [x] 1.4 确认现有 MovePush / Movement 路径仍作为第一条合同验证样例。

## 2. Consequence 合同数据整理
- [x] 2.1 检查现有 `Pipeline/Consequence` 是否只包含 stage / contract，不混入具体 MovePush 业务。
- [x] 2.2 如需要，新增最小 Consequence 模块合同组件或 marker，用于表达模块输出已由当前 tick 生成。
- [x] 2.3 如需要，补充共享 helper 读取 `BehaviorRequest`、stage filter、resolver output 和当前 tick，但 helper 不持有状态。
- [x] 2.4 不新增运行时可变 handler registry、运行时反射扫描、EventBus 或独立 request 入口；编译期生成静态 catalog 只作为 metadata 来源。

## 3. MovePush / Movement 合同对齐
- [x] 3.1 检查 MovePush request declaration 只写 typed request input / resolver declaration / policy data，不写 consequence。
- [x] 3.2 检查 MovePush consequence producer 只写 Movement contribution 或 terminal，不写 plan arbitration winner、commit fact、result 或 runtime state。
- [x] 3.3 检查 Movement Core reducer / solve / plan build 只在 Consequence Resolve 内部运行。
- [x] 3.4 检查 Movement Plan Build 只通过 `BehaviorConsequencePlan`、`BehaviorGridDisplacementEffect` 和 `BehaviorPlanConflictKey` 进入 Plan Arbitration。

## 4. 未来模块边界占位
- [x] 4.1 在文档中记录 Rooted / Conveyor / Wind 未来应作为 Movement producer 或 typed reducer input，不直接写 GridPosition。
- [x] 4.2 在文档中记录 ApplyGE 未来应通过 approved GE boundary 或 downstream request，不直接写 `ActiveGameplayEffect`。
- [x] 4.3 在文档中记录 Damage / Attribute / Tag / Relation intent 未来需要独立 typed effect / reducer / authority boundary，不复用 Movement Reducer。
- [x] 4.4 明确本 change 不消费 `OwnedGameplayTag` / `GameplayModifierAggregate`。

## 5. EditMode 合同测试
- [x] 5.1 增加或更新测试：Consequence module 可以在 request ready、resolver succeeded 后通过 approved output 生成 plan。
- [x] 5.2 增加或更新测试：Consequence module failure 只写 `BehaviorRequestTerminal`，最终 result 由 request-result lifecycle 生成。
- [x] 5.3 增加或更新测试：Consequence module 不写 `GridPosition`、`TreeChild`、`GraphEdge`、`BodyMember`、`PendingDestroy`、`BehaviorResult` 或 runtime state。
- [x] 5.4 增加或更新测试：MovePush declaration 不产生 consequence 输出。
- [x] 5.5 增加或更新测试：Movement contribution producer、reducer、solve、plan build 顺序仍在 `BehaviorConsequenceResolveSystemGroup` 内。
- [x] 5.6 增加或更新测试：Plan Arbitration 仍只读取 plan / conflict key，不读取 raw movement contribution。
- [x] 5.7 增加或更新测试：合同测试不需要任何 GE runtime 事实或 tag / modifier view。

## 6. Path 文档更新
- [x] 6.1 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`，增加 Consequence 模块接入合同和禁止写入边界。
- [x] 6.2 更新 `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`，说明 Movement reducer 是 Movement 内部 typed reducer，不是通用 Consequence framework。
- [x] 6.3 更新 `docs/Path/Service/Behavior/move-push-business-path.md`，说明 MovePush 作为 concrete module 如何接入 Consequence。
- [x] 6.4 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 的整体链路说明。
- [x] 6.5 递归检查并更新相关 Path 的 `依赖了谁` / `被谁依赖` 双向链接。
- [x] 6.6 运行 Path link checker 并修复错误。

## 7. 自动验证
- [x] 7.1 运行相关 Unity EditMode 测试：`BehaviorConsequencePlanTests`。
- [x] 7.2 运行相关 Unity EditMode 测试：`BehaviorMovePushTests`。
- [x] 7.3 运行相关 Unity EditMode 测试：`BehaviorServiceModularContractTests`。
- [x] 7.4 运行相关 Unity EditMode 测试：`BehaviorCommitTests`。
- [x] 7.5 运行 `openspec validate add-behavior-consequence-module-contract --strict --no-interactive`。
- [x] 7.6 运行 `openspec validate --all --strict --no-interactive`，如其它活跃 change 导致失败则记录原因。

## 8. 手动端到端验证步骤
- [x] 8.1 提供步骤：打开 `BootStrap` 并进入 `MovePushDebug`。
- [x] 8.2 提供步骤：使用 RuntimeWorldEditor 放置 Actor 和空目标格，触发 Move Right + Full Tick。
- [x] 8.3 提供验收点：确认 MovePush 仍通过 standard BehaviorRequest -> Resolver -> Consequence -> Plan -> Commit -> Result 链路移动。
- [x] 8.4 提供验收点：放置 Wall 阻挡，确认 Consequence failure 进入 terminal/result，不产生 plan 或权威写入。
- [x] 8.5 提供验收点：放置 PushBox，确认 downstream PushRequest 仍走标准 ready-tick 链路，不由 Consequence 直接写下游位移。
- [x] 8.6 提供验收点：全程确认没有新增 EventBus、独立 Motion 队列、直接 `BehaviorResult` 创建、直接 runtime 恢复或 GE 写入。

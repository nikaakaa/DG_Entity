## 1. 规格和边界确认

- [x] 1.1 读取本 change 的 `proposal.md`、`design.md`、`tasks.md` 和 spec deltas。
- [x] 1.2 确认用户已批准本 proposal，且 apply 阶段可以开始。
- [x] 1.3 运行 `openspec show rename-movement-aggregator-reducer --json --deltas-only` 检查 delta 范围。
- [x] 1.4 确认不实现 GE / Attribute / Tag / ActiveEffect。
- [x] 1.5 确认不新增 EventBus、Channel、独立 Motion 层、独立 Commit 路径或新的 behavior request 入口。
- [x] 1.6 确认不拆分 Neutralized / Unresolved terminal owner，只记录为 v0 债务。

## 2. 当前代码引用盘点

- [x] 2.1 用 `rg "MovementAggregator|Movement Aggregator|MovementAggregate|movement aggregator|Aggregator"` 搜索 runtime、tests、docs、openspec。
- [x] 2.2 列出所有 `BehaviorMovementAggregatorSystem` 编译引用。
- [x] 2.3 列出所有 `BehaviorMovementAggregate*` 类型引用。
- [x] 2.4 列出所有测试名、fixture 字段、helper 名中包含 aggregator / aggregate 的引用。
- [x] 2.5 确认搜索结果里没有 GE 代码被误纳入本 change。

## 3. Movement Core 代码重命名

- [x] 3.1 将 `BehaviorMovementAggregatorSystem.cs` 文件名改为 `BehaviorMovementContributionReducerSystem.cs`。
- [x] 3.2 将 `BehaviorMovementAggregatorSystem` 类型改为 `BehaviorMovementContributionReducerSystem`。
- [x] 3.3 将 `BehaviorMovementAggregateStatus` 改为 `BehaviorMovementReductionStatus`。
- [x] 3.4 将 `BehaviorMovementAggregate` 改为 `BehaviorMovementReduction`。
- [x] 3.5 将 `BehaviorMovementAggregateSource` 改为 `BehaviorMovementReductionSource`。
- [x] 3.6 将 `BehaviorMovementAggregateGenerated` 改为 `BehaviorMovementReductionGenerated`。
- [x] 3.7 将局部变量、helper 名和私有方法中的 aggregate / aggregator 命名改为 reduction / reducer。
- [x] 3.8 确认 enum 成员 `Neutralized` / `Unresolved` 等语义不变。
- [x] 3.9 确认 reducer 仍不写 `GridPosition`、Tree、Graph、Body、Destroy、GameplayTag authority facts 或 `BehaviorResult`。

## 4. Movement / MovePush 系统引用更新

- [x] 4.1 更新 `BehaviorMovePushMovementContributionSystem` 的 `UpdateBefore` 目标。
- [x] 4.2 更新 `BehaviorMovementSolveSystem` 读取的 reduction component / source buffer 名称。
- [x] 4.3 更新 `BehaviorMovementPlanBuildSystem` 读取的 reduction source 名称。
- [x] 4.4 更新 `BehaviorMovePushBlockedByPushableSystem` 读取的 reduction source 名称。
- [x] 4.5 确认 MovePush 仍只产生 `BehaviorMovementContribution`，不生成 final plan 或写权威事实。
- [x] 4.6 确认 PushRequest ready tick、dedupe、causality 语义不变。

## 5. 自动测试更新

- [x] 5.1 更新 `BehaviorMovePushTests` 中 system 字段、创建系统和 helper 命名。
- [x] 5.2 更新 `BehaviorConsequencePlanTests` 中 system 字段、创建系统和 helper 命名。
- [x] 5.3 将 `SameBodySameTickSameDirectionContributionsCreateOnePlanAndCommitCompletesSources` 等测试描述中的 aggregator 语义改为 reducer / reduction。
- [x] 5.4 保留并通过同向 contribution 合成一个 plan 的测试。
- [x] 5.5 保留并通过反向 contribution neutralized 且 source terminal 的测试。
- [x] 5.6 保留并通过垂直轴 contribution unresolved 且 source terminal 的测试。
- [x] 5.7 保留并通过 `BlockedByPushable` 只由 MovePush handler 创建 PushRequest 的测试。
- [x] 5.8 新增或更新测试断言：reducer 不创建 PushRequest、不写 GridPosition、不创建 BehaviorResult。
- [x] 5.9 新增或更新命名边界测试：Movement Core 文件 / 类型不再包含 `Aggregator` 命名。

## 6. 文档更新

- [x] 6.1 将 `docs/Path/Service/Behavior/behavior-movement-aggregator-path.md` 迁移为 reducer 命名文档。
- [x] 6.2 更新该 Path 的标题、目的、流程、当前系统、当前问题和测试清单中的 Aggregator 命名。
- [x] 6.3 在 reducer Path 中明确 GE 不是当前实现，未来 GE 只可作为批准后的参数 / fact / typed plan 来源。
- [x] 6.4 在 reducer Path 中记录 v0 terminal 混合点债务：Neutralized / Unresolved terminal 仍由 reducer 写入。
- [x] 6.5 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 中 movement 链路和 GE 边界描述。
- [x] 6.6 更新 `docs/Path/Service/Behavior/move-push-business-path.md` 中 Movement Aggregator 命名。
- [x] 6.7 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md` 中 final plan 前 reducer 边界。
- [x] 6.8 更新 `docs/Path/Service/Behavior/behavior-commit-path.md` 中上游 movement reducer 描述。
- [x] 6.9 递归检查所有受影响 Path 的 `依赖了谁` / `被谁依赖` 双向链接。
- [x] 6.10 运行 Path dependency checker；如果仓库没有脚本，记录等价人工双向依赖检查命令和结果。

## 7. OpenSpec 当前事实更新

- [x] 7.1 更新 `openspec/specs/behavior-consequence-plan/spec.md` 中 typed reducer / final plan 前置边界。
- [x] 7.2 更新 `openspec/specs/behavior-service-modular-contracts/spec.md` 中 Consequence Resolve 内部 reducer 边界。
- [x] 7.3 更新 `openspec/specs/behavior-move-push/spec.md` 中标准 MoveRequest 链路命名。
- [x] 7.4 归档或合并时确保不再保留误导性的 `behavior-movement-aggregator` 当前 capability 名称。
- [x] 7.5 运行 `openspec validate rename-movement-aggregator-reducer --strict --no-interactive`。
- [x] 7.6 运行 `openspec validate --all --strict --no-interactive`。

## 8. 自动验证

- [x] 8.1 运行 Unity EditMode 测试 `BehaviorMovePushTests`。
- [x] 8.2 运行 Unity EditMode 测试 `BehaviorConsequencePlanTests`。
- [x] 8.3 运行 Unity EditMode 测试 `BehaviorCommitTests`。
- [x] 8.4 运行 Unity EditMode 测试 `BehaviorServiceModularContractTests`。
- [x] 8.5 如果 Unity 命令行不可用，记录不可运行原因，并给出用户在 Unity Test Runner 中需要执行的测试类。

## 9. 手动端到端验证

- [x] 9.1 运行 `DG Entity/Debug/Setup Move Push Playtest`。
- [x] 9.2 Play `BootStrap` 进入 `MovePushDebug`。
- [x] 9.3 放置 `Actor(0,0)`，前方为空，执行 Move Right + Full Tick，确认 Actor 到 `(1,0)`。
- [x] 9.4 放置 `Wall(1,0)`，执行 Move Right + Full Tick，确认 Actor 不动且 request blocked。
- [x] 9.5 放置 `PushBox(1,0)`，执行 Move Right + Full Tick，确认只创建 ready tick PushRequest，Actor / PushBox 不动。
- [x] 9.6 再 Full Tick 一次，确认 PushRequest 按当前事实推动 PushBox 到 `(2,0)`。
- [x] 9.7 用测试或调试入口制造同 tick 同 Body 同向 movement source，确认只生成一个 final plan，Commit 后 source 都 succeeded。
- [x] 9.8 制造同 tick 同 Body 反向 movement source，确认没有 plan，source terminal detail 为 `MovementNeutralized`。
- [x] 9.9 制造同 tick 同 Body 垂直轴 movement source，确认没有 diagonal 位移，source terminal detail 为 `MovementUnresolved`。

## 10. 完成收尾

- [x] 10.1 再次用 `rg "Movement Aggregator|BehaviorMovementAggregator|MovementAggregate|behavior-movement-aggregator"` 检查剩余命名。
- [x] 10.2 对剩余命中逐项判断：必须是历史 archive / proposal 引用，或作为明确迁移说明保留。
- [x] 10.3 确认所有任务真实完成后，再把 checklist 改为 `- [x]`。
- [x] 10.4 最终说明列出已改文件、测试结果、未改原因和用户手动验证步骤。

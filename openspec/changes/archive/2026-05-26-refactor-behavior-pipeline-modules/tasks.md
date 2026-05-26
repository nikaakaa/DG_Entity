## 1. 前置确认
- [x] 1.1 确认本 change 只做目录、命名、文档和边界测试，不改变行为语义。
- [x] 1.2 确认 `fix-movement-plan-source-results` 已完成或不会被本目录迁移掩盖。
- [x] 1.3 确认 `refactor-behavior-module-boundaries` 已完成、归档或明确处理剩余冲突。
- [x] 1.4 确认本 change 不新增 EventBus、Motion 层、Motion queue、Commit 旁路或 ResultLifecycle 旁路。
- [x] 1.5 确认 Unity `.meta` 文件随目录迁移保留。

## 2. Pipeline 目录准备
- [x] 2.1 新建 `Service/Behavior/Pipeline` 目录。
- [x] 2.2 新建 `Pipeline/Runtime`、`Pipeline/Request`、`Pipeline/Policy`、`Pipeline/Resolver`、`Pipeline/Claim`、`Pipeline/Consequence`、`Pipeline/Plan`、`Pipeline/Commit`、`Pipeline/Result`、`Pipeline/Presentation`、`Pipeline/Systems`。
- [x] 2.3 迁移稳定 runtime / request / result lifecycle 代码到 Pipeline 对应目录。
- [x] 2.4 迁移 resolver / claim / plan / commit / presentation stage 代码到 Pipeline 对应目录。
- [x] 2.5 保持 C# 类型名和 system group 顺序不变，除非单项任务明确重命名。

## 3. Movement 模块目录准备
- [x] 3.1 新建 `Service/Behavior/Modules/Movement`。
- [x] 3.2 新建 `Modules/Movement/Core/Components` 和 `Modules/Movement/Core/Systems`。
- [x] 3.3 新建 `Modules/Movement/Grid/Components` 和 `Modules/Movement/Grid/Systems`。
- [x] 3.4 新建 `Modules/Movement/MovePush/Request/Components` 和 `Modules/Movement/MovePush/Request/Systems`。
- [x] 3.5 新建 `Modules/Movement/MovePush/Consequence/Systems`。
- [x] 3.6 预留 `Modules/Movement/Wind` 和 `Modules/Movement/Conveyor` 仅在文档中说明，不创建空运行时代码目录，除非实现需要。

## 4. Movement 代码迁移
- [x] 4.1 将 movement contribution / aggregate / outcome 契约迁移到 `Modules/Movement/Core/Components`。
- [x] 4.2 将 movement aggregator 系统迁移到 `Modules/Movement/Core/Systems`。
- [x] 4.3 将 grid movement solve 系统迁移到 `Modules/Movement/Grid/Systems`。
- [x] 4.4 将 grid movement plan build 系统迁移到 `Modules/Movement/Grid/Systems`。
- [x] 4.5 评估并执行 `BehaviorMovementSolveSystem` -> `BehaviorGridMovementSolveSystem` 命名迁移；如风险过大，记录为后续任务。
- [x] 4.6 评估并执行 `BehaviorMovementPlanBuildSystem` -> `BehaviorGridMovementPlanBuildSystem` 命名迁移；如风险过大，记录为后续任务。
- [x] 4.7 将 MovePush request components 迁移到 `Modules/Movement/MovePush/Request/Components`。
- [x] 4.8 将 MovePush declaration systems 迁移到 `Modules/Movement/MovePush/Request/Systems`。
- [x] 4.9 将 MovePush contribution producer 和 pushable handler 迁移到 `Modules/Movement/MovePush/Consequence/Systems`。

## 5. 引用和路径更新
- [x] 5.1 更新所有 `UpdateBefore` / `UpdateAfter` 引用，保持系统顺序不变。
- [x] 5.2 更新测试中使用的文件路径断言。
- [x] 5.3 更新 asmdef / assembly reference 如有路径限制。
- [x] 5.4 确认 `Pipeline` 不引用 `Modules/Movement/MovePush` 具体类型。
- [x] 5.5 确认 `Modules` 不新增私有 Commit、ResultLifecycle 或 TickPipeline 入口。

## 6. EditMode 自动测试
- [x] 6.1 测试 Behavior 主阶段顺序保持 Runtime / Request -> Resolver -> Claim -> Consequence -> Plan -> Commit -> Result。
- [x] 6.2 测试 MovePush declaration 仍运行在 request declaration stage。
- [x] 6.3 测试 MovePush producer 仍早于 Movement Aggregator。
- [x] 6.4 测试 Movement Aggregator 仍早于 GridMovement solve。
- [x] 6.5 测试 GridMovement plan build 仍早于 Plan Arbitration。
- [x] 6.6 测试 Commit 仍是唯一 `GridPosition` 写入入口。
- [x] 6.7 测试 Pipeline 目录源码不引用 MovePush concrete request type。
- [x] 6.8 测试 Modules 没有新增 `BehaviorResult` 创建系统或 direct Commit path。

## 7. 文档
- [x] 7.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`。
- [x] 7.2 更新 `docs/Path/Service/Behavior/behavior-movement-aggregator-path.md`。
- [x] 7.3 更新 `docs/Path/Service/Behavior/move-push-business-path.md`。
- [x] 7.4 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`。
- [x] 7.5 更新 `docs/Path/Service/Behavior/behavior-commit-path.md`。
- [x] 7.6 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md` 中的 Behavior 路径引用。
- [x] 7.7 更新相关 Goal 文档。
- [x] 7.8 递归检查并更新所有受影响 Path 的 `依赖了谁` / `被谁依赖`。
- [x] 7.9 运行 Path link checker 并修复错误。

## 8. 验证
- [x] 8.1 运行 `BehaviorServiceModularContractTests`。
- [x] 8.2 运行 `BehaviorMovePushTests`。
- [x] 8.3 运行 `BehaviorConsequencePlanTests`。
- [x] 8.4 运行 `BehaviorCommitTests`。
- [x] 8.5 运行 `BehaviorProgramRuntimeFoundationTests`。
- [x] 8.6 运行 `BehaviorPropagationResolverTests`。
- [x] 8.7 运行 `openspec validate refactor-behavior-pipeline-modules --strict --no-interactive`。
- [x] 8.8 运行 `openspec validate --all --strict --no-interactive`；如其他活跃 change 导致失败，记录原因。
- [x] 8.9 手动在 Unity Project 视图确认 Behavior 下能清楚看到 `Pipeline` 和 `Modules`。
- [x] 8.10 手动验证 MovePushDebug Empty Move / Push Box / Blocked 行为没有变化。

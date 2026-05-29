## 1. OpenSpec

- [x] 1.1 阅读 `openspec/project.md`、当前 active changes 和 `behavior-program-runtime` spec。
- [x] 1.2 阅读现有 VM runtime 代码：`BehaviorProgramComponents.cs`、`BehaviorStartRequestSystem.cs`、`BehaviorProgramRuntimeAdvanceSystem.cs`、`BehaviorDefinitionConfigWriter.cs`、`BehaviorDefinitionValidator.cs`。
- [x] 1.3 阅读当前行为静态配置表 change，确认本 change 复用 `Config/Luban`、`IdRegistry` 和 `Service/Behavior/StaticConfig` 边界。
- [x] 1.4 创建 change `add-behavior-program-static-config-tables`。
- [x] 1.5 编写 `proposal.md`。
- [x] 1.6 编写 `design.md`，明确表里配什么、不配什么、启动行为用 `BehaviorDefinitionId`、definition 预创建、step 用编号。
- [x] 1.7 编写 `behavior-program-runtime` spec delta。
- [x] 1.8 运行 `openspec validate add-behavior-program-static-config-tables --strict --no-interactive`。
- [x] 1.9 获得用户批准后再进入实现阶段。

## 2. Excel 表源

> 已验证：`Tool/gen-behavior-static-config.ps1` 可从 Excel writer 重新生成 Luban JSON 和 Unity catalog；`BehaviorIdRegistry.xlsx` 中已有 `尝试移动`、`后果阻塞`、`计划拒绝`、`推动请求已创建` 等 id。

- [x] 2.1 扩展 `BehaviorIdRegistry.xlsx`，新增 `kind = BehaviorDefinition`。
- [x] 2.2 为样例行为写入 `behaviorId = 尝试移动` 或等价字符串 id。
- [x] 2.3 设计 `BehaviorDefinition.xlsx` workbook / sheet 名称。
- [x] 2.4 设计 `BehaviorDefinition` 表头：`behaviorId`、`runtimeMaxStepsPerTick`、`enabled`、`desc`。
- [x] 2.5 写入样例行为 definition 行。
- [x] 2.6 设计 `BehaviorProgramStep.xlsx` workbook / sheet 名称。
- [x] 2.7 设计 `BehaviorProgramStep` 表头：`behaviorId`、`stepIndex`、`op`、`requestId`、`priority`、`waitTicks`、`resultContinuationDelayTicks`、`targetStepIndex`、`branchFallbackMode`、`desc`。
- [x] 2.8 写入样例 `WaitRequest(MoveRequest)` step。
- [x] 2.9 写入样例 `BranchOnLastResult` step。
- [x] 2.10 写入样例 `Finish` step。
- [x] 2.11 写入样例 `WaitRequest(PushRequest)` step。
- [x] 2.12 写入样例 `Fail` step。
- [x] 2.13 设计 `BehaviorResultTransition.xlsx` workbook / sheet 名称。
- [x] 2.14 设计 `BehaviorResultTransition` 表头：`behaviorId`、`fromStepIndex`、`resultClassId`、`reasonMatchMode`、`reasonId`、`nextStepIndex`、`desc`。
- [x] 2.15 写入样例 `Succeeded -> Finish` transition。
- [x] 2.16 写入样例 `Blocked + Pushable -> PushRequest` transition。
- [x] 2.17 写入样例 `Rejected -> Fail` transition。
- [x] 2.18 写入样例 `Failed -> Fail` transition。
- [x] 2.19 确认表中不出现方向、target entity、blocker、winner、当前格查询结果或本次执行数值字段。

## 3. Luban Schema

- [x] 3.1 扩展 `behavior_static_config.xml`。
- [x] 3.2 定义 `BehaviorDefinitionRow` bean。
- [x] 3.3 定义 `BehaviorProgramStepRow` bean。
- [x] 3.4 定义 `BehaviorResultTransitionRow` bean。
- [x] 3.5 定义 `TbBehaviorDefinition` 表。
- [x] 3.6 定义 `TbBehaviorProgramStep` 表。
- [x] 3.7 定义 `TbBehaviorResultTransition` 表。
- [x] 3.8 为 `behaviorId` 增加 `IdRegistry` 引用或等价生成期校验。
- [x] 3.9 为 `requestId` 增加 `IdRegistry(RequestType)` 引用或等价生成期校验。
- [x] 3.10 为 `reasonId` 增加 `IdRegistry(ResultReason)` 引用或等价生成期校验。
- [x] 3.11 确认 `op` 只允许现有 `BehaviorStepAdvanceMode` 稳定指令集。
- [x] 3.12 确认现有 request declaration 表和 smoke 表继续可生成。

## 4. Python 写表工具

- [x] 4.1 更新 Python workbook writer。
- [x] 4.2 让 writer 创建 / 更新 `BehaviorDefinition.xlsx`。
- [x] 4.3 让 writer 创建 / 更新 `BehaviorProgramStep.xlsx`。
- [x] 4.4 让 writer 创建 / 更新 `BehaviorResultTransition.xlsx`。
- [x] 4.5 让 writer 写入 Luban 需要的表头、类型行、注释行。
- [x] 4.6 让 writer 写入样例 definition / step / transition 数据。
- [x] 4.7 重复运行 writer 时输出稳定。
- [x] 4.8 不让 writer 生成 Unity 权威运行时事实。

## 5. Catalog 生成工具

- [x] 5.1 更新行为静态配置生成脚本，读取新的 Luban `Generated/Data` 输出。
- [x] 5.2 解析 `BehaviorDefinition` 行为 id 为 `BehaviorDefinitionId.numericId`。
- [x] 5.3 解析 `BehaviorProgramStep.requestId` 为 `BehaviorRequestTypeId` 数字 id。
- [x] 5.4 解析 `BehaviorResultTransition.reasonId` 为 `BehaviorResultReasonId` 数字 id。
- [x] 5.5 校验重复 `behaviorId` 失败。
- [x] 5.6 校验同一 behavior 下重复 `stepIndex` 失败。
- [x] 5.7 校验同一 behavior 下 `stepIndex` 从 0 开始且连续。
- [x] 5.8 校验 `WaitRequest` 必须有 `requestId`。
- [x] 5.9 校验非 `WaitRequest` 不得有 `requestId`。
- [x] 5.10 校验 `Jump.targetStepIndex` 必须存在。
- [x] 5.11 校验 `BranchOnLastResult` fallback 为 `JumpToTarget` 时 `targetStepIndex` 必须存在。
- [x] 5.12 校验 `Finish` / `Fail` 不得携带 request 或 target。
- [x] 5.13 校验 transition 的 `fromStepIndex` 必须存在。
- [x] 5.14 校验 transition 的 from step 必须是 `BranchOnLastResult`。
- [x] 5.15 校验 transition 的 `nextStepIndex` 必须存在。
- [x] 5.16 校验重复 Exact transition 失败。
- [x] 5.17 校验重复 Any transition 失败。
- [x] 5.18 校验 Exact transition 必须有 `reasonId`。
- [x] 5.19 校验 Any transition 不依赖 `reasonId`。
- [x] 5.20 生成 `BehaviorGeneratedDefinitionCatalog.cs` 或等价 runtime catalog 到 `Service/Behavior/StaticConfig/Generated`。
- [x] 5.21 确认生成 catalog 不落入 `Pipeline` 目录。

## 6. Runtime 接入

- [x] 6.1 新增 `BehaviorDefinitionId` runtime id 类型。
- [x] 6.2 为预创建的 definition entity 写入 `BehaviorDefinitionId` 组件或等价 lookup key。
- [x] 6.3 新增 `BehaviorGeneratedDefinitionBootstrapSystem` 或等价 bootstrap，放在 `Service/Behavior/StaticConfig/Systems`。
- [x] 6.4 Bootstrap 从 generated catalog 创建 `BehaviorDefinition` entity。
- [x] 6.5 Bootstrap 写入 `BehaviorDefinition` 组件。
- [x] 6.6 Bootstrap 写入 `BehaviorStep` buffer。
- [x] 6.7 Bootstrap 写入 `BehaviorResultTransition` buffer。
- [x] 6.8 Bootstrap 调用 `BehaviorDefinitionValidator` 并报告诊断。
- [x] 6.9 Bootstrap 不创建 `BehaviorRequest`。
- [x] 6.10 Bootstrap 不写 resolver output、contribution、plan、result、transient event 或权威事实。
- [x] 6.11 将 `BehaviorStartRequest` 从直接持有 `Entity Definition` 迁移为持有 `BehaviorDefinitionId`。
- [x] 6.12 更新 `BehaviorStartRequestSystem`，通过 `BehaviorDefinitionId` 查找预创建 definition entity。
- [x] 6.13 未找到 definition id 时不创建 runtime，并走确定性失败或诊断路径。
- [x] 6.14 保持 `BehaviorProgramRuntimeAdvanceSystem` 只消费 `BehaviorDefinitionRef` 指向的 runtime definition entity。
- [x] 6.15 确认 `Pipeline/Runtime` 不读取 Excel、Luban JSON、字符串 id、反射 metadata 或 editor object。

## 7. 自动测试：工具层

- [x] 7.1 测试重复 `behaviorId` 失败。
- [x] 7.2 测试重复 `stepIndex` 失败。
- [x] 7.3 测试 stepIndex 断号失败。
- [x] 7.4 测试缺失 requestId 引用失败。
- [x] 7.5 测试 requestId kind 不匹配失败。
- [x] 7.6 测试缺失 reasonId 引用失败。
- [x] 7.7 测试 reasonId kind 不匹配失败。
- [x] 7.8 测试 Jump target 越界失败。
- [x] 7.9 测试 transition from 非 BranchOnLastResult 失败。
- [x] 7.10 测试 transition next 越界失败。
- [x] 7.11 测试重复 Exact transition 失败。
- [x] 7.12 测试重复 Any transition 失败。
- [x] 7.13 测试生成输出稳定。

## 8. 自动测试：Unity EditMode

- [x] 8.1 新增或调整 EditMode 测试：生成 definition catalog 能创建 `BehaviorDefinition` entity。
- [x] 8.2 测试 `BehaviorStartRequest` 通过 `BehaviorDefinitionId` 启动 runtime。
- [x] 8.3 测试未知 `BehaviorDefinitionId` 不创建 runtime。
- [x] 8.4 测试配置 `WaitRequest` step 只发标准 `BehaviorRequest` envelope。
- [x] 8.5 测试配置 `WaitRequest` 不写 resolver output、movement contribution、plan 或权威事实。
- [x] 8.6 测试配置 `BranchOnLastResult` 按 Exact reason 跳转。
- [x] 8.7 测试配置 `BranchOnLastResult` 按 Any reason 跳转。
- [x] 8.8 测试 Exact transition 优先于 Any transition。
- [x] 8.9 测试配置 Jump / Branch loop 仍受 runtime / world budget 限制。
- [x] 8.10 测试 generated definition catalog 不在 `Pipeline` 目录。
- [x] 8.11 测试 VM hot path 不读取 Excel、Luban JSON、反射 metadata 或 editor object。
- [x] 8.12 测试 VM 控制流不引用 MovePush 具体输入组件或 movement reducer 内部组件。
- [x] 8.13 通过 Unity MCP 运行 `BehaviorProgramRuntimeFoundationTests`。
- [x] 8.14 通过 Unity MCP 运行 `BehaviorRuntimeKernelTests`。
- [x] 8.15 通过 Unity MCP 运行 `BehaviorRequestLifecycleTests`。
- [x] 8.16 通过 Unity MCP 运行 `BehaviorMovePushTests` 中受 start request / generated config 影响的用例。
- [x] 8.17 Unity MCP 已连接并运行对应 EditMode 测试；未使用 batchmode。

## 9. 文档

- [x] 9.1 更新 `Config/Luban/README.md`，记录 VM 控制流表和生成步骤。
- [x] 9.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，记录 `BehaviorDefinitionId -> definition entity` 启动路径。
- [x] 9.3 更新 Path 文档中的当前代码路径。
- [x] 9.4 检查相关 Path 的 `依赖了谁` / `被谁依赖` 双向链。
- [x] 9.5 记录 `Pipeline` 不承载 generated definition catalog。

## 10. 手动端到端验证

- [x] 10.1 手动验证：打开 Excel，确认一个行为定义只配置 definition、step 和 transition。
- [x] 10.2 手动验证：确认 step 使用 `stepIndex` 编号，不使用额外 step 字符串 id。
- [x] 10.3 手动验证：确认表中不配置方向、target entity、blocker、winner 或本次执行数值。
- [x] 10.4 手动验证：运行生成脚本后，generated definition catalog 数字 id 来自 `IdRegistry`。
- [x] 10.5 手动验证：在 Unity 中通过 `BehaviorDefinitionId` 启动样例行为，确认 runtime 创建。
- [x] 10.6 手动验证：样例行为发出 Move request 后，仍走现有 declaration、resolver、movement reducer、Plan Arbitration、Commit 和 Result Lifecycle。
- [x] 10.7 手动验证：投递不同 `BehaviorResult`，确认 `BranchOnLastResult` 按配置跳转。
- [x] 10.8 手动验证：确认 `Pipeline` 目录不出现 generated definition catalog。

## 11. Final Validation

- [x] 11.1 运行 `openspec validate add-behavior-program-static-config-tables --strict --no-interactive`。
- [x] 11.2 运行行为静态配置生成工具层测试。
- [x] 11.3 通过 Unity MCP 运行相关 EditMode 测试。
- [x] 11.4 确认所有任务真实完成后，再把 checklist 改成 `- [x]`。

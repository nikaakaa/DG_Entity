## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认本 change 只扩展 Behavior Program Runtime 的 GA result branch，不新增独立行为入口或后果求解层。
- [x] 0.3 确认本 change 不实现 AI 行为树、selector、decorator、blackboard、WaitAny / WaitAll 或完整行为编辑器。
- [x] 0.4 确认 resolver、claim、consequence resolve、commit 不承载 GA 下一步逻辑。

## 1. 数据模型

- [x] 1.1 定义 `BehaviorLastResult` 或等价 runtime last result 数据。
- [x] 1.2 为 result branch 定义数字化 `ReasonId` 字段，避免运行时依赖 `FixedString` 匹配。
- [x] 1.3 定义 `BehaviorResultTransition` 或等价 jump table buffer。
- [x] 1.4 定义 `BranchOnLastResult` step 语义。
- [x] 1.5 定义 `Jump` step 语义。
- [x] 1.6 明确旧 `ResultAdvanceMode` 与新 result branch 的兼容关系。

## 2. Result Resume

- [x] 2.1 修改 `BehaviorResultResolveSystem`，匹配 result 后记录 last result。
- [x] 2.2 修改 `BehaviorResultResolveSystem`，非 `Succeeded` result 不再固定让 runtime `Failed`。
- [x] 2.3 保持 ReadyTick / consumed / closed 语义不变。
- [x] 2.4 确认 terminal runtime 仍忽略 stale result。
- [x] 2.5 确认不匹配 request id 的 result 不污染 `BehaviorLastResult`。

## 3. Program Runtime 控制流

- [x] 3.1 在 `BehaviorProgramRuntimeAdvanceSystem` 中执行 `BranchOnLastResult`。
- [x] 3.2 按 `FromStepIndex + ResultKind + ReasonId` 匹配 transition。
- [x] 3.3 支持 `ReasonId = 0` 表示 any reason。
- [x] 3.4 未匹配 transition 时走 default next 或明确失败策略。
- [x] 3.5 执行 `Jump` 时只更新当前 stack frame 的 `StepIndex`。
- [x] 3.6 校验 `NextStepIndex` 不能越过当前 definition step 范围。
- [x] 3.7 `BranchOnLastResult` / `Jump` 受 runtime 级 step budget 约束。
- [x] 3.8 `BranchOnLastResult` / `Jump` 受 world 级 step budget 约束。

## 4. 边界约束

- [x] 4.1 控制流系统不写 `GridPosition`。
- [x] 4.2 控制流系统不写 `TreeChild`。
- [x] 4.3 控制流系统不写 `GraphEdge`。
- [x] 4.4 控制流系统不写 `BodyMember`。
- [x] 4.5 控制流系统不写 `PendingDestroy` / `DestroyRequest`。
- [x] 4.6 控制流系统不写权威 GameplayTag。
- [x] 4.7 控制流系统不创建 transient event。

## 5. EditMode 测试

- [x] 5.1 测试 `BehaviorResultResolveSystem` 记录 matching `BehaviorLastResult`。
- [x] 5.2 测试非 `Succeeded` result 可回到 Program Runtime 而不是固定 runtime `Failed`。
- [x] 5.3 测试 `Succeeded` result 按 transition 跳到配置 step。
- [x] 5.4 测试 `Blocked` result 按 transition 跳到 fallback step。
- [x] 5.5 测试 `Rejected` result 按 transition 跳到失败或 recovery step。
- [x] 5.6 测试未匹配 transition 使用 default branch。
- [x] 5.7 测试缺失 `BehaviorLastResult` 的 branch 使用 default 或失败策略。
- [x] 5.8 测试越界 `NextStepIndex` 让 runtime 进入 Failed。
- [x] 5.9 测试 branch / jump 循环被 runtime budget 截断。
- [x] 5.10 测试 branch / jump 循环被 world budget 截断。
- [x] 5.11 测试旧 result 不污染新的 request wait。
- [x] 5.12 测试控制流不写权威世界事实。

## 6. 文档

- [x] 6.1 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`。
- [x] 6.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`。
- [x] 6.3 必要时更新 `docs/Goal/layered-implementation-roadmap.md`。
- [x] 6.4 递归检查 Path 双向依赖。

## 7. 验证

- [x] 7.1 运行相关 Unity EditMode 测试。
- [x] 7.2 运行全量 Unity EditMode 测试。
- [x] 7.3 运行 Path dependency checker。
- [x] 7.4 运行 `openspec validate add-behavior-program-result-branching --strict --no-interactive`。
- [x] 7.5 手动验证：配置一个 Move result branch，确认 `Succeeded -> Finish`、`Blocked -> Push step`、`Rejected / Failed -> Fail`，且 resolver / claim / consequence resolve / commit 不承载 GA 下一步逻辑。

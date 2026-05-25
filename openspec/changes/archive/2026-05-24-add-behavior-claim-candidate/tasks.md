## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认当前代码已包含 BehaviorRequest、resolver 输出和 request-result lifecycle。
- [x] 0.3 确认本 change 只做 claim candidate，不做最终 arbitration。
- [x] 0.4 确认 candidate 是资源锁候选，不是最终结果。

## 1. 数据模型

- [x] 1.1 定义 claim candidate resource kind。
- [x] 1.2 定义 request 上承载 claim candidate 的组件或 buffer。
- [x] 1.3 定义 candidate 的 request 回链字段。
- [x] 1.4 定义 candidate 的 priority / tick / stable tie-break 字段。
- [x] 1.5 定义 candidate 的 resource entity / cell 表达。

## 2. 生成系统

- [x] 2.1 在 BehaviorVm tick 下处理已有 `BehaviorResolveResult(Succeeded)` 的 request。
- [x] 2.2 只处理尚未生成 claim candidate 且尚未 terminal 的 request。
- [x] 2.3 将 resolved body 映射为 `ActionSlot` / `MotionSlot` candidate。
- [x] 2.4 将 resolved member 按后续 motion 需要映射为 `GridCell` / `RotationSlot` candidate。
- [x] 2.5 将 resolved edge 映射为 `TagWrite` 或结构相关 candidate。
- [x] 2.6 无法映射时只标记 `BehaviorRequestTerminal(ClaimFailed)`。

## 3. 边界约束

- [x] 3.1 candidate 系统不选择 winner。
- [x] 3.2 candidate 系统不做 motion resolve。
- [x] 3.3 candidate 系统不写 GridPosition / TreeChild / GraphEdge / BodyMember。
- [x] 3.4 candidate 系统不创建 BehaviorResult。
- [x] 3.5 candidate 系统不恢复 runtime。

## 4. EditMode 测试

- [x] 4.1 测试 resolved body 会生成对应 claim candidate。
- [x] 4.2 测试 resolved member 会生成对应 claim candidate。
- [x] 4.3 测试 resolved edge 会生成对应 claim candidate。
- [x] 4.4 测试 candidate 可稳定排序。
- [x] 4.5 测试无法映射时 request 进入 `ClaimFailed` terminal。
- [x] 4.6 测试 candidate 不等于最终 arbitration 结果。
- [x] 4.7 测试 candidate 不写权威事实。

## 5. 文档

- [x] 5.1 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md` 的 claim candidate 说明。
- [x] 5.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 的实际链路。
- [x] 5.3 递归检查 Path 双向依赖。

## 6. 验证

- [x] 6.1 相关 Unity EditMode 测试由用户在 Unity 中手动运行并确认通过：`BehaviorClaimCandidateTests`。
- [x] 6.2 全量 Unity EditMode 自动测试未由 Codex 跑完：当前项目已被 Unity 实例打开，batchmode 无法同时打开同一项目；用户已在 Unity 中手动验证通过。
- [x] 6.3 运行 Path dependency checker。
- [x] 6.4 运行 `openspec validate add-behavior-claim-candidate --strict --no-interactive`。
- [x] 6.5 手动验证：用户已在 Unity 中验证 claim candidate 只表达资源锁意图，不直接改变世界事实。

## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认 claim candidate change 已实现或同批明确依赖顺序。
- [x] 0.3 确认本 change 只做 v0 claim arbitration，不做 motion resolve。
- [x] 0.4 确认冲突只针对共享资源，不针对父子关系或 request 类型。

## 1. 数据模型

- [x] 1.1 定义 accepted intent 输出组件或 buffer。
- [x] 1.2 定义 rejected request 输出或 terminal 标记流程。
- [x] 1.3 定义 arbitration failure reason。
- [x] 1.4 定义 resource key 比较字段。
- [x] 1.5 定义 arbitration 排序字段。

## 2. 仲裁规则

- [x] 2.1 读取同 tick、未 terminal、已有 claim candidate 的 request。
- [x] 2.2 按 resource key 聚合 exclusive claim。
- [x] 2.3 对同一 resource key 按 priority 排序。
- [x] 2.4 priority 相同时按 StableEntityId 排序。
- [x] 2.5 StableEntityId 相同时按 RequestId / sequence 排序。
- [x] 2.6 对 winner 写 accepted intent。
- [x] 2.7 对 loser 标记 `BehaviorRequestTerminal(ArbitrationFailed)`。

## 3. 生命周期连接

- [x] 3.1 确认 rejected request 由 request-result lifecycle 生成 `BehaviorResult`。
- [x] 3.2 确认 accepted intent 不直接写权威世界事实。
- [x] 3.3 确认 arbitration 不直接恢复 runtime。
- [x] 3.4 确认 arbitration 不创建 transient event。

## 4. EditMode 测试

- [x] 4.1 测试非冲突 claim 可并行通过。
- [x] 4.2 测试冲突 ActionSlot 稳定选出 winner。
- [x] 4.3 测试冲突 MotionSlot 稳定选出 winner。
- [x] 4.4 测试 priority tie-break。
- [x] 4.5 测试 StableEntityId tie-break。
- [x] 4.6 测试 RequestId / sequence fallback tie-break。
- [x] 4.7 测试 loser 进入 request-result lifecycle。
- [x] 4.8 测试 arbitration 不写权威事实。

## 5. 文档

- [x] 5.1 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`。
- [x] 5.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`。
- [x] 5.3 递归检查 Path 双向依赖。

## 6. 验证

- [x] 6.1 运行相关 Unity EditMode 测试：Behavior 相关 80 个测试通过。
- [x] 6.2 运行全量 Unity EditMode 测试：204 个测试通过。
- [x] 6.3 运行 Path dependency checker。
- [x] 6.4 运行 `openspec validate add-behavior-claim-arbitration-v0 --strict --no-interactive`。
- [x] 6.5 已在 Path 文档写明手动验证步骤：同 tick 提交两个冲突 request，确认 winner 稳定、loser 进入后续 result 生命周期。

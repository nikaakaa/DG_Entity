## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认本 change 只定义 tag policy，不实现完整 gameplay tag / effect 系统。
- [x] 0.3 确认 tag policy 是规则描述，不是权威事实写入。
- [x] 0.4 确认已有 `BehaviorControlRequest(Interrupt)` 只作为最小 runtime 状态入口复用。

## 1. 数据模型

- [x] 1.1 定义 `GrantedTags`。
- [x] 1.2 定义 `BlockedByTags`。
- [x] 1.3 定义 `InterruptByTags`。
- [x] 1.4 定义 `RemovedTags`。
- [x] 1.5 定义 policy 容器。
- [x] 1.6 定义 policy 来源字段：definition 默认值或 request 覆盖值。

## 2. 读取与约束

- [x] 2.1 让 request / lifecycle 可读取 tag policy。
- [x] 2.2 让 blocked tag 能阻止 request 推进并标记 terminal。
- [x] 2.3 让 interrupt tag 能生成或驱动 `BehaviorControlRequest(Interrupt)`。
- [x] 2.4 让 removed tag 只表达结束策略，不直接移除权威 tag。
- [x] 2.5 确认 granted tag 只表达策略，不直接写世界事实。

## 3. 边界约束

- [x] 3.1 policy 系统不写 GameplayTag 权威事实。
- [x] 3.2 policy 系统不写 GridPosition / TreeChild / GraphEdge / BodyMember。
- [x] 3.3 policy 系统不创建 BehaviorResult。
- [x] 3.4 policy 系统不绕过 request-result lifecycle。

## 4. EditMode 测试

- [x] 4.1 测试 blocked tag 阻止行为推进。
- [x] 4.2 测试 blocked request 进入 request-result lifecycle。
- [x] 4.3 测试 interrupt tag 可打断 runtime。
- [x] 4.4 测试 removed tag 只作为结束策略被记录。
- [x] 4.5 测试 granted tag 不直接写权威事实。
- [x] 4.6 测试 policy 不写权威世界事实。

## 5. 文档

- [x] 5.1 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`。
- [x] 5.2 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`。
- [x] 5.3 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`。
- [x] 5.4 递归检查 Path 双向依赖。

## 6. 验证

- [x] 6.1 运行相关 Unity EditMode 测试。
- [x] 6.2 运行全量 Unity EditMode 测试。
- [x] 6.3 运行 Path dependency checker。
- [x] 6.4 运行 `openspec validate add-behavior-tag-gate-interrupt-policy --strict --no-interactive`。
- [x] 6.5 手动验证：构造带 blocked / interrupt / removed tag policy 的 request，确认策略只影响生命周期判断，不直接改权威事实。

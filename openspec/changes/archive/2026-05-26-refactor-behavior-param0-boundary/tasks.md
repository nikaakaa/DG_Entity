## 1. Scope 确认
- [x] 1.1 确认本 change 只移除 `BehaviorRequestDeclaration.Param0`，不删除 `BehaviorRequest.Payload` 或 `BehaviorStep.Payload`。
- [x] 1.2 确认本 change 不实现 typed params / config params / 配置表解释器。
- [x] 1.3 确认 Move / Push 方向继续来自显式 typed input，不回退读取 `Payload`。

## 2. OpenSpec
- [x] 2.1 新建 `refactor-behavior-param0-boundary` change。
- [x] 2.2 修改 `behavior-service-modular-contracts` 规格，声明 request declaration 不暴露 legacy integer Param0。
- [x] 2.3 运行 `openspec validate refactor-behavior-param0-boundary --strict --no-interactive`。

## 3. 代码
- [x] 3.1 从 `BehaviorRequestDeclaration` 移除 `Param0` 字段。
- [x] 3.2 移除 Move declaration 的 `Payload -> Param0` 转发。
- [x] 3.3 移除 Push declaration 的 `Payload -> Param0` 转发。
- [x] 3.4 保留 `BehaviorRequest.Payload` 和 `BehaviorStep.Payload`，不新增替代 params 系统。

## 4. EditMode 测试
- [x] 4.1 更新 test-only declaration system，去掉 `Param0` 写入。
- [x] 4.2 保留或补强 `Payload` 不影响 claim priority 的测试。
- [x] 4.3 保留或补强缺少 `BehaviorGridDisplacementInput` 时 `Payload` 不提供方向的测试。
- [x] 4.4 运行 `BehaviorClaimCandidateTests`。
- [x] 4.5 运行 `BehaviorClaimArbitrationTests`。
- [x] 4.6 运行 `BehaviorConsequencePlanTests`。
- [x] 4.7 运行 `BehaviorMovePushTests`。
- [x] 4.8 运行 `BehaviorServiceModularContractTests`。

## 5. 文档
- [x] 5.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`。
- [x] 5.2 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`。
- [x] 5.3 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`。
- [x] 5.4 递归检查相关 Path 双向依赖并运行 Path link checker。

## 6. 手动验证
- [x] 6.1 在 MovePushDebug 中验证 Empty Move 仍通过 `MoveDirection -> BehaviorGridDisplacementInput -> plan -> commit` 移动一格。
- [x] 6.2 在 MovePushDebug 中验证 Push Box 仍创建 ready-tick `PushRequest`，且 downstream request 继续用 `BehaviorPushRequestInput.Direction`。
- [x] 6.3 在 Entity Debugger 中确认 Move / Push request 的 declaration 不再携带 `Param0`。

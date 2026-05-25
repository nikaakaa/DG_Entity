# Change: 增加 Behavior Request / Result 生命周期层

## Why

当前行为运行时已经有 `BehaviorRequest` 和 `BehaviorResult`，但缺少统一的 request-result 生命周期层来定义它们什么时候被消费、什么时候终止、什么时候清理，以及本 tick 新产生的 request 是否允许立刻闭环回 VM。

如果没有这一层，resolver、claim、arbitration、commit 很容易各自创建或消费结果，导致 result 语义分裂。

## What Changes

- 新增 `behavior-request-lifecycle` 能力，统一定义 request 和 result 的终止、消费、清理边界。
- 明确 `BehaviorRequest` 是跨层 envelope，`BehaviorResult` 是回给 runtime 的结束态回链。
- 明确 request-result 生命周期层负责把终止状态转成最终 `BehaviorResult`。
- 明确同 tick 新产生的 request 只进入本 tick 的后续阶段，不默认立刻再次唤醒同一 runtime 的下一轮 VM 推进。
- 明确 cleanup 只负责移除已消费的 request / result，不写权威事实。
- 本 change 不实现 resolver、claim、arbitration、motion、commit。

## Impact

- Affected specs: `behavior-program-runtime`, `behavior-runtime-kernel`
- Related specs: `behavior-propagation-resolver`, `relation-protocol`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/BehaviorRuntimeComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`
  - 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`

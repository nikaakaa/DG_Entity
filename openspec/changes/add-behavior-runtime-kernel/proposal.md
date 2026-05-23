# Change: 新增最小 Behavior Runtime Kernel

## Why

当前 Relation Protocol 正在收口 Tree / Graph / Body 的对外入口，但行为层还没有自己的最小运行时状态和 Result 回链边界。上一版 kernel proposal 跨度偏大，把 tick wait、same-tick continuation、strategy 注册和测试请求生成都放进第一刀，容易提前长成完整 VM。

需要先做一个更窄的 v0：只证明行为运行时可以等待一个 RequestId，并在授权 BehaviorVm tick 中用匹配的 BehaviorResult 唤醒；其他行为层子层后续独立推进。

## What Changes

- 新增 `behavior-runtime-kernel` 能力，定义最小行为运行时状态。
- 新增最小 runtime 组件：owner、state、当前等待 RequestId。
- 新增最小 Result 组件：RequestId、result kind、reason。
- Kernel v0 只处理 `WaitingForRequest` 与匹配 Result 的恢复。
- Kernel v0 只在 `TickPipelineEvent.Flags` 包含 `BehaviorVm` 时处理等待恢复。
- Kernel v0 忽略不匹配 Result 和终态 runtime 的旧 Result。
- 不实现 RequestId 分配、行为请求生成、tick wait、same-tick continuation、strategy 注册、resolver、rigid motion、push、仲裁、Motion Resolve、Commit 或完整 VM。

## Impact

- Affected specs: `behavior-runtime-kernel`
- Related specs: `event-infrastructure`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Service/Behavior`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Service/Behavior`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - 按需要新增或更新 Behavior Runtime Kernel Path 文档
  - 递归检查 Tick / Event / Behavior 相关 Path 双向依赖

# Change: 增加 Behavior Tag Gate / Interrupt Policy

## Why

当前 Program Runtime 已有 `BehaviorControlRequest(Interrupt)` 的最小状态切换，但还没有统一的 tag policy 语义。后续行为链需要明确：

1. 行为启动或执行期间会授予哪些 tag。
2. 哪些 tag 会阻止 request 或 runtime 推进。
3. 哪些 tag 可以打断 runtime。
4. 行为结束时哪些策略 tag 需要移除。

这些规则如果散落在 resolver、claim、arbitration 或 runtime 中，会很快形成分裂路径。本 change 只定义可被后续层读取的 policy 边界，不实现完整 gameplay tag / effect 系统。

## What Changes

- 新增 `behavior-tag-policy` 能力。
- 定义 `GrantedTags`、`BlockedByTags`、`InterruptByTags`、`RemovedTags` 四类语义。
- 允许 behavior definition 或 request 携带 tag policy。
- 让 lifecycle / arbitration / runtime 后续可读取同一份 policy。
- policy 是规则描述，不是权威事实写入。
- 本 change 不实现完整 gameplay tag 系统、effect 系统、commit 写入或完整 interrupt 状态机。

## Impact

- Affected specs: `behavior-tag-policy`
- Related specs: `behavior-request-lifecycle`, `behavior-program-runtime`, `behavior-runtime-kernel`, `behavior-claim-arbitration`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`
  - 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`
  - 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`

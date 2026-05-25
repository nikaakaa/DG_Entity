# Change: 增加 Behavior Claim Arbitration v0

## Why

claim candidate 只表达“谁想占用什么资源”，不能决定冲突结果。当前行为链已经具备 request-result lifecycle，因此 arbitration 的失败结果应通过 `BehaviorRequestTerminal(ArbitrationFailed)` 进入统一生命周期，而不是直接创建 `BehaviorResult` 或恢复 runtime。

本 change 在 claim candidate 之后增加最小确定性仲裁层，解决同 tick 同资源的互斥选择。

## What Changes

- 新增 `behavior-claim-arbitration` 能力。
- 消费 claim candidate，输出 accepted intent / rejected request。
- v0 只处理 exclusive 资源冲突。
- v0 排序规则：priority 高者优先；相同按 StableEntityId；再相同按 RequestId / sequence。
- rejected request 只标记 terminal，最终 result 由 request-result lifecycle 生成。
- 本 change 不实现 motion resolve、commit、tag gate、interrupt、merge、queue、additive 规则。

## Impact

- Affected specs: `behavior-claim-arbitration`
- Related specs: `behavior-claim-candidate`, `behavior-request-lifecycle`, `behavior-program-runtime`, `behavior-runtime-kernel`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`
  - 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`

# Change: 收紧 Behavior Program Result 契约

## Why

当前 GA result branch 已经能让 runtime 按 `BehaviorLastResult` 和 transition 分支，但几个数据契约仍然容易误配：`ResultAdvanceMode` 复用了 step op enum，`ReasonId = 0` 同时像 `None` 和 wildcard，且 definition 缺少集中配置校验。

本 change 只收紧 Behavior Program Runtime 的 result 回链与分支契约，不新增行为入口、不新增 ResultSlot、不改变 resolver / claim / commit 的职责。

## What Changes

- 明确 `BehaviorLastResult` 是 `BehaviorRuntimeEntity` 上的 runtime-local latest request answer register。
- 保留单 runtime 单 active request 语义；下一次 matching result 覆盖旧 `BehaviorLastResult`，`BranchOnLastResult` 读取但不清除。
- 将 result 消费后的恢复策略从 step op 中拆出，改为 `ResultContinuationDelayTicks`。
- 将 any reason 从 `ReasonId = 0` 改为显式 `ReasonMatchMode = Exact / Any`。
- 新增 BehaviorDefinition 配置校验，提前报告越界 jump / branch target、重复 transition 和非法 continuation 等配置错误。
- 不实现 ResultSlot、WaitAny / WaitAll、多 request pending、组合条件或新的行为栈 / 子行为语义。

## Impact

- Affected specs: `behavior-program-runtime`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Runtime/Program/Components/BehaviorProgramComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Runtime/Wait/Components/BehaviorWaitComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Runtime/Program/Systems/BehaviorProgramRuntimeAdvanceSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/Result/Systems/BehaviorResultResolveSystem.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorProgramRuntimeFoundationTests.cs`
- Documentation:
  - `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Goal/layered-implementation-roadmap.md`

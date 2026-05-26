# Change: 清理 Behavior 管线废弃残留

## Why
当前 Behavior 管线主链路已经收敛到 Request / Resolver / Claim / Consequence / Plan / Commit / Result Lifecycle，但代码、测试和文档里仍保留了一批已经被判定为 legacy 或误导性的残留：`Payload` 字段、旧 Movement Aggregator 术语、以及部分会触发或掩盖排序意图的冗余 `UpdateBefore` / `UpdateAfter` 声明。

这些残留不会立刻让 Move / Push 主链路失败，但会让后续 GE、typed params、Trace 和更多规则接入时重新走回“把参数塞进请求整数”“把 reducer 误认为 GE Aggregator”“靠错误排序声明表达阶段边界”的混乱路径。

## What Changes
- **BREAKING** 从 `BehaviorRequest` 请求信封中移除 `Payload`，并移除 Runtime step 向 request 复制 legacy payload 的路径。
- 更新测试 helper、Runtime foundation 测试、Claim / Consequence / Commit / MovePush / TagPolicy / Resolver / Lifecycle 测试，不再构造或断言 request payload。
- 将“legacy payload 不提供方向 / priority”的测试与文档改为“request envelope 不再存在 payload，方向和行为参数必须使用 typed input components”。
- 清理 active 代码、测试、Path、Goal、current OpenSpec specs 中旧 `Movement Aggregator` / `BehaviorMovementAggregate*` / `behavior-movement-aggregator` 残留；历史 archive 中的旧提案记录保留。
- 清理 Behavior 管线系统排序声明中无效或冗余的 lifecycle/runtime ordering，确保 Unity 不再报告相关 invalid `UpdateBefore` / `UpdateAfter` warning，并用真实 `TickServiceSystemGroup` 或等价 harness 覆盖主顺序。
- 更新 Behavior Path 文档和双向依赖，明确本 change 不实现 Trace、GE、Attribute / Tag Aggregator、MovementPermission、PushWeight、AtomicPushChain 或 PushBackfill。

## Impact
- Affected specs:
  - `behavior-service-modular-contracts`
  - `behavior-consequence-plan`
  - `behavior-request-lifecycle`
  - `behavior-movement-reducer`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Core/Components/BehaviorRequestComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/Components/BehaviorProgramComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/Systems/BehaviorProgramRuntimeAdvanceSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Systems/BehaviorServiceSystemGroups.cs`
  - request creation sites under `Service/Behavior/Modules` and `Presentation/Debug`
  - affected EditMode tests under `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Affected docs:
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
  - `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`
  - `docs/Path/Service/Behavior/behavior-commit-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`
  - related `docs/Goal/Service/Behavior` documents containing active legacy payload or obsolete aggregator wording

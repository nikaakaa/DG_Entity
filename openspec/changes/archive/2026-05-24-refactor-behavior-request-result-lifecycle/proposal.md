# Change: 重构 Behavior Request / Result 生命周期

## Why

当前 `BehaviorRequest` / `BehaviorResult` 生命周期层已经存在，但真实 ECS 系统顺序、stale result 清理、重复结果冲突处理和可观测状态边界还不够严格。测试里存在手动拼接系统调用顺序的情况，容易让实现看起来满足“同 tick 不递归恢复”，但没有验证真实 `TickServiceSystemGroup` 调度。

如果不先重构这条生命周期链，后续 claim、arbitration、commit 都会继续把失败终态、result 消费和 cleanup 语义叠在不稳定的基础上。

## What Changes

- 重排 Behavior VM 服务阶段内的系统顺序，让 request 创建、resolver、lifecycle emit、result resolve 的 tick 边界与真实系统组一致。
- 明确本 tick 新建 request 可以在本 tick 后续 resolver / lifecycle 阶段被处理，但本 tick 产生的 result 不能在同 tick 再次恢复同一 runtime。
- 为 stale / orphan / terminal-runtime result 建立明确关闭语义，避免 result 和 terminal request 永久泄漏。
- 收紧重复 result 处理：幂等结果允许复用，冲突结果必须显式标记，不能静默吞掉 terminal outcome。
- 移除或重定义当前不可观察的 `BehaviorRequestProcessed` 状态，避免“加完立刻销毁”的伪生命周期阶段。
- 保留 resolver 具体失败细节，让最终 `BehaviorResult` 能区分 `MissingTarget`、`MissingScopeBody`、`NoCandidate` 等失败来源。
- 重整 Behavior 组件文件归属：Request / Result / Lifecycle 组件不得继续混在 Runtime 组件文件中，也不得放入 Resolver 私有目录。
- 增加真实系统组顺序的 EditMode 测试，并更新相关 Path 文档和手动端到端验证步骤。

## Impact

- Affected specs:
  - `behavior-program-runtime`
  - `behavior-runtime-kernel`
  - `behavior-request-lifecycle`
- Related active changes:
  - `add-behavior-claim-candidate`
  - `add-behavior-claim-arbitration-v0`
  - `add-behavior-tag-gate-interrupt-policy`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Runtime/BehaviorRuntimeComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/BehaviorRequestComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/BehaviorResultComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/BehaviorRequestLifecycleComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/BehaviorProgramRuntimeSystems.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/BehaviorResultResolveSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/BehaviorRequestLifecycleSystems.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Resolver/Systems/BehaviorPropagationResolverSystem.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Infrastructure/Event/transient-event-path.md` 如 result lifecycle 与 transient event 边界说明受影响则同步更新

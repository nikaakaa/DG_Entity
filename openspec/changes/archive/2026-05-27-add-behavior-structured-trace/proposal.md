# Change: Add Behavior Structured Trace

## Why
当前 Behavior 主链路已经收敛到 Request / Resolver / Claim / Consequence / Plan / Commit / Result Lifecycle，但失败原因、push 派生、plan source、winner / loser 和 commit 校验细节仍分散在 terminal detail、plan source buffer、临时测试断言和 debug inspection 中。

这会让调试时感觉像“事件中心缺失”，但直接新增 EventBus 会制造新的分裂链路。需要先增加一个只读诊断用途的结构化 Trace，把解释信息从执行路径里分离出来。

## What Changes
- 新增 `behavior-structured-trace` capability，定义 Behavior Trace 只能记录诊断信息，不能驱动玩法、表现、仲裁、提交或 runtime 恢复。
- 新增 Behavior Trace 数据契约，用 request-owned trace buffer 记录 tick、stage、kind、request、related request、plan、entity、cell、reason 等结构化字段。
- 在 Resolver、Claim、Movement Reducer、MovePush downstream request、Plan Build、Plan Arbitration、Commit、Request Result Lifecycle 的关键节点追加 trace 记录。
- Runtime World Editor / Debug inspection 后续只读展示 trace，不通过 trace 推导权威状态。
- 明确本 change 不新增 EventBus、Channel、transient behavior result、私有 ResultLifecycle、私有 Commit、Presentation cue bridge 或新的 behavior request 入口。

## Impact
- Affected specs:
  - `behavior-structured-trace`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Claim/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Commit/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorStructuredTraceTests.cs`
- Affected docs:
  - `docs/Path/Service/Behavior/behavior-structured-trace-path.md`
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
  - `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`
  - `docs/Path/Service/Behavior/behavior-commit-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`
  - `docs/Path/Infrastructure/Event/transient-event-path.md`
  - `docs/Path/Presentation/runtime-world-editor-path.md`

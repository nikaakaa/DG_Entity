# Change: 增加 Behavior Program 结果分支控制流

## Why

当前 `Behavior Program Runtime` 可以线性推进 step、等待 request result，并按 continuation policy 恢复运行；但它不能根据 `BehaviorResult.Kind` / 原因跳转到不同 step。这样 `Blocked -> Push`、`Rejected -> fallback`、`Failed -> recovery` 只能被迫写进 request、resolver、后果求解或 commit，容易形成分裂路径。

本 change 让 GA-like 行为程序在 runtime 内用纯数据配置表达最小控制流，同时保持 resolver / claim / consequence resolve / commit 只处理各自职责。

## What Changes

- 在 `behavior-program-runtime` 中增加 result branch 控制流能力。
- 定义 runtime 保存最近一次匹配 result 的 `LastResult` 或等价数据。
- 定义 `BranchOnLastResult` / `Jump` 这类最小 step 控制语义。
- 定义按 `ResultKind` 和数字化 `ReasonId` 匹配的 transition / jump table。
- 调整 result resume 语义：`BehaviorResultResolveSystem` 只把 result 交还 runtime，不再把所有非 `Succeeded` 固定变成 runtime `Failed`。
- 保持控制流在 Behavior Program Runtime 内，不新增独立层，不让 resolver / claim / consequence resolve / commit 承载 GA 下一步逻辑。
- 本 change 不实现通用 AI、行为树、selector、decorator、blackboard、局部变量、并行子行为、WaitAny / WaitAll 或完整行为编辑器。

## Impact

- Affected specs: `behavior-program-runtime`
- Related specs: `behavior-runtime-kernel`, `behavior-request-lifecycle`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Runtime/Program`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Runtime/Program`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/Result/Systems/BehaviorResultResolveSystem.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`
  - 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - 必要时更新 `docs/Goal/layered-implementation-roadmap.md`

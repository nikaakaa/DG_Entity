# Change: 显式化 Behavior Service 内部边界

## Why

上一轮已经把 Behavior Service 主阶段收敛到 Runtime / Request、Resolver、Claim Arbitration、Consequence Resolve、Plan Arbitration、Commit 和 Result Lifecycle，但源码里仍有三个会继续制造误读的点：`GridCell` claim 名字像目标格冲突，grid displacement 仍能从 `BehaviorRequest.Payload` 读取方向，部分内部 system group 名字看起来像独立主层。

这些点不一定已经造成事实写入分裂，但会让后续 push、params 和资源锁模型继续沿旧歧义扩展。需要用一次小范围重构把它们改成显式契约。

## What Changes

- 将 `BehaviorClaimResourceKind.GridCell` 重命名为表达当前格语义的资源锁，例如 `CurrentGridCell`。
- 移除 `BehaviorRigidBodyGridDisplacementResolveSystem` 从 legacy `BehaviorRequest.Payload` 推导方向的兼容路径；grid displacement v0 只接受显式 `BehaviorGridDisplacementInput`。
- 将 RequestDeclaration、TagPolicy、ClaimMapping 等内部 system group 命名收敛为 `BehaviorRuntimeRequest*`、`BehaviorRequestGate*`、`BehaviorClaimCandidate*` 一类不会被误解成主层的名字。
- 更新相关 EditMode 测试，证明 claim 当前格语义、显式方向输入、stage group 命名和边界没有产生新的事实写入路径。
- 更新相关 Goal / Path 文档和双向依赖说明。

## Impact

- Affected specs:
  - `behavior-service-modular-contracts`
  - `behavior-claim-candidate`
  - `behavior-consequence-plan`
- Depends on:
  - `refactor-behavior-service-stage-boundaries` 已完成并通过验证。
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Systems/BehaviorServiceSystemGroups.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Resolver/Systems/Groups/BehaviorResolverDeclarationSystemGroup.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Arbitration/Components/BehaviorClaimCandidateComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Arbitration/Systems/BehaviorClaimCandidateSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Arbitration/Systems/BehaviorClaimArbitrationSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Systems/BehaviorRigidBodyGridDisplacementResolveSystem.cs`
  - related EditMode tests under `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Affected docs:
  - `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`
  - `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`

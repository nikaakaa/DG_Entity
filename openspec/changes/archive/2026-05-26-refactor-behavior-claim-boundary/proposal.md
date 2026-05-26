# Change: 瘦身 Behavior Claim 边界

## Why
当前 Behavior Claim 层从 resolver 输出自动推断 `ActionSlot`、`MotionSlot`、`CurrentGridCell`、`RotationSlot` 等资源候选，导致 Claim 在请求语义尚未明确前就提前裁掉运动来源。这个结构把真正的运动后果、目标格冲突、推挤合成等困难推迟到后面，同时又让后面的 Consequence / Plan / Commit 依赖 `BehaviorAcceptedClaimIntent` 这个前置许可。

在继续新增 Body Motion Input 或 GE / Modifier 之前，需要先瘦身行为层：Claim 只表达显式资源占用，Consequence / Plan 负责后果求解，Commit 只消费已仲裁的 plan，不再把 accepted claim 当作事实前置。

## What Changes
- Claim Candidate 从“resolver 输出自动映射资源”改为“request declaration / 业务语义显式声明需要的 claim resources”。
- `MotionSlot`、`CurrentGridCell` 不再被 Move / Push 的默认 claim mapper 自动添加；目标格、写 `GridPosition`、MoveTarget 冲突继续由 `BehaviorPlanConflictKey` 表达。
- Consequence Resolve 不再以 `BehaviorAcceptedClaimIntent` 作为所有 plan 生成的硬前置；它消费通过 request gate / resolver / 显式 claim gate 后仍有效的 request。
- Commit 不再要求 `BehaviorAcceptedClaimIntent` 才能提交 accepted plan；Commit 只相信 Plan Arbitration 接受过的显式 `BehaviorConsequencePlan` 和 effect，并继续做 from-cell / target 可用性校验。
- 收敛 `BehaviorRigidBodyGridDisplacementResolveSystem` 的概念边界：它是 Move / Push grid consequence rule，不是通用 Motion 聚合点。
- 暂停 `add-body-motion-input-v0` 的实现依赖，先完成本 change 后再决定是否需要 Body Motion Input。

## Impact
- Affected specs:
  - `behavior-claim-candidate`
  - `behavior-claim-arbitration`
  - `behavior-consequence-plan`
  - `behavior-commit`
  - `behavior-service-modular-contracts`
  - `behavior-move-push`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Arbitration/Components/BehaviorClaimCandidateComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Arbitration/Systems/BehaviorClaimCandidateSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Arbitration/Systems/BehaviorClaimArbitrationSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Systems/BehaviorRigidBodyGridDisplacementResolveSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Commit/Systems/BehaviorGridPositionCommitSystem.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorClaimCandidateTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorClaimArbitrationTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorConsequencePlanTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorCommitTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorMovePushTests.cs`
  - 相关 Path 文档


# Change: 收敛 Behavior Service 阶段边界

## Why

当前行为链路已经有 Runtime / Request、Resolver、Claim、Consequence Plan、Plan Arbitration、Commit 和 Result Lifecycle，但部分内部阶段被当成独立架构层理解，导致后续 push、tag、params 和命名重构容易把临时占位扩展成分裂路径。

需要在继续实现 push chain 前，把 `RequestDeclaration`、`ClaimMapping`、`TagPolicy` 和 Resolver declaration / count reset 的架构地位收敛清楚：它们可以作为内部 stage 或 adapter 存在，但不应成为新的主层或事实来源。

## What Changes

- 明确 Behavior Service 主链路只包含七个主阶段：Runtime / Request、Resolver、Claim Arbitration、Consequence Resolve、Plan Arbitration、Commit、Result Lifecycle。
- 将 `BehaviorRequestDeclarationSystemGroup` 收敛为 Runtime / Request module 内部的 request build / declaration stage。
- 将 Resolver declaration / count reset / strategy declaration 收敛为 Resolver module 内部校验 stage。
- 将 `BehaviorClaimMappingSystemGroup` 收敛为 Claim Arbitration module 内部的 candidate build stage。
- 将 `BehaviorTagPolicySystemGroup` 收敛为 Runtime / Request module 的 request gate / execution policy stage，不作为完整 GameplayTag / Effect 层。
- 明确 Claim 只处理执行资源锁；目标格、写入事实和 affected target 冲突必须通过 Consequence Plan 的 conflict key 进入 Plan Arbitration。
- 明确本 change 不重命名 `BehaviorVm`、不重命名 `BehaviorPropagationResolver`、不删除现有 system group、不实现 push / params / tag effect。

## Impact

- Affected specs:
  - `behavior-service-modular-contracts`
  - `behavior-claim-candidate`
  - `behavior-tag-policy`
- Depends on:
  - `add-behavior-consequence-plan-v0` 完成并归档后再实现本 change，避免与 conflict key / plan arbitration 实现互相覆盖。
- Affected docs:
  - `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`
  - `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
  - `docs/Path/Service/Behavior/behavior-commit-path.md`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Systems/BehaviorServiceSystemGroups.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Arbitration/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Policy/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Resolver/*`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorServiceModularContractTests.cs`
  - Claim / tag / resolver 相关 EditMode 测试

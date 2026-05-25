# Change: 增加 Behavior Consequence Plan v0

## Why

当前行为链路已经能发起 request、解析目标、生成 claim、完成 claim arbitration，并且 Commit v0 能安全提交显式 `GridPosition` 计划。但 `BehaviorAcceptedClaimIntent` 到可提交计划之间还没有通用 Plan 层，导致 move、push、rebound、rope、rotate 等后果求解只能后续各自绕路。

需要补齐一个 Service / Behavior 内的通用后果计划层，让具体行为规则只产出 plan / effect，不直接写权威事实，也不让 Runtime、Resolver、Claim 或 Commit 承载世界后果语义。

## What Changes

- 新增 `behavior-consequence-plan` capability，定义 `BehaviorConsequencePlan` / plan effect / plan arbitration / plan-to-commit 的通用边界。
- Plan 层只处理已通过 `BehaviorAcceptedClaimIntent` 的 request。
- 新增统一 Plan 聚合点：rule 只能向同一个 plan context 追加 effect、conflict key 和诊断，不允许各自建立 Move / Push / Rope / Rotate 独立 plan 管线。
- Plan resolve 系统只读 Domain facts 与派生视图，只写 plan、plan arbitration 结果或 `BehaviorRequestTerminal`。
- 第一版只实现 Grid displacement effect 作为验证 effect，支持一个 request 的多个 target displacement 原子提交语义。
- 第一版新增通用 conflict key，Plan Arbitration 只看 conflict key、priority、stable sort 和 request id，不看行为类型。
- 第一版用 rigid body grid displacement rule 验证 Plan 层：读取 `BehaviorResolvedBody` / `BehaviorResolvedMember`、`GridPosition` 和 `GridSpatialIndex`，产出 displacement effects。
- 第一版最小 Plan Arbitration 只处理 exclusive Grid displacement 冲突，按 priority、stable sort 和 request id 做确定性 winner / loser。
- Commit 改为消费已 accepted 的 displacement plan effect 写 `GridPosition`，仍只通过 request-result lifecycle 产出最终 `BehaviorResult`。
- 不实现 push、rebound、rope、rotate、damage、tag write、relation change、merge / queue / additive plan。

## Impact

- Affected specs: `behavior-consequence-plan`, `behavior-program-runtime`
- Affected docs:
  - `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`
  - `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Service/Behavior/behavior-commit-path.md`
  - `docs/Path/Domain/Grid/grid-spatial-index-path.md`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Commit/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Systems/BehaviorServiceSystemGroups.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorConsequencePlanTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorCommitTests.cs`

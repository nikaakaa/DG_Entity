# Change: 修正 Movement 聚合后的 source result 语义

## Why
当前 Movement Aggregator 会从多个 movement source 中选择一个代表 request 生成最终 `GridDisplacement` plan，并在 plan build 阶段提前把非代表 source request 标记为 `Succeeded`。此时 plan 还没有经过 Plan Arbitration 和 Commit，可能导致部分 source request 已经成功，但最终事实写入被拒绝或失败。

需要把聚合 source request 与最终 plan / commit 结果绑定，保证所有参与同一 movement aggregate 的 source request 都通过统一 request-result lifecycle 得到与最终 outcome 一致的结果。

## What Changes
- 新增 plan source 关联契约，用于记录一个 consequence plan 由哪些 source request 聚合而来。
- Movement plan build 不再在生成 plan 时提前将非代表 source request 标记为 `Succeeded`。
- Plan Arbitration rejected 或 Commit failed 时，关联 source request 必须获得一致的 terminal 语义。
- Commit succeeded 时，关联 source request 才能被标记为成功；最终 `BehaviorResult` 仍由 request-result lifecycle 创建。
- 保留 Pushable downstream request 语义：命中 pushable blocker 并创建 ready-tick PushRequest 时，source request 仍按 `Succeeded / PushRequestCreated` 终结，且不等待 downstream PushRequest 成败。

## Impact
- Affected specs:
  - `behavior-movement-aggregator`
  - `behavior-consequence-plan`
  - `behavior-commit`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Movement/Core/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Plan/Components/BehaviorPlanComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Plan/Systems/BehaviorPlanArbitrationSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Commit/Systems/BehaviorGridPositionCommitSystem.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorMovePushTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorConsequencePlanTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorCommitTests.cs`
- Affected docs:
  - `docs/Path/Service/Behavior/behavior-movement-aggregator-path.md`
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
  - `docs/Path/Service/Behavior/behavior-commit-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`

## Conflicts / Dependencies
- Builds on `add-movement-aggregator`.
- Does not change folder layout; planned folder layout work should be handled separately by `refactor-behavior-pipeline-modules`.
- Does not introduce a Motion layer, EventBus, independent result path, or Commit bypass.

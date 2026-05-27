# Change: Rename Movement Aggregator to Movement Contribution Reducer

## Why

当前 `Movement Aggregator` 命名容易和未来 GE / GAS 语义中的 Attribute / Modifier Aggregator 混淆，也让同 tick movement contribution 归约看起来像一个通用聚合框架。实际已实现内容只是 Service / Behavior / Movement 内部的 typed reducer：读取 movement contribution，按 body / tick 归约出 movement outcome，再交给 solve / plan / commit。

这次变更要先把概念边界和命名收干净，避免后续 GE、Attribute、Tag、ActiveEffect 接入时复用错误位置或继续扩散含糊命名。

## What Changes

- 将当前 Movement Aggregator 概念命名收敛为 `MovementContributionReducer` / “Movement Contribution Reducer”。
- 明确 reducer 属于 Consequence Resolve 内部的 Movement 业务子模块，不是 GE，不是通用 Aggregator，不是独立 Motion 层。
- 明确 GE 未来只通过批准的 GameplayEffectSpec / modifier / Attribute / Tag / typed plan / Commit 链路接入；本 change 不实现 GE。
- 保留 v0 行为语义：同向合成、反向 neutralized、垂直轴 unresolved、pushable blocker 交给 MovePush handler、CanMove 交给 plan / commit。
- 记录 v0 已接受债务：reducer 当前可以为 Neutralized / Unresolved source request 写 terminal；本 change 不拆出 `MovementOutcomeTerminalSystem`。
- 在 apply 阶段同步重命名代码、测试、Path / Goal 文档和 OpenSpec 当前事实，保持依赖链双向一致。

## Non-Goals

- 不实现 GE / Attribute / GameplayTag / ActiveGameplayEffect。
- 不引入通用 Aggregator 框架、Channel、EventBus、独立 Motion 层或新的 Commit 旁路。
- 不改变 movement 求解规则、plan arbitration、commit 语义或 ready-tick PushRequest 语义。
- 不在本 change 拆分 Neutralized / Unresolved terminal 写入系统。
- 不把所有 world state change 都归入 GE；权威事实仍由具体 Domain 系统或 Commit / 规则系统写入。

## Impact

- Affected specs:
  - `behavior-movement-reducer`（新增当前 movement reducer 边界 capability）
  - `behavior-consequence-plan`
  - `behavior-service-modular-contracts`
  - `behavior-move-push`
- Affected code in apply stage:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Systems/BehaviorMovementAggregatorSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/Components/BehaviorMovementComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Consequence/Systems/BehaviorMovePushMovementContributionSystem.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorMovePushTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorConsequencePlanTests.cs`
  - any compile references to `BehaviorMovementAggregatorSystem` / aggregate naming
- Affected docs in apply stage:
  - `docs/Path/Service/Behavior/behavior-movement-aggregator-path.md` should be renamed or replaced by movement reducer Path.
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`
  - related Goal docs under `docs/Goal/Service/Behavior`
- Related active changes:
  - Depends on the completed-but-not-archived movement work from `add-movement-aggregator`, `fix-movement-plan-source-results`, and `refactor-behavior-pipeline-modules`.
  - This change intentionally corrects naming after those changes rather than introducing a new runtime path.

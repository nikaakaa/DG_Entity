# Change: 重构 Behavior 为 Pipeline / Modules 目录

## Why
当前 Behavior 目录按管线阶段组织，MovePush / Movement 具体行为逻辑分散在 `Request/MovePush`、`Consequence/Movement/Core`、`Consequence/Movement/MovePush` 等位置。随着主管线逐渐稳定，后续主要工作会是新增 Movement、Damage、TagEffect、RelationChange 等行为族。继续按阶段散放具体行为会降低阅读局部性，也容易让具体行为修改主管线核心代码。

需要把稳定 Behavior Pipeline 和可扩展 Behavior Modules 分开：主管线保持统一执行顺序和权威边界，具体行为族在自己的模块目录中实现接入各个阶段的 adapter / producer / handler。

## What Changes
- 新增 `Service/Behavior/Pipeline` 目录承载稳定主管线契约和系统：Runtime、Request、Policy、Resolver、Claim、Consequence、Plan、Commit、Result、Presentation、Systems。
- 新增 `Service/Behavior/Modules` 目录承载具体行为族。
- 迁移 Movement 相关代码到 `Modules/Movement`：
  - `Core`：movement contribution / aggregate / outcome 契约与 aggregator。
  - `Grid`：grid body movement solve 与 plan build。
  - `MovePush`：Move / Push request declaration、contribution producer、pushable handler。
- 保持现有 system group 类型和运行顺序，除非后续实施任务明确做小步命名迁移。
- 不改变 `BehaviorRequest`、Plan Arbitration、Commit、request-result lifecycle、TickPipeline 或权威事实写入语义。

## Impact
- Affected specs:
  - `runtime-folder-layout`
  - `behavior-service-modular-contracts`
  - `behavior-movement-aggregator`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/**`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/**`
- Affected docs:
  - `docs/Goal/Service/Behavior/**`
  - `docs/Path/Service/Behavior/**`
  - `docs/Path/Infrastructure/Tick/simulation-tick-path.md`
  - related Path dependency links

## Conflicts / Dependencies
- Should run after `fix-movement-plan-source-results` or at least not obscure that semantic fix.
- Interacts with active `refactor-behavior-module-boundaries`; that change should be completed or reconciled before implementation.
- Does not implement new behavior features, new GE / Attribute / Tag systems, EventBus, Motion layer, or Commit bypass.

# Change: 添加 Movement Aggregator

## Why
当前 Move / Push 已能通过 Consequence Resolve 直接生成 `GridDisplacement` plan，但同 tick 多个 movement 来源会在 claim 或 plan arbitration 前后被当成互斥 winner / loser，无法表达同向合成、反向抵消、Rooted 阻止自愿移动、传送带 / 风场叠加等玩法语义。

需要在 Service / Behavior 的 Movement 业务族内新增 typed `Movement Aggregator`，让 Move / Push / 后续 Conveyor / Wind / GE movement modifier 先产出 movement contribution，再由 aggregator / solve 产出抽象 movement outcome。`CanMove` outcome 再由 Core plan build 转成最终 `GridDisplacement` plan；`BlockedByPushable` outcome 只能由 MovePush 具体 handler 转成 downstream `PushRequest`。它不是独立 Motion 层，也不是泛化 Channel。

## What Changes
- 新增 `behavior-movement-aggregator` capability，定义 Movement Contribution、Movement Aggregator、Movement Aggregate Result 的边界。
- Move / Push 从“直接生成最终 grid displacement plan / downstream PushRequest”迁移为“先产出 movement contribution，再由 Movement Aggregator / Movement Solve 产出抽象 outcome；Core 只把 `CanMove` outcome 转成 final grid displacement plan，MovePush 具体 handler 负责把 `BlockedByPushable` outcome 转成 downstream PushRequest”。
- 清理 `Request/Core` 抽象边界：`Request/Core` 只保留通用 request envelope、ready tick gate 和 stage filter；MovePush request type、PushRequest input、dedupe、causality 和 Move / Push declaration systems 迁移到 `Request/MovePush` 具体模块。
- 保留现有 Plan Arbitration 与 Commit 语义：Plan Arbitration 只处理最终 plan 之间的写事实冲突，Commit 仍是 `GridPosition` 唯一写入口。
- 明确 Claim 不处理 movement 合成，也不默认用 `MotionSlot` / `CurrentGridCell` 剔除多个运动来源。
- 明确 GE / Attribute / Tag 不在本 change 实现；GE 后续只可作为 movement 参数或 contribution 来源接入，不能直接写 `GridPosition`。
- 替代旧规划 `add-body-motion-input-v0`：后续实现应使用 Movement Aggregator 术语和边界，不继续引入 Body Motion / Motion 层命名。

## Impact
- Affected specs:
  - `behavior-movement-aggregator`
  - `behavior-consequence-plan`
  - `behavior-move-push`
  - `behavior-service-modular-contracts`
- Affected code:
  - new folder `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/MovePush/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/Core/Components/BehaviorRequestComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/Core/Systems/BehaviorMovePushRequestDeclarationSystems.cs`
  - new folder `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Movement/Core/**`
  - new folder `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Movement/MovePush/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Components/BehaviorRuleInputComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Systems/BehaviorRigidBodyGridDisplacementResolveSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Plan/Components/BehaviorPlanComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Systems/BehaviorServiceSystemGroups.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorMovePushTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorConsequencePlanTests.cs`
  - new or updated Movement Aggregator EditMode tests
- Affected docs:
  - `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`
  - `docs/Goal/Service/Behavior/move-push-business-goal.md`
  - `docs/Goal/layered-implementation-roadmap.md`
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`
  - related upstream / downstream Path dependency links

## Conflicts / Supersedes
- `openspec/changes/add-body-motion-input-v0` overlaps this change and uses older “Body Motion / Motion input” terminology. This change supersedes that proposal unless the older change is explicitly archived or rewritten to match Movement Aggregator boundaries.

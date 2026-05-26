# Change: 添加 Body Motion Input v0

> Status: Abandoned / superseded by `add-movement-aggregator`.
> 原因：本 change 使用了旧的 Body Motion / Motion Input 术语，并且会把 Movement Aggregator 的抽象 / 具体实现边界重新带偏。后续实现必须以 `openspec/changes/add-movement-aggregator` 为准。

## Why
当前 Move / Push 直接在 `BehaviorRigidBodyGridDisplacementResolveSystem` 中从单个 request 生成最终 grid displacement plan。该路径能验证第一条业务链路，但无法表达同一 tick 同一 Body 上来自 Move、Push、爆炸、击退、风场、传送带、碰撞挤压等多个运动来源的收集、合成和抵消。

需要先补一个窄范围的运动输入聚合层，让 Move / Push 先产生 Body 级运动输入，再由统一 Motion 求解生成现有 grid displacement plan。该 change 不引入通用 GE、Modifier、EventBus、独立 Motion 队列或新的权威写入路径。

## What Changes
- 新增 `BodyMotionInput` v0 作为 Service / Behavior 内部的非权威运动输入数据。
- Move / Push 请求先转换为 `BodyMotionInput`，不再在同一系统中直接完成 blocker 检查和 final displacement plan 生成。
- 新增 Body Motion 聚合 / 求解阶段，按当前 tick 与 Body 收集运动输入，生成现有 `BehaviorConsequencePlan` / grid displacement effect / conflict key。
- 保留现有 Plan Arbitration 与 Commit 边界；`GridPosition` 仍只由 Commit 写入。
- Move / Push v0 迁移后仍保持 ready-tick downstream push 语义，后续 push 不在当前 request 中递归提交位移。
- Claim Arbitration 不再作为 Move / Push 运动后果生成的概念聚合点；是否删除旧 claim 依赖留给实现任务逐项收敛，不新增平行路径。

## Impact
- Affected specs:
  - `behavior-consequence-plan`
  - `behavior-move-push`
  - `behavior-service-modular-contracts`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Components/BehaviorConsequencePlanComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Systems/BehaviorRigidBodyGridDisplacementResolveSystem.cs`
  - 新增或调整 Service / Behavior motion input components / systems
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorMovePushTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorConsequencePlanTests.cs`
  - 相关 Path 文档

# Change: 添加分 tick Move / Push 业务链路 v1

## Why

当前 Behavior Service 已经具备 Runtime / Request、Resolver、Claim、Consequence Plan、Plan Arbitration、Commit 和 Result Lifecycle 的闭环，但还缺少第一条可以手动验证的真实业务链路。

Move / Push 是 DG 的核心体验入口。第一版需要先证明：move 命中可推动 blocker 后，可以产生后续 ready tick 的 push request；后续 request 重新经过完整行为主链路，并按当时权威事实重新判定，而不是在一个 request 内递归推完整条链。

## What Changes

- 新增 `behavior-move-push` capability，定义分 tick `MoveRequest` / `PushRequest` 业务语义。
- 扩展标准 `BehaviorRequest` 契约：后续 `PushRequest` 从创建时就是普通 request，并携带 ready tick、direction、source request、causality、push entry / subject。
- 增加 move / push request declaration：按 request type 添加显式方向输入、resolver scope、claim candidate 所需声明。
- 扩展 Consequence Resolve：move / push 命中空格时生成当前 request 的 grid displacement plan；命中可推动 blocker 时创建后续 `PushRequest`，当前 request 以 succeeded + `PushRequestCreated` detail 或等价 succeeded outcome 结束。
- 明确 Move / Push 使用数据驱动 ECS 实现：组件表达输入、ready gate、source、causality 和去重，system 按阶段批量处理 request，不引入对象式 push 调用链。
- 保持 Plan 聚合点只表达当前 request 当前 tick 的后果，不把 downstream push 位移写入当前 plan。
- 保持 Commit 仍是 `GridPosition` 的唯一权威写入口。
- 增加 EditMode 测试和手动端到端验证步骤，覆盖空格移动、不可推动 blocker、分 tick push、事实被中途改变后的重新判定、去重和边界约束。

## Impact

- Affected specs:
  - `behavior-move-push`
  - `behavior-consequence-plan`
- Depends on:
  - `refactor-behavior-service-explicit-boundaries` 完成并归档后再实现，避免与 `CurrentGridCell`、显式方向输入、内部 stage group 命名重构互相覆盖。
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Ability/Components/AbilityComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/Core/Components/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/Core/Systems/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Components/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/Systems/*`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorMovePushTests.cs`
- Affected docs:
  - `docs/Goal/Service/Behavior/move-push-business-goal.md`
  - `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`
  - `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
  - new or updated `docs/Path/Service/Behavior/move-push-business-path.md`

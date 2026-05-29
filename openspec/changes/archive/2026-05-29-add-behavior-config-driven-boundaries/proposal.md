# Change: 明确行为配置驱动边界

## Why

当前 `BehaviorDefinition + BehaviorStep + BehaviorResultTransition` 已经能表达 VM 的基本流程，但“行为配置驱动”与 request declaration、模块 reducer / solver、最终 Plan / Arbitration / Commit 的边界还没有被单独写清楚。

如果不先明确边界，后续把 Move / Push、Rotate、Rope、Damage、Tag、Relation 等能力接入配置时，容易出现两类分裂路径：一类是配置绕过模块内 reducer / solver，另一类是配置绕过统一 Plan / Arbitration / Commit 直接写事实。

## What Changes

- 明确行为配置聚合到 VM definition：配置只描述 step、request、wait、branch、jump、finish / fail，不直接写权威事实。
- 明确 request declaration 配置边界：`RequestTypeId` 可以映射到 typed input、resolver contract、claim / policy、module adapter input，但该映射只能落在 declaration stage。
- 明确两个聚合点：
  - 同一作用对象的多输入聚合由具体 module reducer / solver 负责。
  - 跨对象、跨模块的最终后果聚合由统一 Plan / Arbitration / Commit 负责。
- 明确配置可以表达行为流程和模块接入，但不能绕过 reducer / solver、不能绕过 Plan Arbitration / Commit、不能让 VM core 依赖 Move / Push 细节。
- 明确 MovePush 自动 `BlockedByPushable -> PushRequest` 与未来 VM 配置 branch 到 Push step 之间必须有单一 ownership，不能双发 downstream PushRequest。
- 第一版配置来源面向后续 Luban，落地为 ECS/baked runtime definition 或等价 runtime data；测试 builder 只作为测试工具。
- 第一版实现不落地 request declaration 配置 adapter；`RequestTypeId -> resolver / scope / typed input` 的配置化只保留为边界约束，后续需要单独 OpenSpec 决定如何替换或生成现有模块声明入口。
- 第一版保持 MovePush 自动 downstream push propagation，VM 配置只按 `PushRequestCreated` result branch，不重复创建 PushRequest。

## Impact

- Affected specs:
  - `behavior-program-runtime`
  - `behavior-service-modular-contracts`
  - `behavior-consequence-plan`
  - `behavior-move-push`
- Affected docs:
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
  - `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`
  - `docs/Path\Service\Gameplay\gameplay-pipeline-contract-path.md`
- Affected code after approval:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Commit/*`

## Approval Notes

本 change 是方案边界和后续实现入口的规划，不在 proposal 阶段写 C# 实现代码。

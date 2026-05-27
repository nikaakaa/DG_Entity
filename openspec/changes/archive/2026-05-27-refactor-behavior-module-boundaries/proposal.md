# Change: 收口 Behavior 模块边界与命名

## Why
当前 Behavior Service 已经形成 Runtime / Request、Resolver、Claim、Consequence / Plan、Commit、Result Lifecycle 的主链，但目录和部分命名仍把 Claim Arbitration、Plan Arbitration、Consequence Resolve 混在一起，容易让“非法请求剔除”“行动资格仲裁”“后果计划冲突仲裁”和未来 GE 预留互相串线。

在继续 Body Motion Input、GE / Modifier 或更多战斗规则前，需要先把现有模块边界、目录命名和文档依赖收口，让后续规则模块只接入批准的 seam，不新增旁路。

## What Changes
- 将行为层当前主阶段在代码目录、Path 文档和 OpenSpec 中收敛为清晰模块：Runtime、Request、Policy/Gate、Resolver、Claim、Rule/Consequence、Plan、Commit、Result。
- 将 `Service/Behavior/Arbitration` 的语义收口为 Claim 模块，避免把 Claim 当成泛仲裁层。
- 将 Plan 数据与 Plan Arbitration 从 Consequence 命名中拆出为独立 Plan 模块；Consequence / Rule 只负责规则求解和产出 plan / terminal。
- 明确早期剔除只属于 Request Gate / Resolver / 显式 Claim 资格失败；Move / Push 目标格、写事实、MoveTarget、后续 GE 写入等后果冲突必须进入 Rule / Plan / Commit。
- 为未来 GE 预留命名和目录 seam，但本 change 不实现 GE、Modifier、Attribute、Effect lifecycle、EventBus 或新的事实写入路径。
- 更新相关 Path / Goal 文档和 OpenSpec 说明，保持双向依赖链一致。

## Impact
- Affected specs:
  - `behavior-service-modular-contracts`
  - `behavior-claim-arbitration`
  - `behavior-consequence-plan`
  - `runtime-folder-layout`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Arbitration/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Consequence/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Systems/BehaviorServiceSystemGroups.cs`
  - related EditMode tests under `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Affected docs:
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
  - `docs/Path/Service/Behavior/behavior-commit-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`
  - related Goal docs under `docs/Goal/Service/Behavior`

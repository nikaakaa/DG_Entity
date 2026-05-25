# Change: 重构 Behavior Service 模块化契约

## Why

当前 Behavior Service 已完成 Runtime、Request / Result Lifecycle、Resolver、Claim Candidate 和 Claim Arbitration v0，但模块边界仍偏“中心系统知道太多具体实现”。后续会频繁修改每一层，如果不先明确 DOTS 里的接口契约，新增 resolver strategy、scope / group / cache、claim 资源或 request type 时会继续影响 Runtime、Resolver、Claim、Arbitration 等中心系统。

本 change 先把已完成行为层重构为“组件契约 + SystemGroup 阶段 + 泛型约束 + closed generic system”的模块化接口形态，不新增 TagPolicy、Rule Resolve、Commit 或新玩法能力。

## What Changes

- 新增 `behavior-service-modular-contracts` 能力，明确 Behavior Service 的模块化接口约束。
- 明确 DOTS 中的“面向接口”使用组件契约、system group 阶段、泛型约束和 closed generic system，不依赖运行时 C# interface 多态。
- 收敛 Behavior Service 阶段边界：request build / declaration、resolver declaration、resolver strategy、claim mapping、claim arbitration、result lifecycle、cleanup。
- 让 Runtime 只依赖 `BehaviorRequest` envelope，不依赖 Resolver / Claim / Arbitration 具体实现。
- 将 resolver 扩展点从中心硬编码改为可新增 declaration / strategy concrete system。
- 将 claim mapping 从中心固定映射改为可按 `RequestTypeId` / 配置扩展的映射阶段。
- 明确 accepted intent 生命周期，避免 accepted request 在后续规则求解接入前语义悬空。
- 记录并限制本次只处理已完成部分，不实现 BehaviorExecutionPolicy、Rule Resolve、Commit、完整 tag/effect 系统或 gameplay 结果写入。

## Impact

- Affected specs: `behavior-service-modular-contracts`
- Related specs: `behavior-program-runtime`, `behavior-runtime-kernel`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`
  - 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`
  - 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - 递归检查相关 Path 双向依赖

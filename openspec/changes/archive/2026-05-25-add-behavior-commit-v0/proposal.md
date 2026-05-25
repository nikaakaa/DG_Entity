# Change: 增加 Behavior Commit v0

## Why

当前行为链路已经能从 `BehaviorRequest` 走到 resolver、claim candidate、claim arbitration，并把失败统一回链为 `BehaviorResult`。但 winner 的 `BehaviorAcceptedClaimIntent` 还只是“可以进入后续规则”的意图，缺少一个被批准的事实提交边界来写入 `GridPosition` 等权威事实并返回最终结果。

本 change 建立最小 Commit v0：只提交已经由后果求解 / 计划仲裁确认的待提交计划，不把 accepted claim 直接当作事实，也不承担 GA 控制流分支。

## What Changes

- 新增 `behavior-commit` capability，定义 Commit v0 的输入计划、提交状态、结果回链和边界。
- 新增 Service / Behavior 内部的最小待提交计划契约，第一版只覆盖 `GridPosition` 写入。
- 新增 Commit 系统阶段，只在 `TickPipelineEvent.Flags` 包含 `Commit` 时处理待提交计划。
- Commit 成功时写入目标实体的 `GridPosition`，并通过 `BehaviorRequestTerminal` 或等价生命周期入口生成最终 `BehaviorResult(Succeeded)`。
- Commit 失败时不写事实，只标记 `BehaviorRequestTerminal(Failed, CommitFailed)`，由 request-result lifecycle 统一生成结果。
- Commit 不创建新的行为入口、不恢复 runtime、不承载 GA 下一步逻辑、不执行 move / push / rebound / blocker 求解、不替代后果求解或 Plan Arbitration。
- 第一版实现可通过测试直接构造待提交计划验证 Commit 契约；真实 Rigid Move Consequence Resolve 后续再产出这些计划。

## Impact

- Affected specs: `behavior-commit`
- Related specs: `behavior-program-runtime`, `behavior-runtime-kernel`
- Related active changes: `add-behavior-program-result-branching`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Commit`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Commit`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Tick/Systems/SimulationTickSystem.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`
  - 新增 `docs/Path/Service/Behavior/behavior-commit-path.md`
  - 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - 检查并必要时更新 `docs/Path/Domain/Grid/grid-spatial-index-path.md`
  - 检查并必要时更新 `docs/Goal/layered-implementation-roadmap.md`

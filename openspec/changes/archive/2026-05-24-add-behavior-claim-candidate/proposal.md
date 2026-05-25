# Change: 增加 Behavior Claim Candidate 层

## Why

当前行为层已经落地 `BehaviorRequest`、request-result lifecycle、TargetScopedBody / IncidentEdgeScopedBody resolver，以及 resolver strategy systems 拆分。resolver 现在只把 request 解析成 body / member / edge 候选，不表达“这个请求要占用什么资源”。

下一刀需要在 resolver 和 arbitration 之间增加 claim candidate 层，把已解析候选映射为资源锁候选，避免 resolver 提前承担仲裁语义，也避免 arbitration 直接面对过粗的解析结果。

## What Changes

- 新增 `behavior-claim-candidate` 能力。
- 基于现有 `BehaviorRequest` entity 和 `BehaviorResolveResult` / `BehaviorResolved*` buffer 生成资源锁候选。
- 第一版只生成 candidate，不选择 winner，不恢复 runtime。
- 第一版只覆盖少量明确资源：`ActionSlot`、`MotionSlot`、`GridCell`、`RotationSlot`、`TagWrite`。
- 失败只标记 `BehaviorRequestTerminal(ClaimFailed)`，最终 `BehaviorResult` 仍交给 request-result lifecycle。
- 本 change 不实现 arbitration winner、motion resolve、commit、完整 tag gate 或 interrupt。

## Impact

- Affected specs: `behavior-claim-candidate`
- Related specs: `behavior-propagation-resolver`, `behavior-request-lifecycle`, `behavior-program-runtime`, `behavior-runtime-kernel`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`
  - 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`

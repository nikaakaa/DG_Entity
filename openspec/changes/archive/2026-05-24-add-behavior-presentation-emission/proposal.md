# Change: 接入 Behavior node 表现输入发射

## Why

当前 Presentation 已经定义并实现 `BehaviorPresentation*View` / `Presentation*Cue` 输入契约，但真实行为链路还不会自动产出这些 view。表现层如果直接读取 `GridPosition`、Tree、Graph 或 Body，会绕过既有分层并把 Presentation 变成第二套 resolver。

需要在 Service / Behavior 侧补一个很窄的发射切片：把已经存在的 public facts 转成 `BehaviorPresentationNodeView`，让 Presentation 继续只消费 view。

## What Changes

- 新增 `BehaviorPresentationNodeEmissionSystem`，在 Behavior / Service 侧读取 `GridPosition + GridPresenceTag + StableEntityId`，创建或更新 `BehaviorPresentationNodeView`。
- 发射系统通过 `EntityLifecycle.CanUse` 跳过 PendingDestroy / 不可用实体。
- 发射系统挂在 `TickEndSystemGroup`，晚于 GridSpatialIndex rebuild，早于 `PresentationMaterializationSystem`。
- 第一刀只发 node view，不发 relation view、body debug view，不桥接 cue。
- 不修改 Presentation 读取边界；Presentation 仍只消费 view / cue 和 prefab catalog。
- 不新增 EventBus、GameObject proxy、独立渲染路径或新的权威事实来源。

## Impact

- Affected specs: `presentation-layer`
- Affected docs:
  - `docs/Path/Presentation/presentation-layer-path.md`
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Infrastructure/Tick/simulation-tick-path.md`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Presentation/BehaviorPresentationNodeEmissionSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization/Systems/PresentationMaterializationSystem.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorPresentationEmissionTests.cs`
- Validation:
  - Unity EditMode tests for Behavior presentation emission
  - Presentation materialization regression tests
  - Path dependency checker
  - `openspec validate add-behavior-presentation-emission --strict --no-interactive`

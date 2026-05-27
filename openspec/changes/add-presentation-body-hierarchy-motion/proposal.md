# Change: Add Presentation Body Hierarchy Motion

## Why

当前 Presentation materialization 只能把离散 `GridPosition` 映射到 presentation entity 的 `LocalTransform`，Body move 看起来会变成多个成员各自跳格。后续加入旋转时，如果没有统一的组合体播放层级，成员相对位置会更明显地散开。

需要先建立一个可复用、解耦的 Presentation 动画模块：它只消费表现输入，按一个 animation root 驱动整组成员移动，让 Body 内部成员在播放期间保持相对静止，并支持撞上后的回弹表现。

## What Changes

- 新增 Presentation-only Body animation input：成功移动使用 `Translate` 语义，受阻使用 `Rebound` 语义。
- 新增 Presentation animation bridge，由 Service / Behavior 的已批准结果投影 cue，不让 Presentation 直接读取 Movement reducer、solve、plan 或 commit 内部组件。
- 新增 Body animation runtime：创建组合体 root，成员挂到 root 下，以成员局部偏移保持相对静止。
- 平移动画只移动 root；回弹动画让 root 沿方向前探后回到原点，不改 Domain 权威位置。
- 第一版只实现组合体平移与回弹；旋转、端口线跟随、复杂阶段动画只预留可复用结构，不在本 change 中实现。
- 配套 Unity TestFramework EditMode 测试和手动端到端验证步骤。

## Impact

- Affected specs: `presentation-layer`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Animation`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Presentation`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
  - `docs/Path/Presentation/presentation-layer-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`

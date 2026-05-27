# Change: Add Runtime DOTS Easing Library

## Why

当前 Presentation 已经能把离散 `GridPosition` materialize 成 `LocalTransform`，但后续节点插值动画需要一组可预测、无分配、DOTS 友好的缓动函数。该函数库本身是通用运行时数学工具，后续可能被 Presentation、Service 的非权威采样或调试工具复用；项目不能依赖 DOTween，也不应把动画函数做成新的事实来源或 GameObject proxy 路径。

## What Changes

- 新增 Infrastructure 侧 DOTS easing 纯函数库，用于后续 presentation-only 插值和其他非权威数值采样。
- API 只处理数值采样，不读取或写入 ECS world、Domain fact、Behavior request、TickPipelineEvent。
- 缓动函数使用 `float` 输入输出，输入归一化到 `[0, 1]`，保证 Burst / job 友好的静态调用形态。
- 提供常用曲线：Linear、In/Out/InOut Quad、Cubic、Quart、Quint、Sine、Expo、Circ、Back。
- 增加 Unity TestFramework EditMode 数值测试，覆盖边界、单调性、范围、端点和 mode 选择。

## Impact

- Affected specs: `presentation-layer`, `runtime-folder-layout`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Math`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
  - `docs/Path/Infrastructure/math-utility-path.md`
  - `docs/Path/Presentation/presentation-layer-path.md`

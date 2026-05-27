## Context

表现层当前只负责 materialization：读取 `BehaviorPresentationNodeView` 等 presentation input，并把 presentation entity 的 `LocalTransform` 设置到离散格点位置。后续如果要做节点位移插值，需要先有一个稳定、可测试、无外部依赖的 easing 采样库。

Unity DOTS 环境下不能优先使用 DOTween 这类 GameObject / MonoBehaviour 动画库。这里先提供通用运行时数学函数，不接入 system，不改变当前表现状态流。

## Goals / Non-Goals

Goals:

- 提供 Infrastructure 侧通用、DOTS 友好的 easing 函数库。
- 保持 API 为纯静态方法，避免托管分配、委托、闭包、`AnimationCurve`、GameObject / MonoBehaviour 依赖。
- 输入输出使用 `float`，可被后续 ECS system / job 直接调用。
- 对非法或越界输入使用 clamp，保证后续渲染姿态采样稳定。
- 用 EditMode 测试锁定端点、范围、单调性和模式分发。

Non-Goals:

- 本 change 不实现节点插值 system。
- 本 change 不新增 `PresentationNodeMotionState`。
- 本 change 不修改 `PresentationMaterializationSystem` 当前跳格行为。
- 本 change 不读取或写入 `GridPosition`、`LocalTransform`、`SimulationTick` 或 `TickPipelineEvent`。
- 本 change 不引入 DOTween、Unity Tween package 或第三方依赖。

## Decisions

- Decision: easing 库放在 `Runtime/AOT/Infrastructure/Math`。
  - Reason: easing 是纯数学采样工具，不拥有 Presentation 状态，也不应绑死到表现层；放在 Infrastructure 下可以被 Presentation 和未来非权威 runtime 采样复用，同时保持四层目录结构。

- Decision: 使用 enum 选择曲线和方向，提供 `Evaluate(kind, mode, t)`。
  - Reason: 后续 ECS 组件可以用 unmanaged enum 保存配置，避免委托和托管曲线对象。

- Decision: 默认 clamp `t` 到 `[0, 1]`。
  - Reason: 插值 system 面对帧率波动时不会因为超界 progress 产生异常姿态。

- Decision: Back 曲线允许轻微 overshoot，其他曲线保持 `[0, 1]`。
  - Reason: Back 的语义包含回拉 / 越界；测试需明确它是例外，避免误认为 Domain 坐标事实。

## Risks / Trade-offs

- 风险：曲线库被误用于玩法事实推进。
  - Mitigation: 文档和测试明确它不读写 ECS world，只能作为非权威数值采样工具；权威事实推进仍归 Commit 或具体规则系统。

- 风险：过早暴露太多曲线导致维护成本上升。
  - Mitigation: 只实现常用基础曲线，不做 Elastic / Bounce 这类需要更多参数和边界说明的曲线。

## Manual Verification

实现后可在后续节点插值 change 中手动验证：

1. 在 Play Mode 中放置两个 debug fixture。
2. 触发一次标准 Move / Push 行为请求和 Full Tick。
3. 观察 presentation entity 的渲染姿态从旧格点缓动到新格点。
4. 确认 `GridPosition` 仍只在 Commit 后跳到目标格，动画过程中不被表现层回写。
5. 切换不同 easing kind / mode 时，只影响视觉速度曲线，不影响最终格点事实。

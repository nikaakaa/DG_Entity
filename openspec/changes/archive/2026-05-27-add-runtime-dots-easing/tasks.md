## 1. OpenSpec

- [x] 1.1 阅读 `openspec/project.md` 和 `presentation-layer` 当前 spec。
- [x] 1.2 创建 `add-runtime-dots-easing` change。
- [x] 1.3 编写 proposal，说明不能依赖 DOTween 和不能新增事实路径。
- [x] 1.4 编写 design，限定本次只做纯函数库。
- [x] 1.5 编写 `presentation-layer` capability delta。
- [x] 1.6 运行 `openspec validate add-runtime-dots-easing --strict --no-interactive`。
- [x] 1.7 用户通过实现指令批准进入实现。

## 2. Code

- [x] 2.1 新建 `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Math` 目录。
- [x] 2.2 新建 `RuntimeEasingKind` enum。
- [x] 2.3 新建 `RuntimeEasingMode` enum。
- [x] 2.4 新建 `RuntimeEasing` 静态类。
- [x] 2.5 实现 `Clamp01(float value)`。
- [x] 2.6 实现 `Evaluate(RuntimeEasingKind kind, RuntimeEasingMode mode, float t)`。
- [x] 2.7 实现 `Linear`。
- [x] 2.8 实现 `Quad In / Out / InOut`。
- [x] 2.9 实现 `Cubic In / Out / InOut`。
- [x] 2.10 实现 `Quart In / Out / InOut`。
- [x] 2.11 实现 `Quint In / Out / InOut`。
- [x] 2.12 实现 `Sine In / Out / InOut`。
- [x] 2.13 实现 `Expo In / Out / InOut`。
- [x] 2.14 实现 `Circ In / Out / InOut`。
- [x] 2.15 实现 `Back In / Out / InOut`。
- [x] 2.16 确认代码不引用 DOTween、GameObject、MonoBehaviour、AnimationCurve、delegate 或 lambda。
- [x] 2.17 确认库不读取或写入 ECS world。

## 3. Tests

- [x] 3.1 新建 `RuntimeEasingTests` EditMode 测试。
- [x] 3.2 测试所有 curve / mode 在 `t = 0` 返回起点语义。
- [x] 3.3 测试所有 curve / mode 在 `t = 1` 返回终点语义。
- [x] 3.4 测试 `t < 0` 被 clamp 到 0。
- [x] 3.5 测试 `t > 1` 被 clamp 到 1。
- [x] 3.6 测试非 Back 曲线采样值保持在 `[0, 1]`。
- [x] 3.7 测试非 Back 曲线在固定采样点上单调不下降。
- [x] 3.8 测试 `Linear` 不受 mode 影响。
- [x] 3.9 测试 `Evaluate` 对每个 kind / mode 都能分发到对应曲线。
- [x] 3.10 测试 Back 曲线允许 overshoot 但端点仍稳定。
- [x] 3.11 测试库调用不会创建 ECS entity 或依赖 World。

## 4. Documentation

- [x] 4.1 新增 `docs/Goal/Infrastructure/math-utility-goal.md`。
- [x] 4.2 新增 `docs/Path/Infrastructure/math-utility-path.md`。
- [x] 4.3 更新 `docs/Path/Presentation/presentation-layer-path.md` 依赖说明。
- [x] 4.4 在 Infrastructure Math Path 中说明 easing 库是非权威数学采样工具。
- [x] 4.5 在 Presentation Path 中说明 easing 库不改变 materialization 当前跳格行为。
- [x] 4.6 递归检查 `docs/Path/Infrastructure/Tick/simulation-tick-path.md` 是否需要新增依赖说明。
- [x] 4.7 递归检查 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 是否需要新增依赖说明。
- [x] 4.8 运行 Path 双向依赖检查脚本。

## 5. Validation

- [x] 5.1 运行 `openspec validate add-runtime-dots-easing --strict --no-interactive`。
- [x] 5.2 运行 Unity EditMode 测试 `RuntimeEasingTests`。
- [x] 5.3 如 Unity 测试无法在当前环境运行，记录原因和用户可执行命令。
- [x] 5.4 手动确认项目未新增 DOTween 或第三方 tween 依赖。
- [x] 5.5 手动确认没有修改 `GridPosition`、`PresentationMaterializationSystem` 或 TickPipeline 行为。
- [x] 5.6 提供后续节点插值 end-to-end 验证步骤。
- [x] 5.7 完成后只 stage 本 change 相关文件。
- [x] 5.8 完成后创建 git commit。

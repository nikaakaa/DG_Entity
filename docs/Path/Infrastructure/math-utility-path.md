# Runtime Math Utility 路径

## 目的

Runtime Math Utility 是 Infrastructure 下的共享纯数学工具路径。它把不拥有事实、不读写 ECS world、可被多个上层复用的数值函数放在统一位置，避免 Presentation 或 Service 各自复制一套数学 helper。

当前第一版只提供 DOTS 友好的 easing 函数库。

它解决：

```text
为后续表现插值提供无 DOTween 的缓动曲线
为 ECS / job 友好调用保留静态纯函数 API
用 unmanaged enum 表达曲线类型和模式
把通用数学采样放在 Infrastructure，而不是绑死在 Presentation
```

它不解决：

```text
不实现节点插值 system
不新增 PresentationNodeMotionState
不修改 PresentationMaterializationSystem 当前跳格行为
不读取或写入 GridPosition / LocalTransform / SimulationTick / TickPipelineEvent
不创建 ECS entity、事件、请求或 GameObject proxy
```

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Math/RuntimeEasing.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RuntimeEasingTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：RuntimeEasing 使用 `DG_ECS_Client.ECS` 运行时程序集和 EditMode 测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Runtime Math Utility 位于 `Runtime/AOT/Infrastructure/Math`，遵守 AOT 四层目录布局。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Presentation 后续插值可以复用 RuntimeEasing 进行 presentation-only 数值采样，但当前 materialization 仍保持跳格行为。

## 当前 API

```text
RuntimeEasingKind
RuntimeEasingMode
RuntimeEasing.Clamp01(float)
RuntimeEasing.Evaluate(RuntimeEasingKind, RuntimeEasingMode, float)
RuntimeEasing.Linear(float)
RuntimeEasing.EaseIn(RuntimeEasingKind, float)
RuntimeEasing.EaseOut(RuntimeEasingKind, float)
RuntimeEasing.EaseInOut(RuntimeEasingKind, float)
```

## 当前曲线

```text
Linear
Quad
Cubic
Quart
Quint
Sine
Expo
Circ
Back
```

`Linear` 不受 mode 影响。`Back` 允许视觉 overshoot，其它曲线应保持在 `[0, 1]`。

## 设计边界

```text
RuntimeEasing 是数学采样工具，不是动画系统
RuntimeEasing 不保存 progress、from / to 或 duration
RuntimeEasing 不决定 tick、frame 或插值生命周期
RuntimeEasing 不能成为 Domain / Service / Presentation 权威状态
```

## 测试清单

```text
RuntimeEasing_AllCurvesStartAtZero
RuntimeEasing_AllCurvesEndAtOne
RuntimeEasing_ProgressBelowZeroClampsToZero
RuntimeEasing_ProgressAboveOneClampsToOne
RuntimeEasing_NonBackCurvesStayInUnitRange
RuntimeEasing_NonBackCurvesAreMonotonic
RuntimeEasing_LinearIgnoresMode
RuntimeEasing_EvaluateDispatchesToModeCurves
RuntimeEasing_BackAllowsOvershootButKeepsEndpoints
RuntimeEasing_DoesNotCreateEntitiesOrRequireWorldState
```

## 手动端到端验证

当前 change 只新增纯函数库，没有可观察的 Play Mode 行为。后续节点插值接入时，手动验证步骤是：

```text
1. 在 MovePushDebug 场景放置 Actor 和可移动目标。
2. 触发标准 Move / Push 请求并推进 Full Tick。
3. 观察 presentation entity 的视觉姿态按选定 easing 从旧格点过渡到新格点。
4. 确认 GridPosition 仍只由 Commit 写入，动画过程中不被 RuntimeEasing 或 Presentation 回写。
5. 切换 easing kind / mode 时，只改变视觉速度曲线，不改变最终格点事实。
```

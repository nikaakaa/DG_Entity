# Runtime Math Utility 目标

## 目标

Runtime Math Utility 提供运行时可复用的纯数学工具。它属于 Infrastructure，因为它不拥有玩法事实、不推进 tick、不创建 ECS entity，只为上层系统提供确定性的数值计算。

当前第一阶段只包含 DOTS 友好的 easing 采样函数，用于后续表现插值或其他非权威数值采样。

## 边界

它可以：

```text
提供无分配的静态数学函数
使用 unmanaged enum 表达采样类型
使用 Unity.Mathematics 进行数值计算
被 Presentation / Service 等上层作为 helper 调用
```

它不可以：

```text
读取或写入 ECS world
写 GridPosition / LocalTransform / BehaviorRequest / TickPipelineEvent
创建系统、请求、事件或 GameObject proxy
成为玩法事实或表现事实来源
引入 DOTween、AnimationCurve、delegate 或托管曲线对象
```

## 验收方向

```text
RuntimeEasing 所有曲线端点稳定
非 Back 曲线保持 [0, 1] 范围和单调性
Back 曲线允许视觉 overshoot，但端点仍为 0 / 1
越界 progress 会 clamp 到 [0, 1]
调用 easing 不创建 ECS entity，也不依赖 World 状态
```

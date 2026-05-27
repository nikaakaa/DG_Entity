## Context

旧版动画的关键经验不是“每个实体单独 tween”，而是 `RigidBodyGroupTrack.Translate` 用一个组轨道管理多个成员。组内成员在播放期间被统一接管，平移时保持相对偏移，旋转时也可以围绕同一个 root 变换。

当前项目已经有：

- `BehaviorPresentationNodeView`：离散节点表现输入。
- `PresentationMaterializationSystem`：创建 presentation entity 并同步 `LocalTransform`。
- `RuntimeEasing`：无 DOTween、无 GameObject proxy 的纯数值缓动。
- Movement reducer / solve / plan / commit：移动权威事实路径。

当前问题是 Presentation 如果直接读取 Movement 输出，会把表现层绑到 Service 内部阶段；如果只读最终 `GridPosition`，又无法表达成功移动、受阻回弹和后续旋转需要的播放过程。

## Goals / Non-Goals

Goals:

- Presentation 动画模块只消费表现输入，不读取 Domain / Service 内部实现细节。
- Body motion 用组合体 root 播放，成员保持局部相对静止。
- 成功移动和撞上回弹都走同一套组合体动画核心。
- 为后续旋转复用 root + member local pose 模型。
- EditMode 测试覆盖解耦、层级、相对静止、回弹和不写权威事实。

Non-Goals:

- 不改变 Move / Push v1 的跨 tick push 规则。
- 不实现 Actor 与 PushBox 同 tick 原子 push chain。
- 不新增 EventBus、GameObject proxy 或独立渲染路径。
- 不让 Presentation 自己扫描 `BodyMember` / `GraphEdge` 推导成员。
- 不在本 change 中实现旋转、端口线跟随或复杂碰撞阶段。

## Decisions

### Decision: 用 bridge 投影表现输入，而不是 Presentation 直接读 Movement 输出

Service / Behavior / Pipeline / Presentation 下新增 bridge system，把已批准语义投影为 Presentation cue：

- commit 成功后的 `BehaviorGridDisplacementEffect` 生成 `PresentationBodyMotionCue(MotionKind = Translate)`。
- `BlockedByObstacle` / `BlockedByPushable` outcome 生成 `PresentationBodyMotionCue(MotionKind = Rebound)`。

Presentation animation system 只读 `PresentationBodyMotionCue` 和 presentation entity state，不读 Movement reducer、solve outcome、plan、commit 的内部缓冲。

这层不是复制权威事实，而是把“该怎么播放”投影成表现语义。权威位置仍只由 Commit 写 `GridPosition`。

### Decision: Body 动画组 root 是 presentation-only runtime

动画模块为每个 cue 创建一个短生命周期 animation root entity，并记录：

- source body / source request / tick
- motion kind
- from origin / to origin / direction
- start tick / end tick / elapsed seconds / easing
- members 的 presentation entity 与 local offset

播放期间只写 presentation entity 的 `LocalTransform` / `Parent` 等表现状态。动画结束后释放成员 ownership，销毁 root 或标记完成清理。

### Decision: 动画时长由 tick 窗口和配置换算

动画模块不写死 `0.12s`、`0.10s` 这类秒数。cue 必须携带 `StartTick` 和 `EndTick` 或等价 tick window，动画系统通过 `PresentationBodyAnimationTimingConfig` 把 tick window 换算成秒：

```text
durationSeconds = max(1, EndTick - StartTick) * SecondsPerTick
```

成功平移优先使用 cue 的 tick window；当 plan / request 没有更明确窗口时，bridge 使用配置中的 `TranslateDurationTicks` 写入 cue tick window。受阻回弹没有真实位移终点时，使用配置中的 `ReboundDurationTicks` 作为视觉反馈窗口，再乘以 `SecondsPerTick`。回弹距离使用配置中的 `ReboundDistanceCells`，默认值只能在配置或 authoring / 测试 fixture 中提供，不能写进 sampler 常量。

后续如果不同动作需要不同节奏，应通过 bridge 写入 cue tick window 或通过配置表映射 motion style，不改动画核心。

### Decision: 平移与回弹共用组合体求样

通用 sampler 输入 progress，输出 root offset：

- `Translate`: `lerp(fromOrigin, toOrigin, easedProgress)`
- `Rebound`: `direction * config.ReboundDistanceCells * sin(easedProgress * PI)`

成员不单独插值，只保持相对 root 的 local pose。之后旋转可以在同一 root 上叠加 rotation，不需要重写成员 ownership。

### Decision: 第一版 cue 必须显式携带成员

`PresentationBodyMotionCue` 携带成员 buffer。成员来源由上游 bridge 根据已批准的 movement effects 或 movement subject 的当时信息填充。Presentation animation system 不扫描 Body / Graph / Grid 来补成员。

如果 bridge 无法得到完整成员，必须不创建组动画，避免 Presentation 猜测组合体。

### Decision: 第一版配置来源使用 ECS singleton / authoring

第一版不接新的配置表。`SecondsPerTick`、`TranslateDurationTicks`、`ReboundDurationTicks`、`ReboundDistanceCells` 由 `PresentationBodyAnimationTimingConfig` singleton / authoring 提供，测试 fixture 可以使用推荐默认值。

推荐默认值只作为配置输入：

- `SecondsPerTick = 0.02f` 时，translate 推荐窗口为 6 ticks，得到 `0.12s`。
- `SecondsPerTick = 0.02f` 时，rebound 推荐窗口为 5 ticks，得到 `0.10s`。
- `ReboundDistanceCells = 0.25f`。

后续如果接入配置表，只替换 `PresentationBodyAnimationTimingConfig` 的写入来源，不改变 cue、sampler 或 animation runtime 合同。

## Risks / Trade-offs

- 风险：bridge 需要读取 Service 结果，容易变成第二套权威路径。  
  Mitigation：bridge 只创建 Presentation cue，不写 `GridPosition`、`BodyMember`、`BehaviorResult`、plan status 或 request terminal。

- 风险：Commit 同 tick 已经把 node view 更新到最终位置，动画会和 materialization 抢写 `LocalTransform`。  
  Mitigation：动画 ownership 存在时，materialization 不覆盖被动画接管成员的视觉 transform，动画结束后再对齐最终 presentation state。

- 风险：回弹可能被误认为权威移动。  
  Mitigation：回弹 root 最终回到原位，不更新 node state 的权威 grid position。

## Migration Plan

1. 新增 animation cue / member / runtime 组件。
2. 新增通用 Body animation sampler，先覆盖 translate / rebound。
3. 新增 animation system，接管成员 presentation entity，播放 root motion，完成后释放。
4. 新增 Service / Behavior presentation bridge，投影 commit 成功移动和 blocked movement 回弹 cue。
5. 调整 materialization，在 animation ownership 存在时不抢写成员 transform。
6. 增加 EditMode 测试。
7. 更新 Path 文档并运行依赖检查。

## Open Questions

- 无。

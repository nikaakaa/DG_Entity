# Simulation Tick 目标

## 目标

建立一套底层 tick 语义，用来支撑输入驱动、节奏地牢式推进、固定频率推进、延迟提交、确定性测试，以及未来网络权威确认。

这份文档只定义目标和边界，不实现完整网络、回滚和表现层 tick。

## 三层命名

```text
FrameTick
SimulationTick
AuthorityTick
```

含义：

```text
FrameTick：表现层 / Unity frame / 渲染刷新
SimulationTick：本地玩法世界推进到第几个离散逻辑步
AuthorityTick：外部权威确认到第几个逻辑步
```

当前优先实现 `SimulationTick` 的管线和 `AuthorityTick` 的最小数据边界，`FrameTick` 暂不进入 ECS。

## SimulationTick 用来做什么

`SimulationTick` 表示玩法事实已经推进到第几个离散逻辑步。

它不是 Unity 渲染帧，也不是现实时间。

它用于：

```text
给请求分批
给系统管线定顺序
给事实变化打时间戳
保证同 tick 内确定性排序
支撑延迟提交
支撑 EditMode 单步测试
给未来回滚、预测、重放预留坐标
```

## Tick Pipeline 用来做什么

`TickPipelineEvent` 表示“这一次 ECS tick 管线被打开”，但不一定表示 `SimulationTick.Value` 前进。

阶段由 `TickPipelineFlags` 表示：

```text
Cleanup：允许清理 / 延迟提交
PassiveSimulation：预留给被动模拟
ActiveGameplay：允许 Domain 主动玩法请求
BehaviorVm：预留给行为虚拟机主动推进
Commit：预留给提交 / delta / trace
AdvanceSimulation：推进 SimulationTick.Value
```

关键边界：

```text
管线可以运行，但 SimulationTick 不一定前进
SimulationTick.Value 只有在 AdvanceSimulation flag 下递增
系统必须按自己消费的 flag 判断是否处理请求
tick 数字只从 SimulationTick.Value 读取
TickPipelineEvent 只携带 Flags / SourceId，不携带 tick 数字
```

这使得暂停玩法时仍可以跑 cleanup-only 管线：

```text
TickPipelineEvent(Cleanup)
-> DeferredDestroy 可以清理到期对象
-> Tree / Behavior VM 不消费主动玩法请求
-> SimulationTick.Value 不前进
```

## Tick Driver

`SimulationTick` 的语义不绑定某一种推进方式。

第一阶段允许这些 driver：

```text
ManualTickDriver：测试、调试、单步
InputSteppedTickDriver：收到有效推进输入后打开 ActiveGameplay + AdvanceSimulation
FixedRateTickDriver：按固定 Hz 打开 AdvanceSimulation 管线
CleanupTickDriver：暂停或无输入时持续打开 Cleanup-only 管线
```

所有 driver 对外统一写入：

```text
TickDriverRequest(Flags, SourceId)
```

`SimulationTickDriverSystem` 每次 update 都会创建一个内部 `TickPipelineRequest`。

没有 driver 请求时，默认生成：

```text
TickPipelineRequest(Flags = Cleanup, SourceId = 0)
```

driver 请求只改变本次 pipeline 的语义，不决定 pipeline 是否存在。

合并规则：

```text
Flags 使用 OR 合并
SourceId 取较小者
同一 Unity update 只生成一个 TickPipelineRequest
```

`SimulationTickSystem` 只消费内部 `TickPipelineRequest`，不负责业务来源仲裁。

节奏地牢式或以玩家输入为准的玩法，应优先使用 `InputSteppedTickDriver`。

没有有效推进输入时：

```text
SimulationTick 不前进
玩法权威事实不变化
FrameTick 可以继续驱动 idle、UI、粒子和表现
默认 Cleanup-only 管线继续处理基础设施清理
```

如果需要玩家不动但世界继续动，应显式引入等待 / 自动推进 driver，而不是让世界偷偷按 frame 更新。

## 当前消费者规则

```text
TreeLifecycleSystem
-> 消费 ActiveGameplay
-> 无 ActiveGameplay 时 Tree 请求保留

DeferredDestroySystem
-> 消费 Cleanup
-> 无 Cleanup 时 DestroyRequest / PendingDestroy 保留
-> RequestedTick / DestroyOnTick / EntityDestroyedEvent.Tick 读取 SimulationTick.Value

Behavior VM Runtime
-> 未来消费 BehaviorVm
-> Cleanup-only / PassiveSimulation 不主动推进行为
```

## AuthorityTick

`AuthorityTick` 表示外部权威确认到哪一个逻辑步。

单机或服务器权威 World 中：

```text
AuthorityTick 可以等于 SimulationTick
```

客户端预测 World 中：

```text
SimulationTick 可能已经预测到 N
AuthorityTick 可能只确认到 N - k
```

因此 Domain 和 Service 的本地推进不直接等待 `AuthorityTick`。

`AuthorityTick` 的职责是：

```text
确认
对齐
回滚
重放
分歧检测
```

不是替代 `SimulationTick`。

## DeferredDestroy 规则

`DeferredDestroy` 跟随当前 World 的 `SimulationTick`，但只在 tick pipeline 包含 `Cleanup` 时消费。

规则：

```text
DestroyRequest 在 SimulationTick N 且 Cleanup 阶段被处理
-> 发 EntityDestroyingEvent(Tick = N)
-> 目标加 PendingDestroy
-> 目标加 DestroyOnTick(Value = N + 1)
-> 到 SimulationTick N + 1 且 Cleanup 阶段时真正 DestroyEntity
-> 发 EntityDestroyedEvent(Tick = N + 1)
```

这保证同 tick 只发销毁前通知，不真正销毁，给外部系统留下清引用窗口。

## 确定性规则

同一个 `SimulationTick` 内不能依赖 ECS query 顺序。

推荐排序：

```text
Tick asc
Priority desc
StableEntityId asc
RequestSequence asc
```

随机数规则：

```text
玩法逻辑不直接使用 UnityEngine.Random
使用 MatchSeed + SimulationTick + StableEntityId 派生随机数
```

随机数派生不是第一阶段实现范围，但必须作为后续边界保留。

## Tradeoff

收益：

```text
玩法世界不被 Unity Update / FixedUpdate 隐式驱动
暂停玩法时仍可以运行 cleanup / 被动阶段
输入驱动玩法和节奏地牢式推进更自然
请求、仲裁、Commit、Trace 有统一时间坐标
EditMode 测试可以单步推进
DeferredDestroy 可以明确区分通知 tick 和提交 tick
未来预测、回滚、服务器确认有基础
```

成本：

```text
系统不能看到请求就随意写事实
需要维护 tick 生命周期和系统阶段 flag
Unity frame 到玩法 tick 之间需要 driver 适配
表现层要和玩法层分离
实时玩法需要额外处理固定步长或追帧
```

结论：

```text
对当前项目收益大于成本。
Tree、请求、仲裁、Motion Resolve、Commit、Trace 都需要统一的离散权威坐标和管线授权。
```

## 第一阶段 DoD

```text
存在 SimulationTick singleton
存在 AuthorityTick 最小数据边界
存在 TickPipelineFlags
driver 对外发 TickDriverRequest
SimulationTickDriverSystem 每次 update 都生成 TickPipelineRequest
没有 driver 请求时，TickPipelineRequest 默认为 Cleanup
SimulationTickSystem 只消费 TickPipelineRequest
AdvanceSimulation flag 推进 SimulationTick.Value
SimulationTickSystem 发 TickPipelineEvent(Flags, SourceId)
TickPipelineEvent 不携带 tick 数字
Domain / Service / Commit 系统只在 TickPipelineEvent 存在时进入 tick group
具体系统再按 TickPipelineEvent.Flags 判断是否消费请求
DeferredDestroy 不再使用 fallbackTick
DestroyRequest 在 N tick 标记，N + 1 tick 才真正销毁
EntityDestroyingEvent / EntityDestroyedEvent 带 tick
Path 文档记录 Tick 与 DeferredDestroy / Tree / Behavior VM 的依赖关系
```

## 自动测试范围

使用 Unity TestFramework，优先 EditMode。

建议测试：

```text
SimulationTickSystem_CreatesDefaultSimulationTick
AuthorityTick_CanBeStoredSeparatelyFromSimulationTick
SimulationTickSystem_AdvanceFlagIncrementsByOneAndConsumesRequest
SimulationTickSystem_CleanupOnlyRunsPipelineWithoutAdvancingSimulationTick
TickDriverSystem_NoDriverRequest_CreatesCleanupPipelineRequest
TickDriverSystem_MergesDriverRequestsAndCreatesInternalRequest
SimulationTickSystem_MultipleInternalPipelineRequestsAdvanceOnlyOneTick
EventCleanupSystem_DestroysTickPipelineEvent
AttachRequest_DefaultCleanupTickDoesNotConsumeRequest
DeferredDestroySystem_DefaultCleanupPipelineCanMarkPendingDestroy
DeferredDestroySystem_WaitsWithoutCleanupFlag
DestroyRequest_AddsPendingDestroyAtCurrentSimulationTick
PendingDestroy_DoesNotDestroyOnRequestTick
PendingDestroy_DestroysOnDestroyOnTick
EntityDestroyedEvent_UsesDestroyOnTick
```

## 手动端到端验证

```text
1. 在测试场景或调试入口中创建一个可销毁实体
2. 确认当前 SimulationTick = N
3. 发出 DestroyRequest
4. 打开 Cleanup tick pipeline
5. 观察实体仍存在，并带 PendingDestroy / DestroyOnTick(N + 1)
6. 观察 EntityDestroyingEvent(Tick = N)
7. 推进到 SimulationTick N + 1 并打开 Cleanup tick pipeline
8. 观察实体被销毁
9. 观察 EntityDestroyedEvent(Tick = N + 1)
10. 发 Cleanup-only pipeline，确认 SimulationTick 不自动前进
11. 在无 ActiveGameplay 的管线下发 TreeAttachRequest，确认请求保留
```

## 暂不处理

```text
完整 FrameTick 表现系统
完整网络协议
完整预测回滚
tick overflow
复杂 fixed timestep accumulator
跨 World tick 同步
玩法随机数完整实现
```

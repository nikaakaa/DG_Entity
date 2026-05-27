## Context

`MovePushDebugPlayerControl` 是 Editor / Development Build only 的测试输入桥。它当前负责把方向键 / WASD 转成标准 `BehaviorRequest(Move)`，并可选创建 `TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)` 来让现有 TickPipeline 消费请求。

现有自动推进行为有两个问题：

```text
1. 它被命名和实现成 follow-up tick，更像玩家输入后的补发次数。
2. 它有固定次数预算，默认 3 次，不能表达“联动链还没结束就继续动”的语义。
```

用户要验证的是：玩家动一下之后，如果 Move / Push 链路继续产生 pending 请求，测试场景应该按可观察的节拍持续发 Full Tick，让联动链继续推进，直到没有待处理请求。

## Goals

- 继续使用现有 Full Tick 请求验证 Move / Push 联动。
- 让 Move / Push 链路 runner 按配置间隔推进，默认测试场景为 `0.5s`。
- runner 只在存在未终结 Move / Push 请求时继续。
- runner 不使用固定次数预算；没有 pending Move / Push 才停止。
- 保持 EditMode 测试可控，不依赖真实等待 `0.5s`。

## Non-Goals

- 不引入正式 gameplay clock 或新的逻辑时钟系统。
- 不修改 `SimulationTickSystem`、TickPipeline flags 或 ECS system group 顺序。
- 不新增事件总线、缓存、请求入口或权威事实写入路径。
- 不改变 Runtime World Editor 手动 `Full Tick` 按钮的一次点击一次请求语义。
- 不实现动画、busy 输入策略、按住连续移动或正式玩家控制系统。

## Current Behavior

当前流程如下：

```text
方向输入
-> 创建标准 MoveRequest
-> 如果 AutoFullTickAfterMove = true，创建 1 个 Full Tick 请求
-> 如果创建了 Full Tick 且 AutoFollowUpFullTicksAfterMove > 0，设置 follow-up 预算
-> 后续没有方向输入的每个 Update 都尝试创建 follow-up Full Tick
-> 如果没有 pending Move / Push，清空预算并停止
-> 如果有 pending Move / Push，创建 Full Tick 并递减预算
-> 达到预算后停止，即使链路仍有 pending 请求
```

这不符合“联动链一直能动”的目标。

## Proposed Design

把自动推进语义从 follow-up budget 改成 pending-chain runner。

建议字段语义：

```text
AutoRunPendingMovePushFullTicks = true
PendingMovePushFullTickIntervalSeconds = 0.5f
```

运行时状态：

```text
isPendingMovePushTickRunnerActive
nextPendingMovePushFullTickTime
```

玩家输入成功创建 MoveRequest 和 auto Full Tick 后：

```text
如果 AutoRunPendingMovePushFullTicks = true
-> isPendingMovePushTickRunnerActive = true
-> nextPendingMovePushFullTickTime = now + PendingMovePushFullTickIntervalSeconds
```

后续 `Update` 没有方向输入时：

```text
如果 runner 未启动，返回
如果 now < nextPendingMovePushFullTickTime，返回
如果没有未终结 Move / Push request，停止 runner
否则创建 1 个 Full Tick 请求
nextPendingMovePushFullTickTime = now + PendingMovePushFullTickIntervalSeconds
runner 保持启动
```

MonoBehaviour 可以使用 Unity `Time.time` 作为 `now`。为了 EditMode 测试不等待真实时间，核心判断应拆成可传入 `nowSeconds` 的小方法或 utility helper。

`PendingMovePushFullTickIntervalSeconds <= 0` 时按 `0` 处理，表示下一个 `Update` 可立即创建下一次链路 Full Tick。

## Decisions

### Decision: 先使用 Full Tick，不做正式逻辑时钟

这次只验证测试场景中的可观察联动节奏。Full Tick 仍通过 `RuntimeWorldEditorUtility.CreateFullTickRequest` 创建，最终由现有 TickPipeline 决定是否推进 `SimulationTick` 和执行 Behavior / Commit。

### Decision: 节拍门槛放在 Debug PlayerControl

节拍只影响 debug 输入桥何时发链路 Full Tick 请求，不改变请求解析、仲裁、计划或提交。这样不会让 Presentation 成为权威事实来源。

### Decision: 不再使用固定 follow-up 次数

链路 runner 的停止条件是没有未终结 Move / Push 请求。固定 `3` 次预算会让长链路在未完成时停止，不符合这次目标。

如果链路因为 bug 一直 pending，runner 会持续按节拍发 Full Tick。这在测试场景中是可接受的，因为它能暴露“请求没有终结”的问题，而不是把问题隐藏在预算结束后。

### Decision: 不改变新输入打断策略

“busy / queue / cancel” 指的是：联动链还没结束时，玩家再次按方向键应该被忽略、排队，还是取消当前链路。本变更不新增这个正式输入策略。

本次沿用现有输入行为：如果玩家在链路运行期间再次输入，Debug PlayerControl 仍可创建新的 MoveRequest，并重新安排链路 runner 的下一次节拍。正式输入锁定策略应单独提案。

### Decision: 手动 Full Tick 不参与自动节拍

Runtime World Editor 的手动 `Full Tick` 是调试 primitive。它仍然一次点击只创建一次 Full Tick 请求，不读取 PlayerControl 的链路 runner 状态。

## Edge Cases

- 没有 ECS world：保持当前行为，不创建请求。
- 没有可用 Actor：不创建 MoveRequest，也不启动 runner。
- auto Full Tick 关闭：只创建 MoveRequest，不启动 runner。
- pending Move / Push 不存在或都已 terminal：停止 runner。
- 多个 Actor 被 `PlayerControllerBodySource` 标记：一次输入可以创建多个 MoveRequest，但仍只创建一个 auto Full Tick，并共享一个链路 runner。
- 已有 TickDriverRequest：继续复用现有 `CreateOrMergeDebugTickRequest` 合并语义。

## Test Strategy

EditMode 测试覆盖：

- 默认 setup 使用 `0.5s` 链路 Full Tick 间隔。
- 成功输入后启动链路 runner 和下一次时间。
- 未到时间不创建链路 Full Tick。
- 到时间且有 pending Move / Push 时只创建一个链路 Full Tick。
- 创建后下一次时间后移一个间隔。
- pending Move / Push 持续存在时可以跨多次节拍持续创建 Full Tick，不受 `3` 次限制。
- 没有 pending Move / Push 时停止 runner。

## Manual Verification

手动验证继续使用 `MovePushDebug`：

```text
1. 运行 DG Entity/Debug/Setup Move Push Playtest。
2. Play BootStrap 进入 MovePushDebug。
3. 放置 Actor(0,0) 和 PushBox(1,0)，设置 Actor 为 Player。
4. 按 D 或右方向键。
5. 确认第一下输入创建 MoveRequest 和首个 Full Tick。
6. 观察 PushBox 不是被同帧/连续 Update 立刻刷完，而是在约 0.5s 后由链路 Full Tick 推进到 (2,0)。
7. 确认有 pending Move / Push 时，runner 会继续按约 0.5s 节拍创建 Full Tick。
8. 确认没有 pending Move / Push 后不再继续创建链路 Full Tick。
```

## Open Questions

- 后续正式玩家输入是否需要 busy / queue / cancel 策略？本次不处理，只解释边界并沿用当前行为。

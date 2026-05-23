# 行为 VM 运行时目标

## 目标

建立一套用于行为执行的运行时模型。

这套模型的本质不是先做复杂字节码，而是：

```text
可暂停
可恢复
可等待世界结果
可被打断
可记录调用栈
未来可序列化和回放
```

一句话定义：

```text
行为 VM 是数据化的协程状态机。
```

它负责表达“行为执行到哪里了”，不负责直接改世界事实。

## 核心结论

行为运行时按下面的主线工作：

```text
行为运行时推进
-> 产生行为请求
-> 世界规则系统检查和求解
-> 提交事实或失败
-> 产生行为结果
-> 行为运行时收到结果后继续
```

行为 VM 可以写自己的运行时状态：

```text
当前执行步骤
调用栈
局部变量
等待的请求
等待超时
行为状态
```

行为 VM 不直接写权威世界事实：

```text
GridPosition
Health
TreeChild
HardConnection
RopeConnection
BodyMember
Body lifecycle
PendingDestroy
GameplayTag
GameplayEffect
```

权威事实只能由对应的提交系统写入。

## 为什么不是每 tick 从头跑

每 tick 从头跑适合简单 AI：

```text
每个 tick 重新看世界
重新判断要不要移动
重新判断要不要攻击
重新发请求
```

但它不适合下面这些行为：

```text
蓄力 3 tick
持续施法
等待移动结果
等待命中结果
等待免疫结果
等待动画窗口
被打断后进入失败分支
多个子行为并行
```

这些行为需要记住执行进度。

因此第一阶段目标不是完整 VM 指令集，而是先建立：

```text
行为运行时 entity
行为状态
等待请求和结果回链
跨 tick 持续状态
打断边界
```

## 分阶段搭建顺序

行为层不要作为一个大 change 一次实现。推荐按下面的子层逐步落地，每层只证明一个契约：

```text
1. Runtime Kernel v0
   只证明 runtime 可以等待 RequestId，并在 BehaviorVm tick 中被匹配 Result 唤醒。

2. Behavior Request Protocol
   定义纯数据请求的字段、RequestId 分配和请求元数据。

3. Rigid Target Resolver
   把 Actor / Target / Direction 按 RigidBodyScopeTag 解析到 Body<TScope> 和 Grid 目标。

4. Claim Candidate
   根据解析结果列出 MotionSlot / GridCell 等候选占用资源。

5. Claim Arbitration v0
   对候选 claim 做确定性裁决，输出 AcceptedIntent 或 RejectedResult。

6. Rigid Motion Resolve v0
   只做 RigidBodyScopeTag 的离散格位移，不做 push / rebound / rope。

7. Commit v0
   只有 Commit 写 GridPosition，并产出 BehaviorResult。

8. Result 回链
   BehaviorResult(RequestId) 回到 runtime，默认下一次 BehaviorVm tick 继续。

9. Push v1
   在 rigid move 闭环稳定后，扩展 Motion Resolve 支持 push chain。

10. Strategy / VM Adapter
   先用显式策略接入，最后再进入完整 VM / 编译器 / 调用栈。
```

核心边界：

```text
Runtime 管执行进度
Request 表达意图
Resolver 找对象
Arbitration 决定能不能尝试
Motion Resolve 决定后果
Commit 写事实
Result 回 runtime
```

### Runtime Kernel v0 最小切片

第一刀只做最小等待回链：

```text
BehaviorRuntime WaitingForRequest(RequestId)
-> BehaviorResult(RequestId)
-> TickPipelineEvent.Flags 包含 BehaviorVm
-> runtime 恢复 Running 或进入 Failed
```

v0 明确不做：

```text
RequestId 分配
BehaviorRequest / MoveRequest 生成
tick wait
same-tick continuation
strategy 注册
resolver / branch
rigid 位移 / push
仲裁 / Motion Resolve / Commit
完整 VM
```

## 行为运行时

行为运行时建议是单独 entity，不直接塞进业务 entity。

Runtime Kernel v0 只需要最小字段：

```text
Owner
State
WaitRequest
```

后续完整运行时再逐步扩展：

```text
Owner
Caster
ProgramId
CurrentStep
State
WaitRequest
TimeoutTick
InterruptMask
```

`Owner` 表示这个运行时属于谁。

`Caster` 表示这个行为由谁释放。

一个业务 entity 未来可以同时拥有多个行为运行时，例如：

```text
移动行为
蓄力行为
持续光环
装填行为
```

## 行为状态

Runtime Kernel v0 推荐状态：

```text
Running
WaitingForRequest
Finished
Interrupted
Failed
```

含义：

```text
Running：当前可以继续推进。
WaitingForRequest：已经关联 RequestId，正在等待世界结果。
Finished：行为正常结束。
Interrupted：行为被外部打断。
Failed：行为内部失败或超时。
```

`WaitingForTick`、`Paused`、`Suspended`、并行子行为等待等状态不进入 v0。

## 行为请求

请求是行为对世界说：

```text
我想做什么。
```

请求对外保持统一接口，不按主动请求和后果请求拆类型。

同一个能力只保留一种请求形态：

```text
MoveRequest
DamageRequest
CastRequest
InteractRequest
AttachRequest
DetachRequest
```

请求本体包含行为语义：

```text
Caster
Target
TargetBody
Priority
Params
```

运行时追踪信息可以单独放在请求元数据里：

```text
RequestId
Tick
Substep
CausedByRequest
Depth
```

`Caster / Target / TargetBody` 不能替代 `CausedByRequest`。

例如反弹请求的释放者可能仍然是原始角色，但它的原因是上一个移动请求被阻挡。

## 行为结果

结果是世界对行为说：

```text
你刚才请求的事发生了什么。
```

结果必须能回到原始请求。

推荐字段：

```text
RequestId
Caster
Target
TargetBody
ResultKind
Reason
Tick
Substep
```

第一阶段结果类型可以很少：

```text
Succeeded
Rejected
Blocked
Immune
Interrupted
Timeout
Failed
```

失败结果也必须唤醒行为运行时，否则行为会一直等待。

## 等待模型

Runtime Kernel v0 只支持单 RequestId 等待：

```text
一个行为运行时同一时间只等待一个 RequestId。
```

后续再扩展：

```text
WaitTick
WaitAll
WaitAny
并行子行为
```

单等待已经可以覆盖：

```text
移动后根据成功或阻挡分支
伤害后根据免疫或命中分支
请求超时后失败
```

蓄力等待 N tick、动画窗口等待、同 tick 连续推进不属于 v0。

## Tick 规则

行为运行时只在允许行为推进的 tick 阶段主动产生新请求。

Runtime Kernel v0 更窄：它还不主动产生请求，只在 `BehaviorVm` 授权阶段处理已有 `BehaviorResult` 对等待 runtime 的恢复。

额外模拟步用于处理已经存在的请求、世界规则后果和提交结果，不让 AI 或行为运行时多思考一次。

推荐边界：

```text
主行为 tick：允许 Input / AI / 行为运行时主动推进。
额外模拟步：不允许主动推进行为，只处理已有请求和规则后果。
```

请求接口仍然统一。

区别只在于：

```text
当前阶段是否允许行为运行时主动发起新请求。
```

## 反弹、免疫和后续行为

反弹、免疫、打断不绕开行为主线。

它们都通过请求和结果表达。

### 反弹

如果反弹是物理必然后果：

```text
MoveRequest
-> 移动求解发现被阻挡
-> 产生 Blocked 结果
-> 规则系统产生新的 MoveRequest
```

如果反弹是行为选择：

```text
MoveRequest
-> Blocked 结果
-> 行为运行时收到结果
-> 行为脚本决定是否发起反向 MoveRequest
```

### 免疫

免疫在世界规则求解阶段收束。

流程：

```text
DamageRequest
-> 检查目标免疫
-> 产生 Immune 结果
-> 不产生扣血计划
-> 不写 Health
```

如果免疫触发反击、嘲讽或破盾，只通过后续请求表达。

### 打断

打断主要用于跨 tick 行为。

例如：

```text
蓄力中
持续施法中
等待命中窗口中
```

被打断后：

```text
行为运行时进入 Interrupted
不再继续后续步骤
已经发出的旧请求结果回来时，应被忽略或记录为过期结果
```

同 tick 内两个行为抢同一执行位，不叫打断，属于行为竞争或执行位检查。

## 行为读取世界

行为运行时不应该随便查询整个 ECS 世界。

推荐通过受控上下文读取：

```text
GetPosition(entity)
HasTag(entity, tag)
GetAttribute(entity, attribute)
GetLastResult()
GetVisibleTargets(caster)
GetTreeRoot(entity)
```

这样未来可以替换成：

```text
快照数据
预测数据
回放数据
局部 AOI 数据
测试假数据
```

一句话：

```text
行为读世界要走窗口，不自己翻仓库。
```

## 和责任链管道的关系

一次性行为可以用责任链管道表达：

```text
请求
-> 检查冷却
-> 检查资源
-> 检查距离
-> 检查免疫
-> 得出结果
```

但责任链不擅长表达：

```text
跨 tick 进度
等待世界结果
局部变量
调用子行为
并行子流程
可调试调用栈
回滚后恢复执行位置
```

因此行为 VM 不否定管道。

推荐关系：

```text
行为 VM 负责长期执行流程。
责任链管道负责单次请求的检查和求解。
```

## 第一阶段 DoD

```text
明确行为 VM 是数据化协程状态机
明确行为运行时单独 entity
明确 VM 不直接写权威事实
明确 Request / Result 回链
明确等待模型先只支持单等待
明确失败结果也会唤醒行为
明确跨 tick 行为和打断边界
明确行为读取世界必须通过受控上下文
明确 Tick 阶段对主动行为推进的限制
```

Runtime Kernel v0 的 DoD 更小：

```text
BehaviorRuntime 可以表达 Running / WaitingForRequest / Finished / Failed / Interrupted
BehaviorWaitRequest 记录 RequestId
BehaviorResult 记录 RequestId / ResultKind / Reason
匹配 Result 能在 BehaviorVm tick 中恢复 runtime
不匹配 Result 不影响 runtime
Finished / Failed / Interrupted 不被旧 Result 恢复
无 BehaviorVm flag 时不恢复 runtime
kernel 不写 GridPosition / TreeChild / GraphEdge / BodyMember / PendingDestroy
```

## 自动测试范围

使用 Unity TestFramework，优先 EditMode。

建议测试：

```text
BehaviorRuntime_StartsInRunningState
BehaviorRuntime_MatchingResultResumesWaitingRuntime
BehaviorRuntime_DifferentResultIsIgnored
BehaviorRuntime_FailedResultFailsWaitingRuntime
BehaviorRuntime_RejectedResultFailsWaitingRuntime
BehaviorRuntime_BlockedResultFailsWaitingRuntime
BehaviorRuntime_TerminalStateIgnoresStaleResult
BehaviorRuntime_ResultWaitsWithoutBehaviorVmFlag
BehaviorRuntime_DoesNotWriteWorldFactsDirectly
```

## 手动端到端验证

Runtime Kernel v0 的手动验证：

```text
1. 创建一个 WaitingForRequest runtime，等待 RequestId = 1。
2. 创建 BehaviorResult(RequestId = 1, Succeeded)。
3. 推进 BehaviorVm tick。
4. 确认 runtime 离开 WaitingForRequest 并恢复 Running。
5. 创建 BehaviorResult(RequestId = 2)，确认不影响等待 RequestId = 1 的 runtime。
6. 在无 BehaviorVm flag 的 tick 中创建匹配 Result，确认 runtime 不恢复。
7. 将 runtime 置为 Interrupted 或 Finished，再投递旧 Result，确认不会恢复。
8. 确认没有 GridPosition / TreeChild / GraphEdge / BodyMember / PendingDestroy 被 kernel 写入。
```

后续完整行为链验证：

```text
1. 创建一个测试行为：先移动，失败后反向移动。
2. 运行行为后确认它只发 MoveRequest，不直接改 GridPosition。
3. 让移动求解返回 Blocked 结果。
4. 确认行为运行时从 Waiting 恢复到 Running。
5. 确认行为根据 Blocked 结果发出反向 MoveRequest。
6. 打断该行为。
7. 确认后续旧结果回来时不会继续推进该行为。
8. 确认所有世界事实仍只由提交系统写入。
```

## 暂不处理

```text
完整字节码格式
完整行为编辑器
完整并行子行为
RequestId 分配
BehaviorRequest / MoveRequest 生成
tick wait
same-tick continuation
strategy 注册
resolver / branch
rigid 位移 / push
仲裁 / Motion Resolve / Commit
WaitAll / WaitAny
完整 GameplayTag / GameplayEffect
网络预测和回滚实现
热更加载格式
可视化调试器
```

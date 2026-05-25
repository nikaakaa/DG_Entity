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
行为运行时是 GA-like 的技能 / 行为程序协程状态机。
```

它负责表达“行为执行到哪里了”，不负责直接改世界事实。

## 当前已确认决策

```text
BehaviorRuntime 类似 UE GAS 中 GA 的运行时职责：
它负责技能 / 行为实例怎么执行、执行到哪里、等待什么、如何恢复。

GE-like effect / commit 不属于 BehaviorRuntime：
扣血、buff、位移、关系变更、销毁等权威事实必须由后续 Effect / Commit / Domain 系统写入。
```

底层主语不是“行为树”，而是：

```text
BehaviorDefinition = 第一版 ECS entity + buffer 表达，后续接 Luban / 配置生成的技能或行为定义
BehaviorRuntime = 某个定义的一次执行实例
BehaviorStackFrame = 这次执行的恢复现场
BehaviorRequest / BehaviorResult = yield / resume 回链
```

Behavior Propagation Resolver 是 request 之后的独立 Service 层：

```text
BehaviorRequest
-> 携带 RequestId / Runtime / Owner / Anchor / Actor / Target / RequestTypeId / CreatedTick
-> 用 ECS marker 或配置生成的声明显式选择 resolver strategy、scope / group / cache 和 EdgeFilter
-> 读取 Relation Tree / Graph / Body / Grid 等 public facts 或预定义派生视图
-> 在原 request entity 上输出 resolver result 和 candidate
```

Resolver 只把 Actor / Target 解析成候选对象。成功解析不代表行为完成，也不唤醒 VM；失败解析只把 request 标记为 terminal / failed resolve，最终 `BehaviorResult` 由 request-result lifecycle 统一发出。

`Scope` 在行为目标语义中不是独立领域层，也不只等于 Body scope。它表示行为解析时选择的作用域、group 或派生 cache。行为侧可以复用 Domain / Service 已经 materialize 的 group / Body / incident index / spatial index，也可以由特定 resolver strategy 自行解析候选。预定义 group / cache 是派生视图，不是权威事实；权威事实仍来自 Tree、Graph、Grid、Body source、Commit 或具体规则系统。

行为树、AI selector、decorator、if 条件语义属于后续上层表达或泛型树系统。它们以后可以编译 / 翻译到同一套 BehaviorDefinition / Runtime / Stack / Request / Result 接口，但不是第一版底层默认模型。

运行栈必须存在 runtime entity 上：

```text
Entity(runtime)
  BehaviorRuntime { Owner, Anchor, State }
  BehaviorRuntimeId
  BehaviorDefinitionRef
  BehaviorRequestSequence
  DynamicBuffer<BehaviorStackFrame>
```

不把栈存在 Owner、Tile 或其他世界实体上。Owner / Anchor 只用于归属、生命周期和空间锚点；一个 Owner 可以同时拥有多个 runtime。

推进策略来自配置：

```text
SameTick
NextTick
WaitTicks
WaitRequest
Finish
Fail
```

同 tick 是否继续不是全局固定规则，而由栈顶 step 策略和确定性预算决定。必须有 runtime 级和 world 级最大推进步数，避免配置错误导致无限循环。

RequestId 需要为确定性预留：

```text
BehaviorRuntimeId = BehaviorStartRequest 携带
BehaviorRequestId = BehaviorRuntimeId + LocalSequence
```

`SimulationTick` 可以作为排序 / 调试字段，但不作为唯一性核心。不要用随机数、GUID 或 Unity Entity.Index 做长期稳定 id。

## 核心结论

行为运行时按下面的主线工作：

```text
Runtime / Request
-> Resolver
-> Claim Arbitration
-> Consequence Resolve
-> Plan Arbitration
-> Commit
-> Result Lifecycle
-> Runtime 按配置继续或跳转
```

`RequestDeclaration`、Resolver declaration / count reset、`ClaimMapping` 和 `TagPolicy` 都是这条主线里的内部 stage 或 adapter。它们可以用 system group 表达 DOTS 顺序，但不能变成新的行为入口、事实来源或并行主层。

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

## GA Program 控制流边界

行为控制语句属于 `Behavior Program Runtime`，不是额外层，也不是 AI / 行为树默认模型。

它要解决的是 GA-like 技能 / 行为程序收到 `BehaviorResult` 后下一步走哪里：

```text
BehaviorResult
-> BehaviorResultResolveSystem 匹配等待中的 runtime
-> runtime 记录 LastResult
-> BehaviorProgramRuntimeAdvanceSystem 按 ResultTransition 更新 StepIndex
-> runtime 继续、等待、结束或失败
```

控制流不放在下面这些阶段：

```text
Resolver：只解析 target / scope / group / cache 候选
Claim Arbitration：只裁决资源锁 winner / loser
Behavior Consequence Resolve：只求解 request 在世界中的后果
Commit：只写权威事实并把 request 标记为 terminal，最终 result 由 request-result lifecycle 统一产出；Trace 另行设计
Presentation：只读事实和 cue
```

第一版控制语句不做通用 AI，不做 selector / decorator / blackboard，不做字符串脚本解释器。推荐只做 Burst-friendly 的纯数据 step / transition：

```text
BehaviorStep
  Op = WaitTicks / EmitRequestAndWait / BranchOnLastResult / Jump / Finish / Fail
  DefaultNextStepIndex
  RequestTypeId
  Priority
  Params

BehaviorLastResult
  RequestId
  ResultKind
  ReasonId
  Tick

BehaviorResultTransition
  FromStepIndex
  ResultKind
  ReasonMatchMode = Exact / Any
  ReasonId
  NextStepIndex
```

`BehaviorLastResult` 是 `BehaviorRuntimeEntity` 上的 runtime-local latest request answer register。它只属于发起 request 的 runtime，不是 owner / world entity 上的事实，不提供给其他 runtime 共享读取，也不是多历史 result slot。下一次 matching request result 会覆盖旧值；`BranchOnLastResult` 读取它但不清除它。

`ReasonId` 是运行时分支主键，`FixedString Reason` 只作为调试 / Trace 文本。any reason 必须由显式 `ReasonMatchMode = Any` 表达，不能继续让 `ReasonId = 0` 同时承担 `None` 和 wildcard。这样新增 GA 行为时，流程组合优先来自配置或后续编辑器生成的数据；只有新增世界后果、resolver、claim 或 commit 规则时才需要新增 C# 系统。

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

2. Behavior Program Runtime Foundation
   定义 GA-like 技能 / 行为程序运行时、运行栈、配置推进策略、确定性 RequestId 和 request/result yield-resume。

3. Behavior Request / Result Lifecycle
   定义请求结果的 consumed / stale / cleanup 生命周期，避免 Result 长期堆积。

3.5. Behavior Service Stage Boundary
   行为服务主链只保留 Runtime / Request、Resolver、Claim Arbitration、Consequence Resolve、Plan Arbitration、Commit、Result Lifecycle 七个主阶段。Request declaration 属于 Runtime / Request 内部 stage；Resolver declaration / count reset 属于 Resolver 内部校验；Claim mapping 属于 Claim Arbitration 内部 candidate build；Tag policy 属于 Runtime / Request 的 request gate / execution policy。

4. Behavior Propagation Resolver v0
   直接消费 `BehaviorRequest`，把 Actor / Target 按显式 strategy marker / Body scope marker / EdgeFilter marker 解析到 resolver candidate。第一版支持 TargetScopedBody 和 IncidentEdgeScopedBody，不解析 Grid 目标，不做 claim / arbitration / motion。

5. Claim Candidate
   根据解析结果列出 ActionSlot / MotionSlot / RotationSlot / CurrentGridCell 等执行资源锁候选。目标格、写事实、MoveTarget 等已求解后果冲突不在 Claim 里最终表达，必须通过 Consequence Plan conflict key 进入 Plan Arbitration。

6. Claim Arbitration v0
   对候选 claim 做确定性裁决，输出 AcceptedIntent 或 RejectedResult。

7. Behavior Tag Gate / Interrupt Policy
   定义 granted / blocked-by / interrupt-by / removed tag 策略边界。第一版只读策略和 observed tag 视图，不写权威 GameplayTag，不实现完整 effect。

8. Rigid Move Consequence Resolve v0
   只做 RigidBodyScopeTag 的离散格位移后果求解，不做 push / rebound / rope，不新增独立 Motion 层。v0 后果计划 envelope 由 `BehaviorConsequencePlan` / `BehaviorGridDisplacementEffect` / `BehaviorPlanConflictKey` 表达，Plan Arbitration 只按显式 conflict key 仲裁，不从 effect、行为类型或 ECS query 顺序猜冲突。

9. Commit v0
   只有 Commit 写 GridPosition，并通过 BehaviorRequestTerminal 接入 request-result lifecycle 产出最终 BehaviorResult；Trace / tick delta 后续单独切片。

10. Result 回链
   BehaviorResult(RequestId) 回到 runtime，默认下一次 BehaviorVm tick 继续。

11. GA Result Branch / Program Control Flow
   在 Behavior Program Runtime 内增加 LastResult、BranchOnLastResult / Jump 和 ResultTransition，使行为可以用配置表达 success / blocked / rejected / failed 分支。该能力不是独立后果求解层，不让 resolver / claim / commit 承载行为分支。

12. Ready Tick Push Request Chain v1
   在 rigid move 闭环稳定后，优先扩展分 tick request 连锁式 push。Move / Push 命中可推动 blocker 时创建后续 ready tick 的 PushRequest；后续 request 重新经过 Resolver / Claim / Consequence Resolve / Plan Arbitration / Commit。第一版不做同 tick 原子推整条链。
   当前实现路径见 `docs/Path/Service/Behavior/move-push-business-path.md`，该路径不新增行为入口、不新增 Motion 层，也不让 source request 等待 downstream request 成败。

13. Strategy / Tree / AI Adapter
   先用配置驱动技能程序，最后再接行为树、AI selector、编译器或调用栈扩展。
```

Move / Push 的第一版业务语义以 `docs/Goal/Service/Behavior/move-push-business-goal.md` 为准：先做分 tick request 连锁，不把整条 push 链塞进一个 plan，也不让 source request 默认等待 downstream request 成败。

核心边界：

```text
Runtime 管执行进度、运行栈、等待和恢复
Request 表达技能 / 行为程序对外的 yield
Resolver 找对象、条件和作用域 candidate
Arbitration 后续决定能不能尝试
Effect / 行为后果求解 / Commit 后续决定后果并写事实
Result 回 runtime，Program Runtime 根据配置决定继续、跳转、失败或结束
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
tick wait
same-tick continuation
strategy 注册
resolver / branch
rigid 位移 / push
仲裁 / 行为后果求解 / Commit
完整 VM
```

### Behavior Request / Result Lifecycle 最小切片

当前 lifecycle 层只收敛 request-result 的结束、消费和清理语义：

```text
上游 resolver / claim / arbitration / commit 只标记 BehaviorRequestTerminal
BehaviorRequestResultLifecycleSystem 统一把 terminal request 转成 BehaviorResult
BehaviorResultResolveSystem 只消费 matching、未消费且 ReadyTick 已到的 result
BehaviorRequestResultCleanupSystem 只清理已消费的 request / result
```

同一个 tick 新产生的 request 即使立刻产出 result，也不能在同一 tick 递归唤醒同一个 runtime 再跑下一轮 VM 推进。cleanup 只处理生命周期状态，不写 Domain 权威事实，不创建 transient event。

## 行为运行时

行为运行时建议是单独 entity，不直接塞进业务 entity。

Runtime Kernel v0 只需要最小字段：

```text
Owner
State
WaitRequest
```

后续 Program Runtime 再逐步扩展：

```text
Owner
Anchor
RuntimeId
BehaviorDefinitionRef
BehaviorStackFrame buffer
BehaviorRequestSequence
State
WaitRequest
WaitTick
InterruptMask
```

Program Runtime Foundation 第一版已落地的边界是：

```text
BehaviorStartRequest 携带 RuntimeId 和 Definition
BehaviorDefinition 使用 ECS entity + BehaviorStep buffer
BehaviorRuntime entity 保存 stack、request sequence 和等待状态
BehaviorStep 支持 SameTick / NextTick / WaitTicks / WaitRequest / Finish / Fail
BehaviorRequestId 使用 RuntimeId + LocalSequence
Result resume 按配置决定同 tick 继续或下一 tick
Interrupt 只影响 runtime 状态，不取消外部请求
```

`Owner` 表示这个运行时属于谁。

`Anchor` 表示这个运行时跟随哪个世界实体或 tile 的生命周期 / 空间锚点。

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

`WaitingForTick` 已进入 Program Runtime Foundation，用于配置步骤的 NextTick / WaitTicks 以及 Result 恢复后的 next tick continuation。

## 行为请求

请求是行为对世界说：

```text
我想做什么。
```

请求对外保持统一接口，不按主动请求和后果请求拆类型。

`BehaviorRequest` 是行为层唯一稳定入口。Runtime、AI、玩家输入、测试 bootstrap 和未来网络输入都应先落成同一套 request envelope，再由 `RequestTypeId` 对应配置决定 target 选择、resolver strategy、scope / group / cache、claim 资源、执行策略和后续规则求解。

当前实现已经把 priority 从 legacy `Payload` 中拆出：`BehaviorRequest.Priority` / `BehaviorStep.Priority` 是 claim mapping 和 arbitration 使用的优先级来源；`Payload` 只作为 legacy / Param0 占位，不再承担 grid displacement 方向，等待后续配置表参数系统接入。

当前 Behavior Service 阶段用 `BehaviorRuntimeRequestDeclarationSystemGroup` 表达 Runtime / Request 内部 declaration stage，用 `BehaviorClaimCandidateBuildSystemGroup` 表达 Claim Arbitration 内部 candidate build stage。Runtime 只创建 request envelope，不直接依赖 resolver strategy、scope 或 claim mapper 的具体类型。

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

`BehaviorResult` 只表示某个 `BehaviorRequest` 的最终回链结果。Resolver 成功、claim candidate 生成或 claim arbitration accepted 都不是最终成功结果；只有 terminal failure、Commit 成功或具体规则系统确认失败后，才能产生最终 result。

`BehaviorResult` 不决定行为程序下一步。它只陈述世界对 request 的最终回答；下一步如何处理这个回答属于 Program Runtime 控制流。例如 `Blocked` 可以让某个 GA 进入 `PushRequest` 分支，也可以让另一个 GA 直接失败。该差异必须由 `BehaviorDefinition` / `BehaviorResultTransition` 或等价配置表达，不能写入 Move resolve、resolver、claim 或 commit。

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

这里的“分支”指单个 runtime 等待一个 request result 后，按 `BehaviorLastResult` / `BehaviorResultTransition` 跳转到下一个 step。它不是 WaitAny / WaitAll，也不是并行子行为。

`BehaviorLastResult` 是 runtime 本地最近一次 request 回答寄存器，不是一次性 event。它会保留到下一次 matching result 覆盖，因此同一条行为链可以在多个后续 step 中继续读取该结果；配置作者必须把它当作“最近 request 回答”，不能当作命名历史结果或世界事实。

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
未到 ReadyTick 的 Result 不恢复 runtime
被消费的 Result 需要打上 BehaviorResultConsumed
kernel 不写 GridPosition / TreeChild / GraphEdge / BodyMember / PendingDestroy
```

GA Result Branch / Program Control Flow 的 DoD：

```text
控制流属于 Behavior Program Runtime，不新增独立行为入口或后果求解层
BehaviorResultResolveSystem 匹配 result 后能记录 BehaviorLastResult 或等价数据
BehaviorLastResult 是 runtime-local latest request answer register，只能由 matching request result 写入，只被同一 runtime 的 Program Runtime 读取
Program Runtime 能按 ResultKind / ReasonMatchMode / ReasonId 选择 NextStepIndex
未匹配 transition 能走 default next 或明确失败策略
非 Succeeded result 不再只能固定让 runtime Failed，而是由配置决定失败、跳转或结束
BranchOnLastResult / Jump 受 runtime 级和 world 级 step budget 约束
transition 不能跳出当前 BehaviorDefinition 的 step 范围
旧 result 不能污染新的 request wait 和 LastResult
运行时分支主键使用数字 id 和显式 Exact / Any 匹配模式，不依赖 FixedString 文本匹配，也不把 ReasonId=0 隐式当 wildcard
控制流不写 GridPosition / TreeChild / GraphEdge / BodyMember / PendingDestroy / GameplayTag
```

Behavior Request / Result Lifecycle 的 DoD：

```text
terminal request 统一转换为最终 BehaviorResult
resolver / claim / arbitration / commit 只标记 terminal，不各自直接恢复 runtime
已有成功结果时 lifecycle 不重复创建 result
同 tick 新 request 产生的 result 不递归唤醒同一个 runtime
cleanup 只清理已消费的 request / result
cleanup 不恢复 runtime，不写 Domain 权威事实，不调用 TransientEventWriter
```

Behavior Propagation Resolver v0 的 DoD：

```text
BehaviorRequest 是 resolver 唯一输入，不再需要 BehaviorPropagationResolveRequest
BehaviorRequest 记录 RequestId / Runtime / Owner / Anchor / Actor / Target / RequestTypeId / CreatedTick
resolver strategy 使用 BehaviorResolveWithTargetScopedBody / BehaviorResolveWithIncidentEdgeScopedBody marker
Body scope 使用 BehaviorResolveScope<TScope>，不使用 behavior scope enum
TargetScopedBody 能把 Target 解析到选中 Body<TScope> 和成员
IncidentEdgeScopedBody 能沿选中 EdgeFilter marker 的 GraphIncidentEdge 做一跳候选解析
缺失 strategy 或多个互斥 strategy 确定性失败，不回退默认传播
Scope 与 EdgeFilter 分离
成功解析只在原 BehaviorRequest 上输出 resolver candidate，不创建额外 output entity，也不创建 BehaviorResult
失败解析只在原 BehaviorRequest 上输出 terminal resolve result，不创建 BehaviorResult
无 BehaviorVm flag 时不处理 BehaviorRequest
resolver 不写 GridPosition / TreeChild / GraphEdge / BodyMember / BodyDirtyTag<TScope> / PendingDestroy / DestroyRequest
resolver 不调用 TransientEventWriter 或 EntityLifecycle.TryRequestDestroy
```

Rigid Move Consequence Resolve v0 的 DoD：

```text
只消费已经获得 BehaviorAcceptedClaimIntent 的 BehaviorRequest
只读取 BehaviorResolvedBody / BehaviorResolvedMember、GridPosition 和 GridSpatialIndex blocker 快照
目标 cell 被外部 blocker 占用时只写 BehaviorRequestTerminal(Blocked, ConsequenceBlocked)
自身旧格不算 blocker
目标 cell 可用时生成一个 BehaviorConsequencePlan(Proposed)
每个 member 生成一个 BehaviorGridDisplacementEffect
每个 effect 生成 WriteGridPosition / OccupyGridCell / MoveTarget 三类 BehaviorPlanConflictKey
Plan Arbitration 只读取 BehaviorPlanConflictKey、priority、stable sort、request id 和 plan id
Plan Arbitration 只标记 plan accepted / rejected，不写 GridPosition，不创建 BehaviorResult
同 request 多 plan、同 WriteGridPosition、同 OccupyGridCell 或同 MoveTarget 冲突都能确定性选择 winner
Consequence Resolve / Plan Arbitration 不写 TreeChild / GraphEdge / BodyMember / PendingDestroy / GameplayTag，也不创建 transient event
```

## 自动测试范围

使用 Unity TestFramework，优先 EditMode。

建议测试：

```text
BehaviorRuntime_StartsInRunningState
BehaviorRuntime_MatchingResultResumesWaitingRuntime
BehaviorRuntime_DifferentResultIsIgnored
BehaviorRuntime_FailedResultRecordsLastResultAndResumesWaitingRuntime
BehaviorRuntime_RejectedResultRecordsLastResultAndResumesWaitingRuntime
BehaviorRuntime_BlockedResultRecordsLastResultAndResumesWaitingRuntime
BehaviorRuntime_TerminalStateIgnoresStaleResult
BehaviorRuntime_ResultWaitsWithoutBehaviorVmFlag
BehaviorRuntime_NotReadyResultWaitsForNextAuthorizedTick
BehaviorRuntime_DoesNotWriteWorldFactsDirectly
BehaviorProgramRuntime_StackLivesOnRuntimeEntity
BehaviorProgramRuntime_OwnerCanHaveMultipleRuntimeStacks
BehaviorProgramRuntime_SameTickStepContinuesWithinBudget
BehaviorProgramRuntime_NextTickStepStopsCurrentTick
BehaviorProgramRuntime_BudgetStopsInfiniteContinuation
BehaviorProgramRuntime_WaitTicksUsesSimulationTick
BehaviorProgramRuntime_RuntimeIdUsesStartRequestValue
BehaviorProgramRuntime_RequestIdUsesRuntimeLocalSequence
BehaviorProgramRuntime_RequestStepCreatesRequestAndWaits
BehaviorProgramRuntime_ResultResumeCanSameTickContinueWhenConfigured
BehaviorProgramRuntime_ResultResumeWaitsWhenStrategyRequiresNextTick
BehaviorProgramRuntime_SameTickLifecycleResultDoesNotRecursiveResume
BehaviorProgramRuntime_ResultResolveRecordsMatchingLastResult
BehaviorProgramRuntime_NonSucceededResultCanReturnToProgramBranch
BehaviorProgramRuntime_SucceededResultBranchesToConfiguredStep
BehaviorProgramRuntime_BlockedResultBranchesToFallbackStep
BehaviorProgramRuntime_RejectedResultBranchesToRecoveryStep
BehaviorProgramRuntime_BranchMatchesExactReasonBeforeAnyReason
BehaviorProgramRuntime_UnmatchedBranchUsesConfiguredDefaultTarget
BehaviorProgramRuntime_MissingLastResultFailsBranchByDefault
BehaviorProgramRuntime_OutOfRangeBranchTargetFailsSafely
BehaviorProgramRuntime_JumpUpdatesOnlyCurrentStackFrameStepIndex
BehaviorProgramRuntime_BranchLoopIsRuntimeBudgetBounded
BehaviorProgramRuntime_JumpLoopIsWorldBudgetBounded
BehaviorProgramRuntime_NonmatchingResultDoesNotPolluteNewRequestWait
BehaviorProgramRuntime_BranchAndJumpDoNotWriteWorldFactsDirectly
BehaviorProgramRuntime_InterruptSetsInterrupted
BehaviorProgramRuntime_DoesNotWriteWorldFactsDirectly
BehaviorRequestLifecycle_TerminalFailureEmitsFinalResult
BehaviorRequestLifecycle_CommitFailureEmitsFailedResult
BehaviorRequestLifecycle_ExistingSuccessfulResultSuppressesDuplicate
BehaviorRequestLifecycle_CleansOnlyAfterResultIsConsumed
BehaviorRequestLifecycle_ConsumedResultDoesNotRepeat
BehaviorRequestLifecycle_WaitsWithoutBehaviorVmFlag
BehaviorRequestLifecycle_DoesNotWriteWorldFactsDirectly
BehaviorPropagationResolver_TargetScopedBody_ResolvesRigidBody
BehaviorPropagationResolver_TargetScopedBody_RejectsMissingTarget
BehaviorPropagationResolver_TargetScopedBody_RejectsWrongScope
BehaviorPropagationResolver_IncidentEdgeScopedBody_UsesSelectedHardEdgeFilter
BehaviorPropagationResolver_IncidentEdgeScopedBody_IgnoresUnselectedEdgeFilter
BehaviorPropagationResolver_IncidentEdgeScopedBody_OnlyResolvesOneHop
BehaviorPropagationResolver_ConsumesBehaviorRequestDirectly
BehaviorPropagationResolver_SeparateResolveRequestIsNotConsumed
BehaviorPropagationResolver_MissingStrategyFailsDeterministically
BehaviorPropagationResolver_AmbiguousStrategyFailsDeterministically
BehaviorPropagationResolver_MissingScopeFailsDeterministically
BehaviorPropagationResolver_WaitsWithoutBehaviorVmFlag
BehaviorPropagationResolver_DoesNotWriteWorldFactsDirectly
BehaviorTagPolicy_VocabularyBuffersStaySeparate
BehaviorTagPolicy_DefinitionPolicyCopiesToRuntimeAndRequest
BehaviorTagPolicy_BlockedTagMarksRequestTerminalBeforeResolver
BehaviorTagPolicy_BlockedRequestUsesRequestResultLifecycle
BehaviorTagPolicy_InterruptTagDrivesControlRequest
BehaviorTagPolicy_RemovedTagIsRecordedOnly
BehaviorTagPolicy_GrantedTagDoesNotWriteAuthoritativeFacts
BehaviorTagPolicy_DoesNotWriteWorldFactsDirectly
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

Behavior Request / Result Lifecycle 的手动验证：

```text
1. 创建一个 WaitingForRequest runtime，等待 RequestId = 1。
2. 创建同 RequestId 的 BehaviorRequest，并添加 BehaviorRequestTerminal(ResolverFailed / Rejected)。
3. 推进 BehaviorVm tick，确认生成 BehaviorResult，但同 tick 新 request 的 ReadyTick 不允许递归恢复 runtime。
4. 下一次 BehaviorVm tick 确认 matching result 只恢复或失败一次，并标记 BehaviorResultConsumed。
5. 推进 Cleanup tick，确认已消费 result 和对应 terminal request 被清理；未消费 result 不被提前清理。
6. 确认 lifecycle / cleanup 不写 GridPosition / TreeChild / GraphEdge / BodyMember / PendingDestroy，也不创建 transient event。
```

Behavior Propagation Resolver v0 的手动验证：

```text
1. 运行 Unity EditMode 测试 BehaviorPropagationResolverTests。
2. 创建 Target 所属的 Body<RigidBodyScopeTag>，创建带 `BehaviorRequest`、`BehaviorResolveWithTargetScopedBody`、`BehaviorResolveScope<RigidBodyScopeTag>` 的 request entity，推进 BehaviorVm tick，确认同一个 request 上输出候选 Body 和成员。
3. 创建 origin / candidate、GraphEdge + HardEdgeTag、GraphIncidentEdge，创建带 `BehaviorResolveWithIncidentEdgeScopedBody` 和 `BehaviorResolveEdgeFilter<HardEdgeTag>` 的 request entity，推进 BehaviorVm tick，确认同一个 request 上输出一跳候选和命中 edge。
4. 将 tick flag 改为 Cleanup，确认 BehaviorRequest 保留且不产生 BehaviorResolveResult / BehaviorResult。
5. 提交缺失 strategy、多个互斥 strategy、缺失 scope 或缺失 Target 的 request，确认失败只写 terminal BehaviorResolveResult，不创建 BehaviorResult。
6. 确认 resolver 不写 Domain 权威事实，也不创建 transient event。
```

Behavior Tag Gate / Interrupt Policy 的手动验证：

```text
1. 运行 Unity EditMode 测试 BehaviorTagPolicyTests。
2. 创建带 `BehaviorGrantedTag`、`BehaviorBlockedByTag`、`BehaviorInterruptByTag`、`BehaviorRemovedTag` 的 BehaviorDefinition。
3. 通过 BehaviorStartRequest 创建 runtime，确认 definition policy 被复制到 runtime。
4. 让 runtime 执行 WaitRequest step，确认 policy 被复制到 BehaviorRequest。
5. 在 owner / actor / target 上添加 matching `BehaviorTagPolicyObservedTag`，推进 BehaviorVm tick。
6. 确认 blocked request 只写 `BehaviorRequestTerminal(TagBlocked)`，由 request-result lifecycle 统一创建 BehaviorResult。
7. 在 runtime / owner / anchor 上添加 matching interrupt observed tag，推进 BehaviorVm tick。
8. 确认 interrupt policy 只创建 `BehaviorControlRequest(Interrupt)`，最终由 `BehaviorControlRequestSystem` 把 runtime 置为 Interrupted。
9. 确认 granted / removed tag 只作为策略记录存在，不直接写 GameplayTag、GridPosition、TreeChild、GraphEdge、BodyMember、PendingDestroy 或 transient event。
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
行为树 / selector / decorator / if 条件求解
claim / arbitration branch
rigid 位移 / push
仲裁 / 行为后果求解 / Commit
WaitAll / WaitAny
完整 GameplayTag / GameplayEffect
完整 BehaviorExecutionPolicy
网络预测和回滚实现
热更加载格式
可视化调试器
```

注意：上面的“行为树 / selector / decorator / if 条件求解”不包含 GA Program v1 的 `BranchOnLastResult` / `Jump`。后者是技能流程所需的最小结果跳转能力，仍属于 Behavior Program Runtime；前者是更高层 AI / 泛型树表达。

## 语义待校准

```text
Payload 当前只是 legacy / Param0 占位，不能长期同时承担方向、目标或技能参数；priority 已拆到明确字段，grid displacement 方向已改为显式 `BehaviorGridDisplacementInput`。
ResultContinuationDelayTicks 当前已从 step advance enum 拆出：0 表示 result 被消费后同 tick 恢复，N 表示 currentTick + N 再恢复。它不是 action cost，不是 result ReadyTick，也不影响 Commit 写事实时间。
BehaviorVm tick flag 当前覆盖整个 Behavior Service 阶段，后续可考虑改名或拆更精确阶段。
BehaviorPropagationResolver 当前不是通用多跳传播遍历；如果后续不做 propagation traversal，应单独 change 改成更准确的 target resolver 命名。
BehaviorResolveScope<TScope> 当前实现绑定 Body scope；长期语义应覆盖预定义 group / cache 和自定义 resolver 解析。
BehaviorTagPolicy 当前只定义 granted / blocked-by / interrupt-by / removed tag 策略和最小 observed tag 视图；后续仍应以 BehaviorExecutionPolicy 扩展能否启动、能否继续、能否发 request、打断窗口、打断优先级和旧 request 取消策略。
Motion Resolve 如果不作为独立层存在，后续文档与代码应统一称为 Behavior Consequence Resolve、Rule Resolve 或具体 Move / Push / Damage rule。
Reason 当前保留 FixedString 调试文本；GA 分支热路径使用数字化 ReasonId 和显式 ReasonMatchMode，避免运行时依赖字符串匹配，也避免 ReasonId=0 同时表示 None 与 wildcard。
```

# Behavior VM Runtime 路径

## 目的

Behavior VM Runtime 是行为执行进度层。

它解决：

```text
行为不是每 tick 从头重跑
跨 tick 行为可以保存进度
行为可以等待世界结果后继续
行为可以被打断
行为请求和世界结果可以回链
```

当前只记录目标路径和边界，尚未实现运行时代码。

当前最近的实现切片是 `Behavior Runtime Kernel v0`，它不是完整 VM，也不生成行为请求。v0 只证明：

```text
BehaviorRuntime WaitingForRequest(RequestId)
-> BehaviorResult(RequestId)
-> TickPipelineEvent.Flags 包含 BehaviorVm
-> runtime 离开 WaitingForRequest
```

RequestId 分配、BehaviorRequest / MoveRequest、Resolver、Claim Arbitration、Motion Resolve、Commit、same-tick continuation 和完整 VM 都是后续独立切片。

## 当前代码路径

```text
无
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：行为运行时需要 SimulationTick 判断主动推进阶段、等待 tick、超时和结果回链。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：行为运行时未来通过 EntityLifecycle 判断实体可操作性和提交删除请求，不直接写 PendingDestroy / DestroyRequest。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：行为运行时未来的 Result / Trace 事件应复用 TransientEventWriter，不新增 EventBus 或事件树分发路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：行为运行时产生的请求需要声明 Body scope / edge tag filter，并由 Relation Graph resolver 按意图解析传播对象和边界。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：行为运行时未来的 push / force / move intent 应显式解析到 `Body<TScope>`；单个可作用实体和组合体都通过 BodyMember 统一处理。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：行为运行时计划通过 TreeChild / Tree root 解析结构目标和边界。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：行为运行时未来提交 Tree / Graph / Body source 变更时必须通过 Relation Protocol，不直接写 Relation 底层 request、dirty tag 或权威事实。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：后续 Behavior / Resolver 需要复用同一组 `BehaviorPresentation*View` 和 `Presentation*Cue` 输入契约；Presentation 第一版也允许测试手动创建这些输入。

## 分阶段计划组件

### Runtime Kernel v0

```text
BehaviorRuntime
BehaviorRuntimeState
BehaviorWaitRequest
BehaviorRequestId
BehaviorResult
```

v0 状态只需要：

```text
Running
WaitingForRequest
Finished
Failed
Interrupted
```

### 后续扩展组件

```text
BehaviorWaitTick
BehaviorRequestMeta
BehaviorPresentationNodeView
BehaviorPresentationRelationView
BehaviorPresentationBodyView<TScope>
```

`BehaviorWaitTick`、`BehaviorRequestMeta`、presentation view / cue emission 和完整 VM 状态不属于 runtime kernel v0。

## 分阶段计划流程

### Runtime Kernel v0

```text
BehaviorRuntime WaitingForRequest(RequestId)
-> BehaviorResult(RequestId, ResultKind)
-> TickPipelineEvent.Flags 包含 BehaviorVm
-> Result 匹配 RequestId
-> Succeeded 使 runtime 恢复 Running
-> Failed / Rejected / Blocked 使 runtime 进入 Failed
```

```text
BehaviorResult(RequestId != waiting RequestId)
-> runtime 继续 WaitingForRequest
```

```text
Finished / Failed / Interrupted runtime
-> 忽略旧 BehaviorResult
```

### 后续完整行为流程

```text
BehaviorRuntime Running
-> 后续行为推进层产生 BehaviorRequest / MoveRequest
-> 后续 Request Protocol 分配 RequestId
-> runtime 记录等待 RequestId
-> 世界规则系统处理请求并产生 BehaviorResult
-> Runtime Kernel 匹配 Result
-> 后续行为推进层决定是否继续、分支、结束或派生新行为
```

## 表现输入边界

`BehaviorPresentation*View` 和 `Presentation*Cue` 是 Behavior 到 Presentation 的稳定输入契约。Presentation 第一版可以由 EditMode 测试手动创建这些输入；后续 Service / Behavior 侧负责把可表现、可调试的行为视图整理成同一组 presentation view / cue：

```text
GridPosition / Tree / GraphEdge / Body<TScope> / BodyMember / behavior result
-> BehaviorPresentationEmissionSystem
-> BehaviorPresentationNodeView
-> BehaviorPresentationRelationView
-> BehaviorPresentationBodyView<TScope>
```

```text
domain transient event / behavior result
-> BehaviorPresentationCueBridgeSystem
-> PresentationDisplacementCue
-> PresentationDestroyingCue
-> PresentationDestroyedCue
```

Presentation 只消费这些 view / cue 和 prefab catalog，不直接读取 Tree / Graph / Body<TScope> 做 resolver。真实 `BehaviorPresentationEmissionSystem` 和 `BehaviorPresentationCueBridgeSystem` 不属于表现层第一版 materialization 实现。

## 设计边界

行为运行时可以写：

```text
行为状态
等待请求
```

后续完整 VM 运行时还可以写：

```text
当前步骤
调用栈
局部变量
等待 tick
```

行为运行时不直接写：

```text
GridPosition
Health
TreeChild
GraphEdge
HardEdgeTag
RopeEdgeTag
BodyMember
Body lifecycle
BodySourceTag<TScope>
BodyDirtyTag<TScope>
PendingDestroy
DestroyRequest
TransientEventWriter
```

后续行为运行时和表现发射可以读取 Tree / Graph / Body<TScope> 视图来组织行为语义和调试表现，但 Presentation 不能绕过行为侧直接解释这些 Domain 视图。

权威事实由对应提交系统写入。
未来行为运行时需要判断实体是否可操作或提交删除时，只调用底层 EntityLifecycle，不直接读取 PendingDestroy 或创建 DestroyRequest。
未来行为运行时需要产出 Result / Trace 时，只调用底层 TransientEventWriter 创建瞬时事件，不新增独立事件分发路径。

行为运行时决定意图，但不直接写最终事实：

```text
BehaviorRequest.Actor / Target 表示行为入口
Target 可以是 entity / tree node / body / edge
BehaviorRequest.Intent 表示行为意图
PlayerControlTag 后续只把玩家 8 向输入转换成同一种 request
push / force / move 通过 resolver 解析到 Relation Body
Relation Graph propagation 仍保留 edge tag / data component 过滤条件
Resolver 输出 claim / plan 的候选对象或候选事实写入
仲裁、求解和提交系统决定最终事实变化
```

Runtime Kernel v0 还不决定意图，也不生成请求。它只处理已存在的等待状态和 `BehaviorResult` 的相关性。

如果行为侧需要改变 Relation 结构或 source 声明，只能提交 Relation Protocol CRUD：

```text
RelationCrud.Attach / Detach / MoveSubtree / DestroySubtree
RelationCrud.CreateEdge / RetagEdge / DestroyEdge
RelationCrud.DeclareBodySource<TScope> / RevokeBodySource<TScope>
```

行为层的统一入口是 request / intent；需要作用到世界时解析到 Body。

未来行为请求必须显式声明要消费的 Body scope，并读取 Domain 已提供的 scoped Body 视图：

```text
ResolveBody<TScope>(target)
```

`TScope` 是行为作用最小单元语义，例如 `RigidBodyScopeTag`、`HealthBodyScopeTag`。这些类型由行为需求提出，但落在 Domain 公共 Body scope 契约中；Behavior 消费它们，不让 Domain Body lifecycle 依赖 Behavior 程序集。当前 `HealthBodyScopeTag` 只证明泛型并行 Body 视图和 `HealthEdgeTag` 传播，Behavior 后续不能把它当作已经实现 Health commit。

## Tick 边界

```text
TickPipelineEvent.Flags 包含 BehaviorVm 时，runtime kernel v0 才可以处理 BehaviorResult 恢复。
后续行为推进层只有在 TickPipelineEvent.Flags 包含 BehaviorVm 时，才可以主动推进行为步骤。
TickPipelineEvent.Flags 包含 AdvanceSimulation 时，SimulationTick.Value 才会前进。
Cleanup-only / PassiveSimulation 管线不让行为运行时主动多思考一次。
额外模拟步只处理已有请求、规则后果、提交和结果。
```

请求接口保持统一，不按主动请求和后果请求拆类型。

Runtime Kernel v0 不定义 same-tick continuation。Result 匹配只恢复 runtime 状态；是否同 tick 继续推进、是否产生新行为、是否分支，由后续行为推进层通过独立 OpenSpec 定义。

## 当前问题

```text
尚未实现 BehaviorRuntime 组件
尚未实现 BehaviorWaitRequest
尚未实现 BehaviorResult
尚未实现 Result 匹配恢复系统
尚未实现 BehaviorVm flag 下的 runtime 恢复授权
尚未实现终态 runtime 忽略旧 Result
尚未实现 RequestId 分配；该能力属于后续 Behavior Request Protocol
尚未实现 BehaviorRequest / MoveRequest 生成
尚未定义行为上下文读取接口
尚未定义 `Body<TScope>` resolver 与请求字段；Domain 当前只提供 materialized scoped Body 视图
尚未定义 same-tick continuation / tick wait / strategy 注册
```

## 下一步

```text
1. 实现 Runtime Kernel v0：BehaviorRuntime / BehaviorRuntimeState / BehaviorWaitRequest / BehaviorResult。
2. 实现 BehaviorVm tick 授权下的 Result 匹配恢复系统。
3. 测试 matching Result 恢复 WaitingForRequest runtime。
4. 测试不同 RequestId Result 被忽略。
5. 测试 Finished / Failed / Interrupted 终态 runtime 忽略旧 Result。
6. 后续独立 OpenSpec 再做 Behavior Request Protocol 和 RequestId 分配。
7. 再后续独立 OpenSpec 做 Rigid Target Resolver、Claim Arbitration、Rigid Motion Resolve 和 Commit。
```

## 测试清单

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

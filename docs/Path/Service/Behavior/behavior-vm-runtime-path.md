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

## 当前代码路径

```text
无
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：行为运行时需要 SimulationTick 判断主动推进阶段、等待 tick、超时和结果回链。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：行为运行时未来通过 EntityLifecycle 判断实体可操作性和提交删除请求，不直接写 PendingDestroy / DestroyRequest。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：行为运行时未来的 Result / Trace 事件应复用 TransientEventWriter，不新增 EventBus 或事件树分发路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：行为运行时产生的请求需要声明 Scope / edge tag filter，并由 Relation Graph resolver 按意图解析传播对象和边界。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Body\body-path.md：行为运行时未来的 push / force / move intent 应解析到 Relation Body；单个可作用实体和组合刚体都通过 BodyMember 统一处理。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Subject\subject-displacement-path.md：SubjectDisplacementRequest / Result 是迁移前旧组件命名，后续应迁移为 BodyMember 位移 request / result。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：行为运行时计划通过 TreeChild / Tree root 解析结构目标和边界。

## 被谁依赖

- 无

## 当前计划组件

```text
BehaviorRuntime
BehaviorRuntimeState
BehaviorWaitRequest
BehaviorWaitTick
BehaviorRequestMeta
BehaviorResult
```

## 当前计划流程

```text
BehaviorRuntime Running
-> 推进行为步骤
-> 产生 MoveRequest / DamageRequest / CastRequest
-> 记录等待 RequestId
-> 进入 Waiting
-> 世界规则系统处理请求并产生 Result
-> Result 带 RequestId 回链
-> BehaviorRuntime 收到匹配结果
-> 恢复 Running 或进入 Finished / Failed / Interrupted
```

## 设计边界

行为运行时可以写：

```text
行为状态
当前步骤
调用栈
局部变量
等待请求
等待 tick
```

行为运行时不直接写：

```text
GridPosition
Health
TreeChild
RelationEdge
HardRelationTag
RopeRelationTag
BodyMember
Body lifecycle
PendingDestroy
DestroyRequest
TransientEventWriter
SubjectDisplacementResult
```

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

`Subject` 不能扩张成独立领域层。行为层的统一入口是 request / intent；需要作用到世界时解析到 Body。

## Tick 边界

```text
TickPipelineEvent.Flags 包含 BehaviorVm 时，行为运行时才可以主动推进行为步骤。
TickPipelineEvent.Flags 包含 AdvanceSimulation 时，SimulationTick.Value 才会前进。
Cleanup-only / PassiveSimulation 管线不让行为运行时主动多思考一次。
额外模拟步只处理已有请求、规则后果、提交和结果。
```

请求接口保持统一，不按主动请求和后果请求拆类型。

## 当前问题

```text
尚未实现 BehaviorRuntime 组件
尚未实现 RequestId 分配
尚未实现 Result 回链
尚未定义行为上下文读取接口
尚未定义打断后旧结果处理规则
BehaviorVm flag 已作为 tick 契约预留，但尚未接入实际运行时系统
```

## 下一步

```text
1. 先实现最小 BehaviorRuntime 状态组件
2. 实现 RequestId / Result 回链组件
3. 用一个测试行为验证等待 MoveResult 后继续执行
4. 增加 Interrupted 状态和旧结果忽略测试
5. 再考虑数据化指令和调用栈
```

## 测试清单

```text
BehaviorRuntime_RequestMovesToWaitingState
BehaviorRuntime_ResultWithMatchingRequestResumesExecution
BehaviorRuntime_ResultWithDifferentRequestIsIgnored
BehaviorRuntime_FailedResultResumesExecution
BehaviorRuntime_InterruptedStopsExecution
BehaviorRuntime_StaleResultAfterInterruptIsIgnored
BehaviorRuntime_OnlyAdvancesActiveBehaviorPhase
```

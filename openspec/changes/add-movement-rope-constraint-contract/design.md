## Context

当前基线已经确认：

```text
GE -> OwnedGameplayTag / modifier view
Relation Protocol -> GraphCreateRequest / GraphDestroyRequest
Graph lifecycle -> GraphEdge + edge tag authority
Movement producer -> BehaviorMovementContribution
RopeConstraint -> correction BehaviorMovementContribution
Movement Reducer -> Solve -> Plan -> Arbitration -> Commit -> Result
Presentation bridge -> Presentation view
Presentation materialization -> ECS presentation entity
```

本 change 不新增第二套 Ability、Motion、Relation、Presentation 或 EventBus。绳子要沿用现有四层边界：GE 只给能力视图，Relation Graph 只持有连接事实，RopeConstraint 只做 Movement module，Presentation 只读 view / cue。

## Goals

- 把 Ropeable、rope edge、rope solver、rope visualization 和 RWE debug entry 串成一个可实现的一期链路。
- 支持整数格绳长配置：`RestLengthCells`、`MaxLengthCells` 和 `SolverBudget`。
- 保持 RopeConstraint 不写 `GridPosition`、`GraphEdge`、`BehaviorConsequencePlan`、`BehaviorResult` 或 Presentation state。
- 保持 GE 不遍历 rope graph、不计算距离、不产生 movement contribution。
- 保持 RWE 只作为 Editor / Development Build debug 入口，并通过 GE apply/remove request、Relation Protocol、TickPipeline 和 Presentation view 使用正式路径。
- 明确墙阻挡、多绳冲突、cycle / budget 超限、非 Ropeable endpoint 等边界的失败策略。

## Non-Goals

- 不实现连续物理绳、弹性、摆动、旋转、斜向 correction 或力学张力。
- 不实现断绳；`Breakable` 仅可作为静态配置占位，不能触发 Relation Graph lifecycle。
- 不新增 `RopeRequest`、私有 TickPipeline、私有 Commit、私有 Result lifecycle、EventBus 或 hidden queue。
- 不让 RWE 直接写 `OwnedGameplayTag`、`ActiveGameplayEffect`、`GraphEdge`、`RopeEdgeTag`、`GridPosition` 移动结果或 Presentation authority state。
- 不让 Presentation 直接扫描 Relation Graph 来生成表现；必须经 bridge 投影成 view。

## Decisions

### Decision: 绳边事实属于 Relation Graph

绳子连接事实使用：

```text
GraphEdge
+ RopeEdgeTag
+ RopeEdgeDefinitionRef(optional, approved edge metadata)
```

`GraphEdge + RopeEdgeTag` 是权威连接事实。`RopeEdgeDefinitionRef` 只引用静态定义，不携带当前距离、方向、blocker、winner、correction 或求解状态。

创建、删除和 retag 必须通过 Relation Protocol command / request，由 Graph lifecycle 写入最终事实。RopeConstraint、GE、Presentation 和 RWE UI 都不能直接写 edge authority facts。

### Decision: RopeDefinition 是静态配置，不是运行时状态

一期静态定义包含：

```text
RopeDefinitionId
RestLengthCells
MaxLengthCells
SolverBudget
Breakable(false/true placeholder)
VisualStyleId
RequiredEndpointTag = Ropeable
```

`RestLengthCells` 和 `MaxLengthCells` 必须是整数格，且 `0 <= RestLengthCells <= MaxLengthCells`。一期使用 `MaxLengthCells` 作为不可伸长上限；`RestLengthCells` 可用于展示或后续 slack 语义，但不引入弹性。

如果某条 rope edge 没有 definition ref，系统使用批准的默认 RopeDefinition。默认定义可以是 `MaxLengthCells = 1`，保持现有相邻绳基线。

### Decision: Ropeable 来自 GE granted tag

正式能力来源是：

```text
GameplayEffectApplyRequest
-> ActiveGameplayEffect
-> OwnedGameplayTag(Ropeable)
-> RopeCapabilityQuery / GameplayTagViewQuery
-> RopeConstraint read-only
```

`RopeableTag` 这类兼容组件只能作为迁移或测试夹具，不能成为正式配置来源。RWE 的 Apply / Remove Ropeable 操作必须创建 GE apply / remove request，并请求 ActiveGameplay tick。

### Decision: 非 Ropeable endpoint 可以存在边，但求解会阻塞

Relation Protocol 可以创建合法 endpoint 之间的 `RopeEdgeTag`，不把 GE 能力检查塞进 Graph lifecycle。

RopeConstraint 求解时，如果任一 endpoint 缺少 required endpoint tag、不可移动或不可用，而相关 proposed movement 会违反 `MaxLengthCells`，相关移动集合必须 blocked / unresolved。RWE 为了调试体验应在创建 rope edge 时拒绝缺少 Ropeable 的选中对象，或先引导用户 Apply Ropeable GE；这只是 debug UX，不改变正式 Relation 权威规则。

### Decision: RopeConstraint 只产生 Movement correction

RopeConstraint 的接入点保持：

```text
current tick BehaviorMovementContribution snapshot
-> RopeConstraint collect / decide / apply
-> rope correction BehaviorMovementContribution
-> Movement Contribution Reducer
```

RopeConstraint 不创建 final plan。它必须把 correction 与 root movement request / causality 关联，让 Movement Reducer、Movement Solve、Plan Arbitration、Commit 和 Result Lifecycle 继续负责最终成功、失败和权威事实写入。

### Decision: 相关 rope 移动必须原子化

一期语义是不可伸长约束，而不是“能动多少动多少”。因此 A 拉 B、B 拉 C 或多分支 rope correction 必须按相关移动集合处理：

```text
全部 required correction 可求解且下游 plan 可提交 -> 一起成功
任一 required correction blocked / conflict / budget exceeded -> 相关 root request unresolved 或 blocked
```

如果墙或静态障碍阻挡 required correction，下游 Movement Solve / Plan 必须让相关 request 失败或 blocked，不能只提交 A 的移动而把 B / C 留在原地。

### Decision: 多绳冲突先在 RopeConstraint 内归约

RopeConstraint 先按 endpoint 聚合同 tick correction：

```text
同 endpoint 同方向 -> 合并为一个 correction contribution
同 endpoint 反向 / 垂直 / 不兼容 -> unresolved
```

最终 `GridPosition` 写冲突仍交给 Plan Arbitration。RopeConstraint 不按 ECS query order 选 winner。

### Decision: cycle 和复杂拓扑使用固定预算

RopeConstraint 必须有 `SolverBudget`，并维护 visited / propagation snapshot 或等价有界策略。cycle、分支或拓扑无法稳定时输出 unresolved / terminal / Trace，不继续无限处理，也不写部分 correction。

### Decision: 可视化经 Presentation bridge

正式 rope 可视化路径：

```text
GraphEdge + RopeEdgeTag + RopeDefinitionRef + endpoint GridPosition
-> Rope presentation bridge
-> BehaviorPresentationRelationView 或 approved rope relation view
-> Presentation materialization
```

bridge 可以读取 Domain / Service facts，因为它是被批准的投影系统；Presentation materialization 只读 presentation view / prefab catalog，不直接读 `GraphEdge` 或 `GridPosition`。

RWE 可以额外画 Editor / Development Build debug overlay，但 overlay 只能读 snapshot，不写权威事实。

## Risks / Trade-offs

- 风险：把 RopeDefinitionRef 做成 Relation Graph 运行时状态。
  - 缓解：edge 只保存 definition id，所有长度 / style / required tag 来自静态定义；不保存 current distance / blocker / winner。
- 风险：RWE 为了方便直接写 GE / Graph。
  - 缓解：spec 要求 RWE Apply / Remove Ropeable 走 GE request，Create / Delete rope edge 走 Relation Protocol。
- 风险：Presentation 为了画线直接读 Graph。
  - 缓解：新增 bridge 投影，materialization 仍只读 view。
- 风险：链式 rope 的完全求解复杂度过高。
  - 缓解：一期只做整数格不可伸长、cardinal correction、固定预算和 deterministic unresolved。

## Open Questions

- `RopeEdgeDefinitionRef` 的最终命名可以在实现时按现有 Graph metadata 命名风格调整，但语义必须保持“静态定义引用，不是运行时求解状态”。
- `Breakable` 一期是否完全不落 C# 字段，还是落静态配置占位字段但不被 runtime 读取；推荐落配置占位并在测试中确认不会触发 destroy。

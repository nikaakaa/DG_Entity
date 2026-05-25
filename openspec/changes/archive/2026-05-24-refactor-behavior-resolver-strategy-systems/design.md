## Context

`add-behavior-propagation-resolver` 已把 resolver 输入收口到 `BehaviorRequest`，并用 ECS marker 表达 strategy、scope 和 edge filter。当前实现的问题不是边界方向，而是实现形态：

```text
BehaviorPropagationResolverSystem
-> 判断所有 strategy marker
-> 判断所有 scope marker
-> 判断所有 edge filter marker
-> 执行 TargetScopedBody
-> 执行 IncidentEdgeScopedBody
-> 写 resolver output
```

这种结构会让每次新增策略、scope 或 edge filter 都修改同一个类，违反“对修改关闭、对扩展开放”的方向。它还会隐藏多 scope 声明的语义：当前代码按固定顺序优先某个 scope，而不是明确失败或明确支持多 scope。

## Goals / Non-Goals

Goals:

- 保留 `BehaviorRequest` 作为唯一 resolver 输入。
- 保留 strategy / scope / edge filter 的 ECS marker 方向。
- 将具体 resolver strategy 拆成独立 system，新增策略时新增 system。
- 将 output 写入逻辑集中到公共 helper，避免每个 strategy 重复维护 buffer 去重和 terminal 状态。
- 将声明校验从具体策略中拆出，保证缺失或冲突声明有确定性结果。
- 明确当前 v1 仍只支持已批准 scope / edge filter 闭包，不做动态 registry。

Non-Goals:

- 不新增玩法请求入口。
- 不新增 `BehaviorResolverStrategy` enum、`BehaviorResolverScope` enum 或 edge enum。
- 不新增反射式 scope registry、运行时 strategy registry 或事件总线。
- 不实现多跳 traversal。
- 不实现 Claim、Arbitration、Motion Resolve 或 Commit。
- 不实现 request-result lifecycle。

## Decisions

### Decision: Strategy 拆成独立 system

每个具体 resolver strategy 应有自己的 system 或 concrete 闭包 system。第一版目标结构：

```text
BehaviorResolveDeclarationValidationSystem

TargetScopedBodyResolverSystem<TScope>
RigidTargetScopedBodyResolverSystem
HealthTargetScopedBodyResolverSystem

IncidentEdgeScopedBodyResolverSystem<TScope, TEdgeTag>
RigidHardIncidentEdgeScopedBodyResolverSystem
HealthHealthIncidentEdgeScopedBodyResolverSystem

BehaviorResolverOutput
BehaviorResolverBodyLookup
BehaviorResolverEdgeFilter
```

实际命名可以按现有目录和 Unity ECS 约束微调，但边界必须保持：新增策略新增 system，不把策略分支继续堆回一个中心 `BehaviorPropagationResolverSystem`。

### Decision: 中心系统只做编排或移除

如果保留 `BehaviorPropagationResolverSystem`，它只能负责公共门槛或声明校验，不得继续包含具体 strategy 分支。也可以改名为声明校验 system，并让 concrete strategy systems 自己查询符合条件的 request。

### Decision: Output helper 是唯一写 resolver output 的入口

公共 helper 负责：

```text
EnsureOutputBuffers
SetResolveResult
AddBody
AddMembers
AddEdge
```

具体 strategy 只负责读 Relation public facts 并调用 helper 输出候选。helper 仍只写 request entity 上的 resolver 结果和候选 buffer，不创建 `BehaviorResult`，不写 Domain 权威事实。

### Decision: Scope 冲突必须确定性失败

同一个 request 如果声明多个互斥 `BehaviorResolveScope<TScope>`，本 change 不应按硬编码顺序选一个 scope。它必须输出确定性失败状态，例如 `AmbiguousScope`，或者在 design 中明确当前实现支持多 scope 并定义聚合语义。

本 change 默认采用确定性失败，因为当前 resolver 候选语义仍是“一个 request 选择一个明确 scope 视图”。多 scope 聚合应后续单独建模。

### Decision: 扩展通过显式 concrete system，不通过动态 registry

为了避免未批准的分裂路径，本 change 不引入运行时 registry 或反射扫描。新增 scope / edge filter 时，仍需要新增明确 concrete system 和泛型组件注册：

```text
RegisterGenericComponentType(typeof(BehaviorResolveScope<NewScopeTag>))
RegisterGenericComponentType(typeof(BehaviorResolveEdgeFilter<NewEdgeTag>))
NewScopeTargetScopedBodyResolverSystem
NewScopeNewEdgeIncidentEdgeScopedBodyResolverSystem
```

这不是完全零修改，但它把修改限制在新增类型和新增 system 上，不需要改旧策略 system 的内部判断。

### Decision: 本 change 接受声明校验白名单作为过渡，不声明完全 OCP

本 change 的目标是把具体求解逻辑从中心 resolver 拆出，而不是一次性解决所有声明注册问题。当前声明校验仍会显式识别已批准的 strategy marker、scope marker 和 edge filter marker。这个方案的收益是实现简单、可审计、不引入动态 registry；代价是新增 scope / edge filter 时仍可能需要修改声明校验白名单。

因此，本 change 完成后只能声称：

```text
旧 strategy system 不再承载新增策略分支
resolver output 由 helper 统一维护
已知 scope 冲突会确定性失败
```

不能声称：

```text
新增任意 scope 完全不修改既有代码
新增任意 edge filter 完全不修改既有代码
多 scope request 已被支持
多 edge filter request 已有聚合语义
```

后续如果要继续逼近对修改关闭，应优先设计声明描述符或编译期注册表，但不能通过运行时反射扫描或事件总线绕过当前 OpenSpec / Path 审批。

### Decision: 暂不支持多 scope / 多 edge filter 聚合

同一 request 同时声明多个互斥 scope 时，本 change 输出 `AmbiguousScope`。这是拒绝语义，不是多 group 作用语义。需要同时作用多个 scope 的行为，必须后续单独设计候选聚合模型，例如 composite resolve request、candidate set policy 或批量 resolver output；不能由上层偷偷拆成多个 GA 来绕过 request 生命周期。

同一 request 同时声明多个 edge filter 时，本 change 尚未定义明确语义。当前第一版只要求 incident edge strategy 至少有一个 edge filter，并由 concrete strategy system 处理自己匹配的 `BehaviorResolveEdgeFilter<TEdgeTag>`。后续应明确以下三选一：

```text
多个 edge filter 是冲突并确定性失败
多个 edge filter 是 union
多个 edge filter 是 intersection
```

在语义被批准前，不应依赖多 edge filter 的当前行为。

### Decision: Body lookup 仍是临时 lookup，不是长期性能方案

`BehaviorResolverBodyLookup.FindScopedBody<TScope>` 当前通过 `BodyTag<TScope>` + `BodyMember` 全表扫描查找 member 所属 body。这可以验证 resolver 语义，但不是长期性能方案。规模扩大后应由 Body / Relation 派生层提供只读索引，例如：

```text
member -> body
member -> scoped body
```

如果同一个 member 被加入多个同 scope body，当前 lookup 返回第一个匹配项，缺少确定性冲突处理。后续需要在 Body 层保证唯一性，或者让 resolver 明确输出 `AmbiguousScopeBody` 一类失败状态。

### Decision: 后续需要 resolver strategy system group

当前通过 `UpdateAfter` / `UpdateBefore` 约束 declaration validation、concrete strategy systems 和 request-result lifecycle 的相对顺序。这个方案在策略数量少时可用，但新增 strategy 时容易漏配。

后续应引入独立分组：

```text
BehaviorResolverDeclarationSystem
-> BehaviorResolverStrategySystemGroup
-> BehaviorRequestResultLifecycleSystem
```

新增 strategy 只加入 `BehaviorResolverStrategySystemGroup`，不再让中心 declaration system 直接引用 concrete strategy 类型。

## Risks / Trade-offs

- Trade-off: concrete system 数量会增加。收益是 strategy 边界清晰，新增策略不会继续扩大中心类。
- Trade-off: 不做动态 registry 会保留少量显式注册成本。收益是可审计、可测试，不绕过当前 OpenSpec / Path 体系。
- Risk: 多个 strategy system 可能同时处理同一个 request。Mitigation: 先由声明校验 system 标记冲突；strategy system 查询必须排除已有 `BehaviorResolveResult`，并要求自己的 marker 组合唯一。
- Risk: output helper 变成隐式写入口。Mitigation: helper 只允许写 resolver output 组件，EditMode 测试覆盖它不写 Domain facts、`BehaviorResult`、destroy 或 transient event。
- Risk: 声明校验白名单仍会成为新增 scope / edge filter 的修改点。Mitigation: 本 change 把它记录为过渡限制，并要求后续 proposal 设计编译期声明描述或分组机制。
- Risk: body lookup 全表扫描在实体数量增长后会成为性能热点。Mitigation: 当前只作为 resolver 语义验证路径，后续应迁移到 Body / Relation 派生索引。
- Risk: 手动调用系统的测试可能无法发现 Unity group 排序漏配。Mitigation: 后续补充真实 group 顺序测试或引入 resolver strategy group。

## Migration Plan

1. 提取 resolver output helper。
2. 提取 scoped body lookup helper。
3. 提取 edge filter helper 或 concrete edge filter 判断。
4. 增加 declaration validation system，处理缺失 strategy、互斥 strategy、缺失 scope、互斥 scope。
5. 将 TargetScopedBody 拆成 concrete system。
6. 将 IncidentEdgeScopedBody 拆成 concrete system。
7. 移除或收窄原 `BehaviorPropagationResolverSystem` 的具体策略分支。
8. 更新 EditMode 测试，证明新增策略扩展不需要修改旧策略 system。
9. 更新 Path 文档和手动验证步骤。

## Open Questions

- `AmbiguousScope` 是否需要新增为 `BehaviorResolveStatus`，还是复用现有 `MissingScope` 不足以表达冲突。
- concrete system 是否用泛型基类加空子类，还是直接写显式 concrete system；实现时应以 Unity 编译和测试稳定性为准。

## Context

当前代码里已经存在：

```text
BehaviorProgramRuntimeAdvanceSystem
-> 创建 BehaviorRequest
-> runtime 等待 BehaviorResult

BehaviorPropagationResolverSystem
-> 消费 BehaviorPropagationResolveRequest
-> 创建 BehaviorPropagationResolveResult
-> 失败时直接创建 BehaviorResult
```

这个链路的问题不是 resolver 本身，而是输入边界分裂了。行为最开始产生的就是 `BehaviorRequest`，所以 resolver 不应该要求另一个 request 类型来表达同一件事。

## Goals / Non-Goals

Goals:

- `BehaviorRequest` 作为 resolver 的唯一输入 envelope。
- `BehaviorRequest` 直接携带 `Actor` 和 `Target`。
- 请求类型使用稳定 ID，避免每种玩法请求改 enum。
- Resolver strategy 使用 ECS marker / tag 声明，避免 strategy enum。
- Resolver scope 使用 Domain 已存在的 `TScope` tag / generic scope marker，避免 scope enum。
- Edge filter 继续使用 ECS marker，例如 `BehaviorResolveEdgeFilter<HardEdgeTag>`。
- Resolver 只追加 resolve result / candidate，不写最终 `BehaviorResult`。
- Resolver 不写权威事实，不销毁 Domain entity，不调用 Relation CRUD。

Non-Goals:

- 不实现 Claim candidate。
- 不实现 Claim arbitration。
- 不实现 request cleanup / result cleanup。
- 不实现 tag gate / interruption。
- 不实现 motion plan / push / rebound / commit。
- 不引入 runtime registry、反射式 scope registry 或新的事件总线。

## Decisions

### Decision: BehaviorRequest 是 resolver 输入

请求层对外只保留一个入口：

```text
BehaviorRequest
  RequestId
  Runtime
  Owner / Anchor
  Actor / Target
  RequestTypeId
  CreatedTick
  Priority / Payload
  strategy marker
  scope marker
  edge filter marker
```

`Owner / Anchor` 继续表达 runtime 归属和空间锚点。`Actor / Target` 表达这次行为真正由谁发起、尝试作用到谁。它们不是新的 Domain 层。

### Decision: RequestTypeId 不是 enum

玩法请求类型会快速增长，例如 move、push、damage、interact、attach、detach。用 enum 会导致每次新增行为都修改公共组件定义，也会把配置生成、mod 和未来网络协议绑死到 C# enum。

第一版使用稳定数值 ID 表达请求类型。具体 ID 分配可以先由测试常量和配置生成负责，但不得使用 Unity `Entity.Index`、随机数或 GUID 作为长期请求类型。

### Decision: Strategy 用 ECS marker / tag

Resolver strategy 是“怎么解析这个 request”，不是请求本身的种类。

第一版保留两个 strategy marker：

```text
TargetScopedBody
IncidentEdgeScopedBody
```

缺失 strategy 或同一个 request 同时声明多个互斥 strategy 时，resolver 必须输出确定性失败状态，而不是回退到默认传播。

### Decision: Scope 不再建 enum

Scope 已经由 Domain Body 模型定义，例如：

```text
BodyTag<RigidBodyScopeTag>
BodyTag<HealthBodyScopeTag>
```

Resolver 只选择这些已批准的 Domain scope，不再维护 `BehaviorResolverScope`。如果后续新增 scope，应该先在 Domain / Body 侧通过 OpenSpec 定义事实和 lifecycle，再让 resolver 读取。

### Decision: Resolver 输出挂回原 request

Resolver 成功后，输出应跟着同一个 request 走到后续层：

```text
BehaviorRequest
+ BehaviorResolveResult
+ DynamicBuffer<BehaviorResolvedBody>
+ DynamicBuffer<BehaviorResolvedMember>
+ DynamicBuffer<BehaviorResolvedEdge>
```

这样 Claim、Arbitration、Result lifecycle 都可以围绕同一个 request entity 追加状态，不需要通过中间 output entity 再反查原始 request。

### Decision: Resolver 失败不直接发 BehaviorResult

失败解析说明 request 已经没有后续候选，但最终 result 发射属于 request-result lifecycle 层。Resolver 只标记 terminal 原因：

```text
MissingTarget
MissingScopeBody
NoCandidate
UnknownStrategy
AmbiguousStrategy
MissingScope
```

统一发 result 可以避免每一层各自创建 `BehaviorResult`，也避免 result cleanup 规则散落。

## Risks / Trade-offs

- Trade-off: `BehaviorRequest` 会变胖。收益是入口统一，代价是 request envelope 要承载更多 metadata。第一版只加 Actor、Target、RequestTypeId 和 resolver marker，不把 motion plan、tag policy 或 claim 决策塞进去。
- Trade-off: strategy 用 ECS marker 后，查询会比 enum switch 更分散。收益是符合 ECS 组合语义，也能避免每次新增 strategy 改共享 enum。
- Trade-off: scope 不用 enum 会要求 resolver 对已批准 scope 写 concrete 路径或生成注册。第一版只支持明确列出的 scope，不做动态 registry。
- Risk: 同一个 request 上状态太多会变成“万能 entity”。Mitigation: 每层只追加本层结果组件，后续 cleanup 层统一销毁 request。

## Migration Plan

1. 给 `BehaviorRequest` 增加 Actor、Target、RequestTypeId 和必要的优先级字段。
2. 删除 `BehaviorPropagationResolveRequest` 输入路径。
3. 删除 `BehaviorResolverStrategy` enum，改为 strategy marker。
4. 删除 `BehaviorResolverScope` enum，改为基于 Domain `TScope` 的 marker / concrete resolver 路径。
5. 保留并收窄 `BehaviorResolveEdgeFilter<TEdgeTag>`。
6. 修改 resolver system，使它只处理到期且未解析的 `BehaviorRequest`。
7. 修改 resolver output，使结果和候选挂在原 request entity 上。
8. 修改失败路径，使 resolver 只标记 terminal，不创建 `BehaviorResult`。
9. 更新 EditMode 测试和 Path 文档。

## Open Questions

- 第一版 `RequestTypeId` 的底层类型建议用 `ulong`，但如果现有配置生成已有 ID 类型，可以实现时对齐现有类型。

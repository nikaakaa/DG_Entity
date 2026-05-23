## Context

Relation 当前由三个已实现模块组成：

```text
Tree = Boundary
Graph = Propagation
Body = Action Unit
```

现有模块的底层 ECS component 已经能工作，但对外接口散落：

```text
Tree request / fact / event
Graph request / fact / edge tag / incident index
Body source tag / scope tag / body fact / event
```

行为层马上要接入，如果直接读取和写入这些底层 component，Behavior / Resolver / Effect 会很快变成第二个 Relation 解释层。这个 change 只收口外部协议，不重写底层事实来源。

## Goals / Non-Goals

Goals:

- 定义 Relation 对外 CRUD 协议，让外部提交 Relation 变更时只走门面或等价 command helper。
- 定义 Relation 对外 Query 协议，让外部读取 Tree / Graph / Body 时知道哪些是 read-only fact，哪些是 internal detail。
- Relation Protocol 的实现位置限定在 `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/*/Domain/Relation` 下，避免在 Relation 之外新增并行入口。
- 让 Body source 声明从“外部直接加 `BodySourceTag<TScope>`”收口为“外部提交 declare / revoke command，Relation 内部写底层 tag”。
- 对外 CRUD 使用泛型统一接口表达 scope 和 edge semantic，不把 concrete helper 作为主协议。
- 保持现有 Tree / Graph / Body lifecycle 的权威事实来源不变。
- 用 EditMode 测试锁住协议层不会绕过 TickPipeline、EntityLifecycle 或现有 lifecycle system。

Non-Goals:

- 不实现 Behavior Resolver。
- 不实现 Gameplay Request、Claim Arbitration、Motion Resolve 或 Commit。
- 不新增 runtime scope registry、反射注册、EventBus 或独立缓存管线。
- 不把 Graph edge tag 改成 enum / bitmask。
- 不让 Relation Protocol 直接写 `TreeChild`、`GraphEdge`、`BodyMember`、`PendingDestroy` 或 transient event。
- 不在本 change 中完成 Presentation materialization。

## Decisions

### Decision: Relation Protocol 是门面协议，不是新权威路径

Relation Protocol 对外提供 CRUD / Query 入口，但底层权威仍由现有系统维护：

```text
Relation Protocol command
-> Tree / Graph / Body source request
-> TickPipeline 授权
-> Tree / Graph / Body lifecycle system
-> 权威事实
```

Protocol 本身不直接写最终事实。

Alternatives considered:

- 让外部继续直接创建底层 request 和 tag：短期简单，但会把 edge tag、Body source 和 dirty 细节扩散到行为层。
- 用 C# interface 统一所有 ECS tag：ECS query 仍然必须按具体 component type 查询，interface 不能真正隐藏 `HardEdgeTag`、`HealthEdgeTag` 等具体类型。
- 用 enum / bitmask 表达 edge semantic：与当前 Graph 设计冲突，会损失 ECS 组合 tag 的可扩展性。

### Decision: CRUD command 是外部写入口，底层 component 是 ECS 协议

外部代码应该调用：

```text
RelationCrud.Attach(parent, child)
RelationCrud.CreateEdge(a, b).WithEdgeTag<HardEdgeTag>()
RelationCrud.DeclareBodySource<RigidBodyScopeTag>(entity)
RelationCrud.RevokeBodySource<RigidBodyScopeTag>(entity)
```

底层可以继续落地为：

```text
TreeAttachRequest
GraphCreateRequest + HardEdgeTag
BodySourceDeclareRequest<TScope>
BodySourceTag<TScope>
BodyDirtyTag<TScope>
```

其中 `BodyDirtyTag<TScope>` 只能由 Relation 内部系统写。

### Decision: 泛型统一接口是主协议

Relation CRUD 第一版对外暴露泛型统一接口：

```text
DeclareBodySource<TScope>(entity)
RevokeBodySource<TScope>(entity)
CreateEdge(a, b).WithEdgeTag<TEdgeTag>()
RetagEdge(edge).WithEdgeTag<TEdgeTag>()
```

Concrete helper 只能作为内部测试辅助或未来可选 convenience，不作为主要外部协议。泛型参数必须落在 Relation 已批准的 scope / edge semantic 类型集合内；本 change 不引入 runtime scope registry 或任意外部 tag 注册。

Graph retag command 表达“目标 edge semantic 全量集合”。也就是说，`RetagEdge(edge).WithEdgeTag<HardEdgeTag>()` 的结果应让目标 edge 只保留该 retag command 声明的 Relation edge semantic 集合，而不是增量追加未知 tag。

### Decision: Query 协议公开 read-only fact，不公开实现系统

允许外部读取：

```text
TreeFirstChild / TreeChild
GraphEdge + edge semantic tag
GraphIncidentEdge
BodyTag / BodyTag<TScope> / BodyMember
Tree / Body lifecycle transient event
```

禁止外部依赖：

```text
TreeDirtyTag
BodyDirtyTag<TScope>
ScopedBody* generic core systems
GraphIncidentIndexBuildSystem
TransientEventWriter
EntityLifecycle.TryRequestDestroy
```

`GraphIncidentEdge` 是只读派生索引，不是关系权威事实。

## Risks / Trade-offs

- Risk: 门面 helper 如果直接写最终事实，会形成新权威路径。
  Mitigation: spec 和测试要求 CRUD 只创建请求或 source command，不写 `TreeChild`、`GraphEdge`、`BodyMember`。

- Risk: Body source declare / revoke 增加一层 request，测试需要从直接加 tag 迁移。
  Mitigation: 分步骤迁移，先保留底层 tag 作为内部事实，再让外部测试和未来行为层改走 CRUD。

- Risk: 过早实现泛型 query / resolver 可能膨胀。
  Mitigation: 本 change 只定义 read-only fact 访问边界，不实现行为 resolver。

## Migration Plan

1. 在 Relation 目录下新增 Relation Protocol 组件 / helper 和最小 CRUD 门面。
2. 为 Body source 新增 declare / revoke request 和 scope command system。
3. 用现有 Graph / Tree lifecycle request 作为底层落地，不改权威事实系统。
4. 迁移 Relation 相关 EditMode 测试中“外部直接写 BodySourceTag<TScope>”的用例到协议 helper；保留少量底层系统测试覆盖内部事实。
5. 更新 Path 文档，明确外部写入口和内部实现细节。

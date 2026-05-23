## Context

当前 Relation 域正在收敛为三个长期模块：

```text
Graph = 关系边事实
Tree = 结构归属事实
Body = 行为作用单位事实 / 常用缓存
```

Graph 的边已经是权威事实，不需要再在 Graph 模块内部表达派生缓存。当前代码存在两类混淆：

```text
1. Graph 权威事实仍叫 GraphEdge / GraphCreateRequest 等，名字没有体现 Graph 模块。
2. Graph 文件夹下出现旧 `RelationGroup` 泛型缓存系统，容易让 Graph 承担派生缓存职责。
```

本 change 只处理 Graph 边界和命名，不实现新的缓存系统或 Resolver。

## Goals / Non-Goals

Goals:

- 让 Graph 模块只维护权威边事实、edge tag、edge lifecycle 和 incident index。
- 让 Graph 类型名去掉上层统称 `Relation`，直接表达 Graph 语义。
- 让 Graph 组件和请求移动到 `Relation/Graph` 文件夹。
- 明确 Graph 不拥有旧 `RelationGroup` 缓存；Body / Tree 可读取 Graph facts 维护自己的事实或缓存。
- 让 Body / Tree / 后续 Resolver 通过明确 Graph API 名字读取边事实。

Non-Goals:

- 不实现 Tree 泛型缓存。
- 不实现行为 Runtime Resolver / Scope。
- 不新增新的派生缓存基础设施。
- 不改变 EntityLifecycle、TickPipeline、TransientEventWriter 的契约。
- 不改变 Body 的业务目标语义，只更新它读取 Graph facts 的命名。

## Decisions

### Decision: Graph 使用短命名作为模块内公共 API

采用以下命名：

```text
GraphEdge -> GraphEdge
GraphIncidentEdge -> GraphIncidentEdge

GraphCreateRequest -> GraphCreateRequest
GraphRetagRequest -> GraphRetagRequest
GraphDestroyRequest -> GraphDestroyRequest

GraphLifecycleSystem -> GraphLifecycleSystem
GraphIncidentIndexBuildSystem -> GraphIncidentIndexBuildSystem
```

理由：代码路径已经位于 `Relation/Graph`，类型名不需要重复上层 `RelationGraph`。`GraphEdge` 比 `GraphEdge` 更准确表达“图的权威边”。

### Decision: Edge tag 以 edge 语义命名

采用以下命名：

```text
StructureEdgeTag -> StructureEdgeTag
HardEdgeTag -> HardEdgeTag
HealthEdgeTag -> HealthEdgeTag
RopeEdgeTag -> RopeEdgeTag
CircuitEdgeTag -> CircuitEdgeTag
ContactEdgeTag -> ContactEdgeTag
DeleteBoundaryEdgeTag -> DeleteBoundaryEdgeTag
```

理由：这些 tag 挂在 edge entity 上，是 Graph 权威边事实的一部分，不是 Graph 自身 tag，也不是 Body / Tree tag。`HealthEdgeTag` 保留为 edge 业务事实。

### Decision: Graph 不承载派生缓存系统

Graph 模块允许的长期系统：

```text
GraphLifecycleSystem
GraphIncidentIndexBuildSystem
```

Graph 不放以下职责：

```text
Body lifecycle
Tree subtree cache
runtime behavior resolver
```

旧 `RelationGroup` 概念不再作为长期模块保留。后续常用缓存应归属到具体模块，例如 Body 或 Tree。

### Decision: Body 依赖 Graph，Graph 不依赖 Body

Body 可以读取：

```text
GraphEdge + HardEdgeTag
GraphIncidentEdge
```

Graph lifecycle 不应承担 Body lifecycle 语义。若实现中需要从 hard edge create / retag 标记 Body dirty，应由 Body 模块系统消费 Graph 变化或请求结果后写 `BodyDirtyTag`，而不是由 Graph 模块直接表达 Body 语义。

## Risks / Trade-offs

- 风险：这是一次大面积 rename，测试和文档引用较多。
  - 缓解：只做 Graph API rename 和文件夹收敛，不同时改变 Body reconcile 算法或 Tree lifecycle。
- 风险：与 `refactor-relation-group-projection` 现有方向冲突。
  - 缓解：本 change 明确长期没有 group 概念；实现时取消该 change 并移除对应旧代码。
- 风险：`Relation` 作为上层域名仍存在。
  - 缓解：仅去掉 Graph 类型名中的上层统称，不移动 Body / Tree 出 Relation 域。

## Migration Plan

1. 建立 Graph 组件和请求文件夹结构。
2. 重命名 Graph 组件、请求、edge tag 和系统类型。
3. 更新 Body、测试和文档引用。
4. 移除 Graph 模块内旧 `RelationGroup` 缓存责任。
5. 运行 Graph / Body 相关 EditMode 测试和全量 EditMode 测试。
6. 更新 Path 文档和 OpenSpec specs。

## Resolved Questions

- `refactor-relation-group-projection` 直接取消，并移除对应旧 `RelationGroup` 泛型缓存代码。
- `HealthEdgeTag` 保留为 Graph edge 上的权威业务事实，不随旧 `RelationGroup` 测试移除。

# 关系图架构目标

## 目标

建立一套用于行为传播、力传播、连接传播、电路传播和外部关系清理的关系图模型。

这套模型要解决：

```text
行为不被固定绑定到组合体树递归
推动、力、硬连接、绳子、接触、电路可以按图传播
组合体树只负责强归属、删除边界和保存边界
图遍历结果可以被 Body、Tree 或后续 Resolver 读取
删除结构边界时能发现并清理跨边界关系
```

## 核心结论

关系系统按三层理解：

```text
Tree = Boundary
Graph = Propagation
Body = Action Unit
```

含义：

```text
Tree 表达强归属、删除边界、保存边界
Graph 表达行为传播、力传播、硬连接、绳子、电路、接触
Body 表达行为、传力、push、位移面对的作用单位
```

Graph 是最底层权威边事实，不保留长期 Group 概念。需要缓存时由具体模块承担，例如 Body 维护 HardBody，Tree 后续维护 subtree cache。

## Body 与行为边界

行为请求可以从 entity、tree node、body 或 edge 发起。push、force、move 等需要作用到世界的请求，最终应解析到 Body。

```text
单个 pushable entity -> SingleEntityBody
HardEdgeTag 连通结构 -> HardBody
跨树传力 -> 沿 Relation Graph 传播到相邻 Body
局部部件行为 -> 通过 BodyMember / Tree / GraphEdge 查回细节
```

不是：

```text
所有行为默认从 Subject 自动升级成 group 行为
单体 entity 和组合刚体在传递层走两套路径
Tree 父子递归默认吞掉行为传播规则
Graph 模块自己维护 Body 或派生 cache
```

Body 不替代 Tree ownership，不替代 GraphEdge 连接事实。它是由结构和关系事实维护出来的作用单位。

## 权威事实

关系图的第一性事实是 edge entity：

```text
GraphEdge(A, B)
业务 edge tag / data component
```

当前最小组件：

```csharp
public struct GraphEdge : IComponentData
{
    public Entity A;
    public Entity B;
}

public struct GraphIncidentEdge : IBufferElementData
{
    public Entity Edge;
}
```

当前业务 edge tags：

```text
StructureEdgeTag
HardEdgeTag
HealthEdgeTag
RopeEdgeTag
CircuitEdgeTag
ContactEdgeTag
DeleteBoundaryEdgeTag
```

同一条 edge 可以挂多个业务 edge components。不同业务如果需要方向、长度、电阻、绳长、接触法线等数据，应定义自己的 edge data component，不使用共享 enum / bitmask。

## 生命周期与索引

Graph 生命周期只处理三类请求：

```text
GraphCreateRequest
GraphRetagRequest
GraphDestroyRequest
```

Graph create / retag 只写 edge entity 上的 `GraphEdge` 和 edge tags。Graph destroy 通过 `EntityLifecycle.TryRequestDestroy` 进入 Deferred Destroy。

Graph incident index 是 endpoint 上的派生索引：

```text
GraphIncidentEdge(Edge)
```

索引只从当前可用 GraphEdge 重建，跳过 PendingDestroy edge 和不可用 endpoint。索引用于让消费者查邻接边，不是新的权威事实。

## DoD

```text
GraphEdge 可以表达连接事实
具体业务语义由 edge entity 上的 tag / data component 表达
同一条 edge 可以带多个业务 edge components
可以创建和删除 graph edge
可以修改已有 graph edge 的业务 edge tags
自环 GraphCreateRequest 会被消费但不创建 edge
删除 graph edge 通过 Deferred Destroy 延迟提交
PendingDestroy edge 不进入普通 incident index
可以为 endpoint 建 GraphIncidentEdge index
Graph 不写 Body、Tree 或旧 group cache 事实
Tree membership 不会自动生成 GraphEdge
Unity TestFramework 覆盖核心规则
用户完成手动端到端验证
```

## 自动测试范围

```text
CreateRequest_CreatesEdgeWithEdgeTags
GraphEdge_CanCarryMultipleEdgeTags
CreateRequest_ConsumesInvalidEndpointRequest
CreateRequest_ConsumesSelfLoopRequest
CreateRequest_ConsumesPendingEndpointRequest
DestroyRequest_EnqueuesDeferredDestroyForGraphEdge
DestroyRequest_ConsumesMissingEdgeRequest
DestroyRequest_ConsumesPendingEdgeRequestWithoutCreatingDestroyRequest
GraphRetagRequest_UpdatesTagsWithoutChangingEndpoints
GraphRetagRequest_PreservesHealthEdgeTagAsAuthority
GraphRetagRequest_ConsumesMissingEdgeRequestWithoutCreatingEdge
GraphRetagRequest_ConsumesPendingEdgeRequestWithoutChangingTags
GraphRetagRequest_ConsumesMalformedEdgeWithoutChangingTags
IncidentIndex_AddsEdgeToBothEndpointBuffers
IncidentIndex_ReplacesStaleBuffers
IncidentIndex_SkipsPendingDestroyEdge
IncidentIndex_SkipsEdgeWhenEndpointIsPendingDestroy
IncidentIndex_WaitsForActiveGameplayOrCleanupFlag
LifecycleSystem_WaitsForActiveGameplayFlag
GraphLifecycle_DoesNotCreateEdgeFromTreeMembershipAlone
```

## 手动端到端验证

```text
1. 创建 A / B 两个 entity。
2. 创建带 HardEdgeTag 的 GraphCreateRequest(A, B)。
3. 推进 ActiveGameplay，确认生成 GraphEdge(A, B) 且 edge 带 HardEdgeTag。
4. 推进 ActiveGameplay 或 Cleanup，让 GraphIncidentIndexBuildSystem 重建索引。
5. 确认 A / B 的 GraphIncidentEdge buffer 都包含该 edge。
6. 对该 edge 发 GraphDestroyRequest。
7. 推进 ActiveGameplay，再推进 Cleanup。
8. 确认 edge 进入 PendingDestroy 后不再出现在 A / B 的 GraphIncidentEdge buffer 中。
```

## 暂不处理

```text
完整 rope 求解
完整电路功率计算
完整 motion island 物理求解
运行时自定义无限关系类型
Burst / Job 性能优化
GraphEdge 与现有 Tree 链表的全面迁移
GraphTraversal resolver / Scope 仲裁
```

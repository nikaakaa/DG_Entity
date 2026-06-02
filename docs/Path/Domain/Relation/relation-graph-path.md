# Relation Graph 路径

## 目的

Relation Graph 是 Relation 域下的权威关系边事实层。

当前实现只维护：

```text
GraphEdge 权威边事实
edge entity 上的业务 edge tag
GraphCreateRequest / GraphRetagRequest / GraphDestroyRequest 生命周期请求
GraphIncidentEdge endpoint incident index
GraphIncidentIndexDirtyTag incident 派生索引 dirty gate
```

Graph 不承载 Body lifecycle 或 Tree subtree cache。Body、Tree、Behavior Propagation Resolver 可以读取 Graph facts 维护自己的事实、候选输出或缓存，但 Graph 自身只负责关系边事实和基础索引。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Components/GraphComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Components/GraphLifecycleComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Systems/GraphLifecycleSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Systems/GraphIncidentIndexBuildSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/Systems/GraphIncidentIndexDirtyFromDestroySystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GraphLifecycleSystemTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Graph 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：GraphLifecycleSystem 只在 ActiveGameplay 阶段消费请求；GraphIncidentIndexBuildSystem 只在 ActiveGameplay 或 Cleanup 且 incident index dirty 时重建索引。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：GraphDestroyRequest 不直接 DestroyEntity，而是通过 EntityLifecycle.TryRequestDestroy 创建 DestroyRequest。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：Tree 提供 Structure boundary / subtree 删除边界；Graph 不把临时连接写入 Tree 父子链，也不会从 Tree membership 派生 edge。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Propagation Resolver 的 IncidentEdgeScopedBody concrete strategy systems 读取 `GraphIncidentEdge`、`GraphEdge` 和 edge semantic tag，并按 request entity 上的 EdgeFilter marker 做一跳候选解析；它不写 Graph 权威事实或 incident index。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：Movement RopeConstraint 只读已有 `GraphEdge + RopeEdgeTag` 作为不可形变距离约束输入，不创建、删除或 retag edge。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-forced-adjacency-constraint-path.md：Movement Forced Adjacency Constraint 只读已有 `GraphEdge + ForcedAdjacencyConstraintEdgeTag` 作为无向强制相邻约束输入，不创建、删除或 retag edge。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Body lifecycle 读取 `GraphIncidentEdge` 作为邻接入口，并逐条验证当前 `GraphEdge`、scope 对应 edge tag 与 endpoint 可用性；Graph 只提供边事实和 endpoint incident index，Body 模块自己判断某个 scope 的连通性变化是否需要 reconcile。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 通过 Graph lifecycle request 收口外部 Graph 写入口，GraphLifecycleSystem 仍负责写 Graph 权威事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Gameplay RigidBody relation adapter 读取现有 `GraphEdge + HardEdgeTag` 去重，并只通过 GraphCreateRequest 请求新 HardEdge。

## 核心分层

```text
Tree = Boundary
Graph = Propagation
Body = Action Unit
```

含义：

```text
Tree 表达强归属、保存边界和删除边界
Graph 表达行为传播、力传播、刚性连接、绳子、电路、接触关系
Body 表达行为、传力、push、位移面对的作用单位
```

Graph 是底层权威边事实，不保留长期 Group 概念，也不写任何 `BodyDirtyTag<TScope>`。

## 当前组件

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

public struct GraphIncidentIndexDirtyTag : IComponentData
{
}

public struct GraphCreateRequest : IComponentData
{
    public Entity A;
    public Entity B;
}

public struct GraphDestroyRequest : IComponentData
{
    public Entity Edge;
}

public struct GraphRetagRequest : IComponentData
{
    public Entity Edge;
}

public struct RopeDefinitionId
{
    public ulong Value;
}

public struct RopeVisualStyleId
{
    public ulong Value;
}

public struct RopeEdgeDefinitionRef : IComponentData
{
    public RopeDefinitionId DefinitionId;
}
```

当前 edge 业务 tag：

```text
StructureEdgeTag
HardEdgeTag
HealthEdgeTag
RopeEdgeTag
ForcedAdjacencyConstraintEdgeTag
CircuitEdgeTag
ContactEdgeTag
DeleteBoundaryEdgeTag
```

这些 tag 挂在 edge entity 上，是 Graph 权威边事实的一部分。同一条 edge 可以叠加多个业务 tag。未来如果某种关系需要方向、长度、电阻、绳长或接触法线，应新增具体 data component，不使用共享 enum / bitmask。

`RopeEdgeDefinitionRef` 是当前已批准的 rope edge metadata。它只保存静态 `RopeDefinitionId`，不保存 endpoint、当前距离、blocker、winner、correction、unresolved 状态或 presentation state。无该 component 的 `GraphEdge + RopeEdgeTag` 仍是合法 rope connection，消费者需要 rope 配置时使用默认 RopeDefinition。

`ForcedAdjacencyConstraintEdgeTag` 是当前已批准的强制相邻约束 edge tag。`GraphEdge.A` 与 `GraphEdge.B` 表示 unordered endpoints；movement 语义不把 A/B 解读为方向、主从或传播顺序。edge 不保存方向、上一格、目标格、connected component、求解状态或表现状态。

## 与泛型 Body Scope 的关系

Graph edge tag 不等于 Body `TScope`。

```text
TScope = 行为作用最小单元语义
edge tag = Graph 上的关系事实与传播条件
```

例如：

```text
RigidBodyScopeTag 当前可以读取 HardEdgeTag 作为传播边
HealthBodyScopeTag 可以读取 HealthEdgeTag 作为传播边
```

如果后续要把 `HardEdgeTag` 改名为更准确的 `RigidEdgeTag`，需要通过独立 OpenSpec 处理命名迁移。

具体映射必须由 Body scope lifecycle / policy 明确声明。Graph 不决定行为 scope，不写 `BodyDirtyTag<TScope>`，也不 materialize `Body<TScope>`。

## 当前流程

外部写入口已经收口到 Relation Protocol：

```text
RelationCrud.CreateEdge(a, b).WithEdgeTag<TEdgeTag>() -> GraphCreateRequest + edge semantic tag
RelationCrud.RetagEdge(edge).WithEdgeTag<TEdgeTag>() -> GraphRetagRequest + 目标完整 edge semantic 集合
RelationCrud.DestroyEdge(edge) -> GraphDestroyRequest
```

Rope edge 可附带静态 definition ref：

```text
RelationCrud.CreateEdge(a, b).WithEdgeTag<RopeEdgeTag>().WithRopeDefinition(definitionId)
RelationCrud.RetagEdge(edge).WithEdgeTag<RopeEdgeTag>().WithRopeDefinition(definitionId)
```

强制相邻约束 edge 使用普通 edge tag 表达无向连接：

```text
RelationCrud.CreateEdge(endpointA, endpointB).WithEdgeTag<ForcedAdjacencyConstraintEdgeTag>()
```

Gameplay RigidBody relation adapter 是当前已落地的 Graph request adapter：它从 GE port tag view 判断相邻互补 port，只创建带 `HardEdgeTag` 的 `GraphCreateRequest`，最终 `GraphEdge` 仍由 GraphLifecycleSystem 写入。

Protocol helper 只创建 request，不直接写 `GraphEdge`、`PendingDestroy`、`DestroyRequest` 或 `BodyDirtyTag<TScope>`。

Body 模块可以在同一 `ActiveGameplay` tick 中、`GraphLifecycleSystem` 之前读取 `GraphCreateRequest` / `GraphRetagRequest` / `GraphDestroyRequest`，并按 scope 对应 edge tag 是否变化写 `BodyDirtyTag<TScope>` 与 scoped affected set。这个 dirty bridge 仍属于 Relation Body 模块；GraphLifecycleSystem 不拥有 Body dirty 语义，也不写 `BodyDirtyTag<TScope>`。

```text
GraphCreateRequest
-> request entity 上挂目标 edge tags
-> request entity 可携带 approved edge metadata（例如 RopeEdgeDefinitionRef）
-> TickPipelineEvent.Flags 包含 ActiveGameplay
-> GraphLifecycleSystem
-> endpoint 通过 EntityLifecycle.CanUse 且 A/B 不相同
-> 创建 edge entity
-> 写 GraphEdge(A, B)
-> 复制 request entity 上的 edge tags 到 edge entity
-> 复制 approved edge metadata 到 edge entity
-> 标记 GraphIncidentIndexDirtyTag
-> 销毁 request entity
```

```text
GraphRetagRequest
-> request entity 上挂 retag 后要保留的 edge tags
-> request entity 可携带 retag 后要保留的 approved edge metadata
-> TickPipelineEvent.Flags 包含 ActiveGameplay
-> GraphLifecycleSystem
-> Edge 通过 EntityLifecycle.CanUse 且带 GraphEdge
-> endpoints 不变
-> edge tags 被更新为 request 上声明的集合
-> approved edge metadata 被更新为 request 上声明的集合；request 未携带 RopeEdgeDefinitionRef 时会移除 edge 上旧 ref
-> 不标记 GraphIncidentIndexDirtyTag，因为 incident buffer 只记录 edge entity 引用，不按 tag 分桶
-> 销毁 request entity
```

```text
GraphDestroyRequest
-> TickPipelineEvent.Flags 包含 ActiveGameplay
-> GraphLifecycleSystem
-> Edge 通过 EntityLifecycle.CanUse 且带 GraphEdge
-> 调用 EntityLifecycle.TryRequestDestroy(edge, "GraphEdge")
-> TryRequestDestroy 成功时标记 GraphIncidentIndexDirtyTag
-> 销毁 request entity
-> DeferredDestroySystem 在 Cleanup 阶段标记 PendingDestroy
```

非法请求目前静默消费，不产生 rejected event / trace，也不标记 incident dirty。GraphLifecycleSystem 只在有效 create / destroy 影响 endpoint incidence 或 edge availability 时写 `GraphIncidentIndexDirtyTag`；它不写 `BodyDirtyTag<TScope>`、Tree 事实或其他派生缓存 dirty tag。

## 当前索引

`GraphIncidentIndexBuildSystem` 挂在 `TickServiceSystemGroup / GameplayRelationUpdateSystemGroup`，只在 `TickPipelineEvent.Flags` 包含 `ActiveGameplay` 或 `Cleanup` 且存在 `GraphIncidentIndexDirtyTag` 时重建。

dirty 来源：

```text
有效 GraphCreateRequest 创建 GraphEdge
有效 GraphDestroyRequest 创建 DestroyRequest
Cleanup 中 EntityDestroyingEvent 指向 GraphEdge
Cleanup 中 EntityDestroyingEvent 指向有 incident buffer 或当前可用 GraphEdge 端点的 entity
```

`GraphRetagRequest` 只改变 edge semantic tag，不改变 `GraphEdge.A/B`，因此不会单独触发 incident index rebuild。Resolver 和 Body lifecycle 读取 `GraphIncidentEdge` 后仍会读取 edge entity 上的当前 tag，所以 retag 不需要刷新 endpoint incident buffer。

`GraphIncidentIndexDirtyFromDestroySystem` 挂在 `TickCommitSystemGroup`，晚于 `DeferredDestroySystem`。它消费 `EntityDestroyingEvent` 后标记 dirty；由于 `GraphIncidentIndexBuildSystem` 在同一管线中更早运行，cleanup destroy 造成的 dirty 会由下一次授权的 relation rebuild 消化，不新增 post-destroy rebuild 路径。

重建规则：

```text
没有 GraphIncidentIndexDirtyTag 时保留旧 snapshot
存在 GraphIncidentIndexDirtyTag 且当前阶段是 ActiveGameplay 或 Cleanup
collect 阶段先清空所有旧 GraphIncidentEdge buffer
collect 阶段扫描 GraphEdge 并采样 edge、endpoint A/B 和 EntityLifecycle availability
GraphIncidentIndexBuildJob 只消费 unmanaged input，输出 endpoint incident records
job 跳过 PendingDestroy edge
job 跳过缺失 endpoint 或 PendingDestroy endpoint 参与的 edge
apply 阶段把 job 输出发布回两端 GraphIncidentEdge buffer
重建完成后清除 GraphIncidentIndexDirtyTag
```

第一版仍使用重建式索引，但中间 incident record 计算已是 `[BurstCompile] IJob` 同帧 schedule + complete。job 不读取 `EntityManager`、DynamicBuffer 或 Body / Resolver state，也不写 Graph 权威事实。后续是否改成增量维护或并行 chunk build，需要性能数据和新的 OpenSpec 批准。

## Resolver 读取边界

Behavior Propagation Resolver 当前只把 Graph 当作可选 preset 输入，读取发生在 IncidentEdgeScopedBody concrete strategy systems：

```text
IncidentEdgeScopedBody
-> 从 origin body 的 BodyMember 读取 endpoint 上的 GraphIncidentEdge
-> 通过 GraphEdge 找另一端 endpoint
-> 用 request entity 上的 EdgeFilter marker 选择 HardEdgeTag 或 HealthEdgeTag
-> 输出 BehaviorResolvedEdge
```

Resolver 不写 `GraphEdge`，不写 `GraphIncidentEdge`，不重建 incident index，不新增 Graph traversal 缓存。第一版只做一跳；多跳 traversal、visited set、顺序规则和预算需要后续独立 OpenSpec。

## Body 读取边界

Relation Body lifecycle 可以把 `GraphIncidentEdge` 当作只读邻接入口来避免为单点 Body reconcile 扫描全 scope edge：

```text
candidate source
-> endpoint 上的 GraphIncidentEdge buffer
-> edge entity
-> 验证当前 GraphEdge 存在且可用
-> 验证 edge 带当前 Body scope 对应的 edge tag
-> 验证两个 endpoint 当前可用
-> 验证 opposite endpoint 仍有 BodySourceTag<TScope>
```

`GraphIncidentEdge` 不是 Body authority，也不按 scope 或 tag 分桶。Body 每次读取 incident entry 后都必须重新验证当前 Graph facts 和 edge tag；Graph 不写 `BodyMember`、`BodyMemberOwner<TScope>`、`BodyDirtyTag<TScope>` 或 Body affected set。

## 当前边界

```text
Graph 不负责真实写 GridPosition
Graph 不直接 DestroyEntity，销毁 edge 必须走 Deferred Destroy
Graph 不定义 PendingDestroy 可用性规则，只调用 EntityLifecycle
Graph 不负责 Body lifecycle dirty 标记或 Body reconcile
GraphLifecycleSystem 不写 BodyDirtyTag<TScope>；Body dirty 只由 Body 模块读取 Graph request / Body source command / destroy event 后标记
GraphRetagRequest 不触发 incident index dirty，除非未来引入按 tag 分桶的 incident index
Graph 不负责 Tree membership / subtree cache
Graph 不决定行为 Scope；Scope 是 Body / Service / Behavior 明确声明的语义
Tree membership 不会自动生成 GraphEdge
HealthEdgeTag 是 Graph edge 上的权威业务 tag，不再服务旧 group projection 测试切片
```

## 下一步

```text
1. 后续如果需要多跳 GraphTraversal resolver，必须独立定义 traversal 深度、visited set、顺序规则和预算。
2. 用 DeleteBoundaryEdgeTag 测试验证 Structure boundary 不会沿 Hard / Rope 删除外部实体。
3. 增加非法 Graph 请求的 rejected event 或 trace。
4. 当前泛型 Body scope 已由 Body 模块读取 Graph edge tag；后续新增 scope 或新增 edge data 时仍通过独立 OpenSpec 定义读取规则。
```

## 测试清单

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
GraphRetagRequest_DoesNotMarkIncidentIndexDirty
GraphRetagRequest_PreservesHealthEdgeTagAsAuthority
GraphRetagRequest_ConsumesMissingEdgeRequestWithoutCreatingEdge
GraphRetagRequest_ConsumesPendingEdgeRequestWithoutChangingTags
GraphRetagRequest_ConsumesMalformedEdgeWithoutChangingTags
GraphLifecycle_CreatesRopeEdgeWithDefinitionFromProtocolRequest
GraphLifecycle_RopeEdgeWithoutDefinitionRemainsValid
GraphLifecycle_InvalidEndpointDoesNotCreateGraphEdge
IncidentIndex_AddsEdgeToBothEndpointBuffers
IncidentIndex_ActiveGameplayWithoutDirtyKeepsExistingBuffers
IncidentIndex_CleanupWithoutDirtyKeepsExistingBuffers
IncidentIndex_ReplacesStaleBuffers
IncidentIndex_DirtyRebuildClearsDirty
IncidentIndex_SkipsPendingDestroyEdge
IncidentIndex_SkipsEdgeWhenEndpointIsPendingDestroy
IncidentIndex_WaitsForActiveGameplayOrCleanupFlag
IncidentDirtyFromDestroy_GraphEdgeDestroyingEventMarksDirty
IncidentDirtyFromDestroy_EndpointDestroyingEventMarksDirty
LifecycleSystem_WaitsForActiveGameplayFlag
GraphLifecycle_DoesNotCreateEdgeFromTreeMembershipAlone
BehaviorPropagationResolver_IncidentEdgeScopedBody_UsesSelectedHardEdgeFilter
BehaviorPropagationResolver_IncidentEdgeScopedBody_UsesSelectedHealthEdgeFilter
BehaviorPropagationResolver_IncidentEdgeScopedBody_IgnoresUnselectedEdgeFilter
BehaviorPropagationResolver_IncidentEdgeScopedBody_OnlyResolvesOneHop
```

## 手动端到端验证

```text
1. 创建 A / B 两个可用 entity。
2. 创建带 HardEdgeTag 的 GraphCreateRequest(A, B)。
3. 推进 ActiveGameplay，确认生成 GraphEdge(A, B) 且 edge 带 HardEdgeTag。
4. 推进 ActiveGameplay 或 Cleanup 让 GraphIncidentIndexBuildSystem 消费 dirty 并重建，确认 A / B 的 GraphIncidentEdge buffer 都包含该 edge，且 dirty 被清除。
5. 对该 edge 发 GraphDestroyRequest。
6. 推进 ActiveGameplay 后确认生成 DestroyRequest；推进 Cleanup 后确认 edge 带 PendingDestroy。
7. 推进下一次 ActiveGameplay 或 Cleanup，让 GraphIncidentIndexBuildSystem 消费 destroy dirty，确认 A / B 的 incident index 不再包含该 PendingDestroy edge。
```

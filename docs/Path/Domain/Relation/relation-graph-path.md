# Relation Graph 路径

## 目的

Relation Graph 是行为传播、力传播、连接传播和外部关系清理的权威关系层。

当前已实现 Relation Edge 结构底座、endpoint incident index、retag、由 `HardRelationTag` 派生的 rigid RelationGroup 缓存，以及 Relation Body lifecycle。`HardRelationTag` 现在同时驱动旧 rigid RelationGroup cache 和第一版 HardBody。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/RelationComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/RelationLifecycleComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/RelationLifecycleSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/RelationIncidentIndexBuildSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/RelationGroupDirtyFromDestroySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/RelationGroupCacheBuildSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/Body/BodyComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/Body/BodyEvents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Body/RelationBodySourceDirtySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Body/RelationBodyDirtyFromDestroySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Body/RelationBodyLifecycleSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RelationLifecycleSystemTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BodyLifecycleSystemTests.cs
```

当前权威事实是 `RelationEdge(A, B)` 加 edge entity 上的业务 relation tag / data component。`RelationIncidentEdge` 是 endpoint 上的派生索引；`RelationGroup` 是当前旧实现里的派生缓存。目标架构中，push / force / move 需要面向 Body，而不是 Subject 或临时解析集合。

行为请求可以以 entity、tree node、body 或 edge 为入口。Relation Graph 提供 edge facts、incident index 和 tag-filtered traversal；Body lifecycle 使用这些事实维护 Body。

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：RelationEdge 组件、图索引系统、group 缓存系统和 EditMode 测试需要通过 ECS asmdef 编译
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Relation 生命周期和 group 缓存重建只在对应 TickPipelineEvent 阶段消费
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：RelationDestroyRequest 不直接销毁 relation edge，而是创建 DestroyRequest 进入延迟销毁流程
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：当前 Tree 提供 Structure boundary / subtree 删除边界，Relation Graph 不把临时连接写入 Tree 父子链

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior VM Runtime 未来产生的行为请求会声明 Scope / edge tag filter，并通过 Relation Graph resolver 解析传播对象和边界
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Body\body-path.md：Body lifecycle 读取 RelationEdge 和业务 relation tag；`HardRelationTag` 是 HardBody 合并 / 拆分的图边输入

## 核心分层

```text
Tree = Boundary
Graph = Propagation
Body = Action Unit
Group = 当前旧缓存形态
```

含义：

```text
Tree / Structure boundary 表达强归属、删除边界、保存边界
Relation graph 表达行为传播、力传播、硬连接、绳子、电路、接触关系
Body 表达行为、传力、push、位移面对的作用单位
当前 RelationGroup 只是 Body lifecycle 之前的过渡缓存形态
```

## Body 契约

```text
单个可作用实体和组合刚体都应解析为 Body
Body 下的成员是 entity
Relation Graph 只按 edge tag / data component 提供传播和 Body lifecycle 输入
HardRelationTag 目标语义是 HardBody 合并 / 拆分输入
Commit 或具体规则系统写入 GridPosition / TreeChild / RelationEdge 等权威事实
```

当前目标行为语言：

```text
Target = entity / tree node / body / edge
ResolveToBody
RelationGraph(HardRelationTag / RopeRelationTag / CircuitRelationTag / ContactRelationTag ...)
TreeBoundary + GraphPropagation
```

传力、push、位移不应分叉处理单个 entity 和 rigid group；它们应读取 Body / BodyMember。

## 当前组件

```csharp
public struct RelationEdge : IComponentData
{
    public Entity A;
    public Entity B;
}

public struct RelationIncidentEdge : IBufferElementData
{
    public Entity Edge;
}

public struct RelationGroup : IComponentData
{
}

public struct RigidRelationGroupTag : IComponentData
{
}

public struct RelationGroupMember : IBufferElementData
{
    public Entity Member;
}

public struct RigidRelationGroupDirtyTag : IComponentData
{
}

public struct BodyTag : IComponentData
{
}

public struct BodyMember : IBufferElementData
{
    public Entity Member;
}

public struct BodySourceTag : IComponentData
{
}

public struct SingleEntityBodyTag : IComponentData
{
}

public struct HardBodyTag : IComponentData
{
}

public struct BodyDirtyTag : IComponentData
{
}
```

当前 edge 业务 relation tag：

```text
StructureRelationTag
HardRelationTag
RopeRelationTag
CircuitRelationTag
ContactRelationTag
DeleteBoundaryRelationTag
```

这些 tag 可以叠在同一条 edge entity 上。未来如果某种关系需要方向或参数，应把数据放进具体 relation data component，而不是引入共享 enum / bitmask。

## 当前流程

```text
RelationCreateRequest
-> request entity 上挂业务 relation tags
-> TickPipelineEvent.Flags 包含 ActiveGameplay
-> RelationLifecycleSystem
-> endpoint 通过 EntityLifecycle.CanUse 且 A/B 不相同时创建 relation edge entity
-> 写 RelationEdge
-> 复制 request entity 上声明的 relation tags 到 edge entity
-> 如果 edge 带 HardRelationTag，写 RigidRelationGroupDirtyTag
-> 如果 edge 带 HardRelationTag，写 BodyDirtyTag
-> 销毁 request entity

RelationRetagRequest
-> request entity 上挂 retag 后要保留的业务 relation tags
-> TickPipelineEvent.Flags 包含 ActiveGameplay
-> RelationLifecycleSystem
-> Edge 通过 EntityLifecycle.CanUse 且带 RelationEdge 时更新 edge 上的 relation tags
-> endpoints 不变
-> 如果 HardRelationTag 有增减，写 RigidRelationGroupDirtyTag
-> 如果 HardRelationTag 有增减，写 BodyDirtyTag
-> 销毁 request entity

RelationDestroyRequest
-> TickPipelineEvent.Flags 包含 ActiveGameplay
-> RelationLifecycleSystem
-> Edge 通过 EntityLifecycle.CanUse 且带 RelationEdge 时调用 EntityLifecycle.TryRequestDestroy
-> 销毁 request entity
-> DeferredDestroySystem 在 Cleanup 阶段标记 PendingDestroy 并延迟真实销毁
-> EntityDestroyingEvent 被 RelationGroupDirtyFromDestroySystem 转成 RigidRelationGroupDirtyTag
-> EntityDestroyingEvent 被 RelationBodyDirtyFromDestroySystem 转成 BodyDirtyTag
```

非法请求目前静默消费，不产生 rejected event / trace。

## 当前索引

`RelationIncidentIndexBuildSystem` 挂在 `TickEndSystemGroup`，只在 `TickPipelineEvent.Flags` 包含 `ActiveGameplay` 或 `Cleanup` 时重建。

重建规则：

```text
先清空所有旧 RelationIncidentEdge buffer
从当前有效 RelationEdge 重建
跳过 PendingDestroy relation edge
跳过缺失 endpoint 或 PendingDestroy endpoint 参与的 relation edge
两端都会获得 incident entry；具体方向解释由具体 relation data component 或 resolver 决定
```

第一版使用重建式索引，后续再根据性能数据决定是否改成增量维护。

## 当前 RelationGroup 缓存

OpenSpec `add-relation-group-cache` 当前实现的是 `HardRelationTag` 派生的 rigid RelationGroup 缓存。

边界：

```text
RelationGroup 是派生缓存，不是权威事实
RelationGroup 只从 RelationEdge + 业务 relation tags 等关系图事实派生
Tree 不隐式产生 RelationGroup
当前只有 HardRelationTag 会派生 RigidRelationGroupTag cache
第一版 dirty 使用 RigidRelationGroupDirtyTag，整类重建 rigid group cache
当前代码中没有长期消费者应把 RelationGroup 当行为作用单位；目标方向是迁移到 BodyMember 位移
```

缓存形态：

```text
RelationGroup entity
RigidRelationGroupTag
-> RelationGroupMember buffer
RigidRelationGroupDirtyTag
```

RelationGroup 自动重建流程：

```text
RigidRelationGroupDirtyTag
-> TickEndSystemGroup
-> TickPipelineEvent.Flags 包含 ActiveGameplay 或 Cleanup
-> RelationGroupCacheBuildSystem
-> 清理旧 RigidRelationGroupTag cache
-> 扫描当前有效 RelationEdge + HardRelationTag
-> 跳过 PendingDestroy edge、缺失 endpoint、PendingDestroy endpoint
-> 计算连通分量
-> 成员数大于 1 时创建 RelationGroup + RigidRelationGroupTag + RelationGroupMember
-> 清理 RigidRelationGroupDirtyTag
```

## 当前 Relation Body lifecycle

OpenSpec `add-relation-body-lifecycle` 当前实现的是 Relation 域下的第一版 Body lifecycle。

组件形态：

```text
Body entity
BodyTag
SingleEntityBodyTag 或 HardBodyTag
-> BodyMember buffer
BodySourceTag
BodyDirtyTag
BodyCreatedEvent
BodyChangedEvent
BodyMergedEvent
BodySplitEvent
BodyDestroyedEvent
```

Body reconcile 流程：

```text
RelationLifecycleSystem / RelationBodySourceDirtySystem / RelationBodyDirtyFromDestroySystem 写 BodyDirtyTag
-> ActiveGameplay 或 Cleanup tick
-> RelationBodyLifecycleSystem
-> 有 BodyDirtyTag 才开始 reconcile
-> 扫描可用 BodySourceTag
-> 扫描当前可用 RelationEdge + HardRelationTag
-> 跳过 PendingDestroy edge、missing endpoint、PendingDestroy endpoint
-> 计算 hard relation 连通分量
-> 单成员分量 materialize 为 SingleEntityBodyTag
-> 多成员分量 materialize 为 HardBodyTag
-> 写 BodyMember
-> 旧 Body 移出普通 Body 查询并通过 DestroyRequest 延迟销毁
-> 通过 TransientEventWriter 发 Body lifecycle events
```

Body lifecycle 不读取 `RelationGroup` 作为权威来源；`RelationGroup` 仍然是迁移前的 rigid cache。

## 当前边界

```text
Relation Graph 不负责真实写 GridPosition
Relation Graph 不直接 DestroyEntity，销毁 relation edge 必须走 Deferred Destroy
Relation Graph 不定义 PendingDestroy 可用性规则，只调用底层 EntityLifecycle
relation edge 在 PendingDestroy 期间仍保留 RelationEdge 和业务 relation tags，上下文可直接从 edge 读取
普通传播、索引和遍历默认跳过 PendingDestroy relation edge；只有引用清理和销毁响应路径读取它
Relation Graph 不负责完整电路求解
Relation Graph 不负责完整 rope 求解
Relation Graph 只提供关系事实、索引、派生 group 缓存、遍历和边界输入
Relation Graph 不决定行为 Scope；Scope 是 Service / Behavior 请求语义
Relation Body lifecycle 负责维护 Body 成员状态，但只从 BodySourceTag 与当前可用 RelationEdge + HardRelationTag 派生
Relation Body lifecycle 由 BodyDirtyTag 驱动；BodySource 覆盖缺失或旧 BodyMember 指向 missing / PendingDestroy / 非 BodySource 实体时，由 RelationBodySourceDirtySystem 标记 dirty
Relation Body lifecycle 不写 GridPosition、TreeChild 或 RelationEdge
```

## 下一步

```text
1. 新增最小 GraphTraversal resolver / 测试工具。
2. 用 DeleteBoundaryRelationTag 测试验证 Structure boundary 不会沿 Hard / Rope 删除外部实体。
3. 增加非法 Relation 请求的 rejected event 或 trace。
4. 后续把 SubjectDisplacement 迁移为 BodyMember 位移。
```

## 测试清单

```text
CreateRequest_CreatesEdgeWithRelationTags
RelationEdge_CanCarryMultipleRelationTags
CreateRequest_ConsumesInvalidEndpointRequest
CreateRequest_ConsumesSelfLoopRequest
CreateRequest_ConsumesPendingEndpointRequest
DestroyRequest_EnqueuesDeferredDestroyForRelationEdge
DestroyRequest_ConsumesMissingEdgeRequest
DestroyRequest_ConsumesPendingEdgeRequestWithoutCreatingDestroyRequest
LifecycleSystem_WaitsForActiveGameplayFlag
IncidentIndex_AddsEdgeToBothEndpointBuffers
IncidentIndex_ReplacesStaleBuffers
IncidentIndex_SkipsPendingDestroyEdge
IncidentIndex_SkipsEdgeWhenEndpointIsPendingDestroy
IncidentIndex_WaitsForActiveGameplayOrCleanupFlag
RelationRetagRequest_UpdatesTagsWithoutChangingEndpoints
RelationRetagRequest_MarksRigidGroupDirtyWhenHardTagChanges
RelationRetagRequest_DoesNotMarkDirtyWhenOnlyNonGroupTagsChange
RelationRetagRequest_ConsumesMalformedEdgeWithoutChangingTags
RelationRetagRequest_ConsumesPendingEdgeRequestWithoutChangingTags
RelationGroupCache_StoresMembersOnRigidGroupEntity
RelationGroupCacheBuildSystem_CreatesGroupFromCreatedHardRelations
RelationGroupCacheBuildSystem_RebuildsConnectedComponents
RelationGroupCacheBuildSystem_WaitsWithoutDirty
RelationGroupCacheBuildSystem_RebuildsRigidGroupsFromHardRelations
RelationGroupCacheBuildSystem_DoesNotCreateGroupFromTreeMembershipAlone
RelationGroupCacheBuildSystem_SkipsMalformedRelationEdges
RelationGroupCacheBuildSystem_SkipsPendingDestroyEdges
RelationGroupDirtyFromDestroySystem_MarksDirtyWhenHardRelationEdgeBecomesPendingDestroy
RelationGroupDirtyFromDestroySystem_MergesDirtyFromMultipleDestroyingEvents
BodyLifecycle_CreatesSingleEntityBodyForBodySource
BodyLifecycle_HardRelationMergesBodies
BodyLifecycle_RemovingHardRelationSplitsBodies
BodyLifecycle_PendingDestroyEdgeIsExcluded
BodyLifecycle_PendingDestroyEndpointIsExcluded
BodyLifecycle_DoesNotChangeTreeParent
BodyLifecycle_WaitsWithoutDirty
BodySourceDirty_MarksDirtyForNewBodySource
BodySourceDirty_MarksDirtyWhenBodyMemberLosesBodySource
BodySourceDirty_MarksDirtyWhenBodyMemberPendingDestroy
BodyLifecycle_DoesNotConsumeRelationGroupAsAuthority
```

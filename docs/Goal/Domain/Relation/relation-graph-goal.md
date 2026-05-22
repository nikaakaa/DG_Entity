# 关系图架构目标

## 目标

建立一套用于行为传播、力传播、连接传播、电路传播和外部关系清理的关系图模型。

这套模型要解决：

```text
行为不被固定绑定到组合体树递归
推动、力、硬连接、绳子、接触、电路可以按图传播
组合体树只负责强归属、删除边界和保存边界
图遍历结果可以派生成 Body 或其他缓存视图
删除结构边界时能发现并清理跨边界关系
```

## 核心结论

关系系统与 Body 按三层加一层理解：

```text
Tree = Boundary
Graph = Propagation
Body = Action Unit
Group = 当前旧缓存形态 / 过渡实现
```

含义：

```text
Tree 表达强归属、删除边界、保存边界
Graph 表达行为传播、力传播、硬连接、绳子、电路、接触
Body 表达行为、传力、push、位移面对的作用单位
当前 RelationGroup 只是 Body lifecycle 之前的过渡缓存形态
```

## Body 与行为边界

行为请求可以从 entity、tree node、body 或 edge 发起。push、force、move 等需要作用到世界的请求，最终应解析到 Body。

```text
单个 pushable entity -> SingleEntityBody
HardRelationTag 连通结构 -> HardBody
跨树传力 -> 沿 Relation Graph 传播到相邻 Body
局部部件行为 -> 通过 BodyMember / Tree / RelationEdge 查回细节
```

不是：

```text
所有行为默认从 Subject 自动升级成 group 行为
单体 entity 和组合刚体在传递层走两套路径
Tree 父子递归默认吞掉行为传播规则
```

Body 不替代 Tree ownership，不替代 RelationEdge 连接事实。它是由结构和关系事实维护出来的作用单位。

## 权威事实

关系图的第一性事实是 edge entity：

```text
RelationEdge(A, B)
业务 relation tag / data component
```

当前最小组件：

```csharp
public struct RelationEdge : IComponentData
{
    public Entity A;
    public Entity B;
}
```

当前业务 relation tags：

```text
StructureRelationTag
HardRelationTag
RopeRelationTag
CircuitRelationTag
ContactRelationTag
DeleteBoundaryRelationTag
```

同一条 edge 可以挂多个业务 relation components。不同业务如果需要方向、长度、电阻、绳长、接触法线等数据，应定义自己的 relation data component，不使用共享 enum / bitmask。

## 当前 RelationGroup 缓存与目标迁移

RelationGroup 是当前代码里的关系图语义派生缓存。目标架构中，它应迁移为 Body lifecycle 的一部分。

通用缓存形态：

```text
RelationGroup
RelationGroupMember(Member)
```

当前批准的具体缓存：

```text
RigidRelationGroupTag
RigidRelationGroupDirtyTag
```

外部系统只写 relation edge / retag request / destroy request，Relation Graph 在 TickEnd 自动派生缓存：

```text
RelationCreateRequest / RelationRetagRequest / EntityDestroyingEvent
-> RigidRelationGroupDirtyTag
-> RelationGroupCacheBuildSystem
-> RelationGroup + RigidRelationGroupTag
-> RelationGroupMember buffer
```

`RelationGroupCacheBuildSystem` 当前只从 `HardRelationTag` edge 派生 rigid group。dirty 第一版是整类重建，后续再根据性能数据升级为 endpoint / edge 局部 dirty。

目标语义中：

```text
HardRelationTag 是 HardBody 合并 / 拆分的输入
单个 pushable entity 也应拥有 SingleEntityBody
传力、push、位移统一读取 BodyMember
Subject 概念删除
```

## DoD

```text
RelationEdge 可以表达连接事实
具体业务 relation 语义由 edge entity 上的 tag / data component 表达
同一条 edge 可以带多个业务 relation components
可以创建和删除 relation edge
可以修改已有 relation edge 的业务 relation tags
自环 RelationCreateRequest 会被消费但不创建 edge
删除 relation edge 通过 Deferred Destroy 延迟提交，PendingDestroy 期间仍可读取 A/B 和业务 relation tags
可以为 endpoint 建 incident index
可以从 RelationEdge + HardRelationTag 自动维护 HardBody
单个可作用实体和组合刚体都能统一成 Body
Relation Graph 只提供按 tag / data component 遍历和 Body lifecycle 输入
删除边界不会沿 hard / rope / circuit 删除外部实体
Unity TestFramework 覆盖核心规则
用户完成手动端到端验证
```

## 自动测试范围

```text
RelationEdge_CanCarryMultipleRelationTags
CreateRequest_CreatesEdgeWithRelationTags
CreateRequest_ConsumesInvalidEndpointRequest
CreateRequest_ConsumesSelfLoopRequest
DestroyRequest_EnqueuesDeferredDestroyForRelationEdge
DestroyRequest_ConsumesMissingEdgeRequest
RelationLifecycleSystem_WaitsForActiveGameplayFlag
IncidentIndex_AddsEdgeToBothEndpointBuffers
IncidentIndex_ReplacesStaleBuffers
IncidentIndex_SkipsPendingDestroyEdge
IncidentIndex_SkipsEdgeWhenEndpointIsPendingDestroy
IncidentIndex_WaitsForActiveGameplayOrCleanupFlag
RelationRetagRequest_UpdatesTagsWithoutChangingEndpoints
RelationRetagRequest_MarksRigidGroupDirtyWhenHardTagChanges
RelationRetagRequest_DoesNotMarkDirtyWhenOnlyNonGroupTagsChange
RelationRetagRequest_ConsumesMalformedEdgeWithoutChangingTags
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
```

## 手动端到端验证

```text
1. 创建 A、B、C 三个实体
2. 创建 A -- B、B -- C 两条带 HardRelationTag 的 relation edge
3. 推进 ActiveGameplay + TickEnd
4. 确认生成一个 RelationGroup + RigidRelationGroupTag
5. 确认 RelationGroupMember 包含 A、B、C
6. 对其中一条 edge 发 RelationDestroyRequest
7. 推进 Cleanup
8. 确认旧 group 被清理，缓存按剩余可用 relation facts 重建
```

## 暂不处理

```text
完整 rope 求解
完整电路功率计算
完整 motion island 物理求解
运行时自定义无限关系类型
Burst / Job 性能优化
RelationEdge 与现有 Tree 链表的全面迁移
```

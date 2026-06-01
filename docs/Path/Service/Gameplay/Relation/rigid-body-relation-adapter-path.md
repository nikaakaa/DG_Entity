# Gameplay RigidBody Relation Adapter 路径

## 目的

Gameplay RigidBody Relation Adapter 是 Service/Gameplay 下的 approved adapter，用于把 GE 派生的 rigid body relation tags 翻译为 Relation Protocol 输入。它同时消费：

```text
BodySource.Rigid -> BodySourceGrantRequest<RigidBodyScopeTag>
Port.Right / Port.Left / Port.Up / Port.Down -> GraphCreateRequest + HardEdgeTag
```

它不是新的 Port relation 层，不写 Relation / Body / Grid 权威事实。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/RigidBody/Tags/RigidBodyRelationTags.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/RigidBody/Systems/GameplayRigidBodyRelationAdapterSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayRigidBodyRelationAdapterTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayBodyRelationAdapterTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：RigidBody relation adapter 代码和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：adapter 位于 `Service/Gameplay/Relation/RigidBody`，具体 marker catalog 靠近消费方，不保留 `Service/Gameplay/Port` 或 `Service/Gameplay/RelationBridge` 并列路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：adapter 只在 `TickPipelineEvent.Flags` 包含 `ActiveGameplay` 时读取 GE tag view 并提交 Relation Protocol 输入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：adapter 只把 Gameplay State View 翻译为 approved Relation Protocol input，不拥有权威事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：adapter 只读 GE rebuild 后的 `OwnedGameplayTag` 派生视图。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：adapter 通过 `GameplayTagViewQuery` 做精确 tag 查询。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：adapter 通过 `RelationCrud.GrantBodySource<RigidBodyScopeTag>` 和 `RelationCrud.CreateEdge(...).WithEdgeTag<HardEdgeTag>()` 提交 request。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：adapter 读取当前可用 `GraphEdge + HardEdgeTag` 与 pending `GraphCreateRequest + HardEdgeTag` 去重。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Rigid body source grant 和 hard edge 最终仍由 Relation Protocol command、Graph lifecycle 和 Body lifecycle 落地为 `Body<RigidBodyScopeTag>`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：adapter 读取 `GridPosition + GridPresenceTag` 判断相邻互补 port，不把 GridSpatialIndex 或 GridPosition 当成自己的权威事实。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 依赖本路径作为 GE body relation intent 到 Relation Protocol input 的落地 adapter。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 的 GE 调试入口依赖本 adapter 在 ActiveGameplay tick 中把 `BodySource.Rigid` 与 `Port.*` tag 翻译为 source grant 和 hard edge request。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：GE rigid body 组合体 E2E 验证依赖本 adapter 先形成标准 `Body<RigidBodyScopeTag>`，Move / Push 后续只读 Body / Grid 事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 依赖本 adapter 作为当前 Service/Gameplay 调用方之一。

## 当前 marker

```text
RigidBodyRelationTagIds.BodySourceRigid
RigidBodyRelationTagIds.PortRight
RigidBodyRelationTagIds.PortDown
RigidBodyRelationTagIds.PortLeft
RigidBodyRelationTagIds.PortUp
```

兼容别名仍保留：

```text
GameplayPortTagIds.Right / Down / Left / Up
GameplayPortEffectSpecIds.Right / Down / Left / Up
```

`PortEffectSpecRegistration.Register()` 和 `RigidBodyRelationEffectSpecRegistration.Register()` 仅保留在 `Relation/RigidBody/Migration` 作为旧测试 / 迁移兼容入口。生产用 `BodySource.Rigid` 与 `Port.*` GE spec 已进入 generated catalog，Runtime World Editor 只创建 `GameplayEffectApplyRequest`，不再先调用 C# registration。语义归属已经迁到 RigidBody relation adapter。

## 当前流程

Rigid source：

```text
OwnedGameplayTag(BodySource.Rigid)
-> GameplayRigidBodyRelationAdapterSystem
-> RelationCrud.GrantBodySource<RigidBodyScopeTag>(source, adapterGrantKey)
-> RigidBodySourceGrantRequestSystem
-> BodySourceGrant<RigidBodyScopeTag>
-> RigidBodySourceGrantResolutionSystem
-> BodySourceDeclareRequest<RigidBodyScopeTag>
-> RigidBodySourceCommandSystem
-> BodySourceTag<RigidBodyScopeTag>
-> RigidBodyLifecycleSystem
-> Body<RigidBodyScopeTag>
```

Rigid source tag 消失：

```text
adapter-owned BodySourceGrant<RigidBodyScopeTag> 仍存在
OwnedGameplayTag(BodySource.Rigid) 不存在
-> RelationCrud.ReleaseBodySource<RigidBodyScopeTag>(source, adapterGrantKey)
-> release request 只移除 adapter grant
-> 其他 grant key 不受影响
-> 最后一个 grant 消失后 resolution 才提交最终 revoke request
```

Port edge：

```text
OwnedGameplayTag(Port.Right) on A
OwnedGameplayTag(Port.Left) on B
GridPosition(B) == GridPosition(A) + (1, 0)
GridPresenceTag(A/B)
-> RelationCrud.CreateEdge(A, B).WithEdgeTag<HardEdgeTag>()
-> GraphLifecycleSystem 写 GraphEdge + HardEdgeTag
-> GraphIncidentIndexBuildSystem 重建 endpoint incident buffer
-> RigidBodyLifecycleSystem 通过 GraphIncidentEdge 合并 Body<RigidBodyScopeTag>
```

source 与 edge 是两条独立输入。`BodySource.Rigid` 只让 adapter 提交 source grant；`Port.*` 只让 adapter提交 hard edge request。只有 entity 已经通过 grant resolution 获得最终 `BodySourceTag<RigidBodyScopeTag>`，且 hard edge 由 Graph lifecycle 落地后，RigidBody lifecycle 才能把它们合并到同一个 `Body<RigidBodyScopeTag>`。

当前支持四方向互补匹配，并按 entity id 稳定排序；已有 hard edge 或 pending hard edge request 时不重复创建。adapter 在每次 `OnUpdate` 内先构建本帧临时索引，再执行 source grant、port edge、missing grant release 三类提交。

当前 port / grant 匹配的 decide 阶段通过 `[BurstCompile] IJob` 执行。collect 阶段仍由 `GameplayRigidBodyRelationAdapterSystem` 采样 `OwnedGameplayTag`、Grid facts、grant facts、pending request 和现有 / pending hard edge pair；job 只输出 grant intent、release intent 和 hard edge create intent；apply 阶段仍通过 `RelationCrud` 提交 `BodySourceGrantRequest<RigidBodyScopeTag>`、`BodySourceReleaseRequest<RigidBodyScopeTag>` 或 `GraphCreateRequest + HardEdgeTag`。

本帧临时索引只存活在当前 update 内：

```text
OwnedGameplayTag entity -> BodySource.Rigid / Port.* bits
GridCellKey -> candidate index
adapter-owned BodySourceGrant<RigidBodyScopeTag> source set
pending BodySourceGrantRequest<RigidBodyScopeTag> source set
pending BodySourceReleaseRequest<RigidBodyScopeTag> source set
GraphEdge + HardEdgeTag / pending GraphCreateRequest + HardEdgeTag unordered endpoint pair set
```

这些索引只是当前帧查找结构，不是 component、singleton、static authority state 或跨 tick cache。Graph lifecycle 仍然是 `GraphEdge` 的唯一落地者，Body lifecycle 仍然是 `Body<RigidBodyScopeTag>` 的唯一落地者。

adapter 分三步执行，全部受同一个 ActiveGameplay tick 授权：

```text
0. CollectFrame
   扫描 OwnedGameplayTag entity 一次，采样 BodySource.Rigid 和四方向 Port tag
   对可用 GridPosition + GridPresenceTag entity 建立 cell -> candidate 临时索引
   采样 adapter-owned grant / pending grant / pending release
   采样现有 hard edge 与 pending hard edge request 的 unordered pair

1. SubmitBodySourceGrants
   复用本帧 BodySource.Rigid / grant / pending grant 索引
   命中 BodySource.Rigid 且没有 adapter-owned grant / pending grant request 时提交 grant request

2. SubmitPortEdges
   复用本帧 candidate 与 cell 索引
   使用 entity id 稳定排序避免同一 pair 双向重复创建
   按四方向只查相邻 cell 的 candidate，不再每个方向扫描全量 candidate
   已有 GraphEdge + HardEdgeTag 或 pending GraphCreateRequest + HardEdgeTag 时跳过
   命中时只创建 GraphCreateRequest + HardEdgeTag
   创建 request 后立即把 unordered pair 写入本帧 pair set，避免同 tick 再次提交

3. ReleaseMissingGrants
   复用本帧 adapter-owned grant / BodySource.Rigid / pending release 索引
   source 不再拥有 BodySource.Rigid 且没有 pending release request 时提交 release
   不释放其他 key 的 grant
```

`BodySource.Rigid` 与 `Port.*` 在 `CollectFrame` 中一次读取。带 `Port.*` 和 `BodySource.Rigid` 的 entity 会沿 source grant 入口补齐 source 资格；没有 `BodySource.Rigid` 的 port marker 只会作为 edge marker 被读取，不会自己让 entity 成为 body source。

adapter grant key 固定为 `411001`，只代表 `GameplayRigidBodyRelationAdapterSystem` 这一个来源。它只能释放自己创建的 grant，不会释放 Runtime World Editor 静态 fixture grant、authoring grant 或其他未来来源。新增 rigid source 来源必须使用自己的 grant key，并在对应 Path 和测试中写清楚释放语义。

## 同 tick 编排

```text
GameplayEffectSystemGroup
-> GameplayEffectViewRebuildSystem
-> GameplayRelationUpdateSystemGroup
   -> GameplayRigidBodyRelationAdapterSystem
   -> RigidBodySourceGrantRequestSystem
   -> RigidBodySourceReleaseRequestSystem
   -> RigidBodySourceGrantResolutionSystem
   -> RigidBodySourceCommandSystem
   -> RigidBodyGraphDirtySystem
   -> GraphLifecycleSystem
   -> GraphIncidentIndexBuildSystem
   -> RigidBodyLifecycleSystem
   -> RigidBodyMemberOwnerIndexSystem
   -> GridSpatialIndexBuildSystem
-> Behavior request / resolver / movement stages
```

因此同一个 ActiveGameplay tick 内授予 `BodySource.Rigid` 和互补 `Port.*` 时，Behavior resolver 前可以读到已落地的 rigid Body 前提事实。

`RigidBodyGraphDirtySystem` 在这里是 Body 模块的 graph request dirty bridge：它读取本 tick 的 `GraphCreateRequest + HardEdgeTag`，先标记 `BodyDirtyTag<RigidBodyScopeTag>` 并记录 affected endpoint / edge / old body，再由 `GraphLifecycleSystem` 写入 `GraphEdge + HardEdgeTag`，`GraphIncidentIndexBuildSystem` 重建 endpoint incident buffer。随后 `RigidBodyLifecycleSystem` 在同 tick 优先按 affected set 和 `GraphIncidentEdge` 局部 reconcile Body，`RigidBodyMemberOwnerIndexSystem` 只在 lifecycle 写出 `BodyMemberOwnerIndexDirtyTag<RigidBodyScopeTag>` 后 patch owner affected members / bodies；缺少 owner affected set 时才 fallback 全量重建 owner index。空 Cleanup 或没有 graph/source/destroy 输入变化的稳定帧不会触发这两个重系统的全量工作。

## 设计边界

adapter 可以读：

```text
TickPipelineEvent
OwnedGameplayTag
GridPosition
GridPresenceTag
GraphEdge
HardEdgeTag
GraphCreateRequest
EntityLifecycle.CanUse
```

adapter 可以写：

```text
BodySourceGrantRequest<RigidBodyScopeTag>
BodySourceReleaseRequest<RigidBodyScopeTag>
GraphCreateRequest + HardEdgeTag
```

adapter 不能写：

```text
BodySourceTag<RigidBodyScopeTag>
BodyDirtyTag<RigidBodyScopeTag>
BodyAffectedSource<RigidBodyScopeTag>
BodyAffectedEndpoint<RigidBodyScopeTag>
BodyAffectedEdge<RigidBodyScopeTag>
BodyAffectedBody<RigidBodyScopeTag>
BodyMember
BodyMemberOwner<RigidBodyScopeTag>
GraphEdge
GridPosition
BehaviorRequest
Presentation state
persistent port cache
```

adapter 也不能把 `OwnedGameplayTag` 或本帧临时索引当作长期缓存。每次 ActiveGameplay 运行时都从当前 GE 派生视图、Grid facts、Graph facts、BodySource grant facts 和 pending request 重新判断；去重只检查当前已有或 pending 的 hard edge / grant request，以及本 update 内刚刚创建的 hard edge request，不引入持久 port connection authority。

Body local reconcile 后，adapter 仍不写 affected set；它只提交 `BodySourceGrantRequest<RigidBodyScopeTag>`、`BodySourceReleaseRequest<RigidBodyScopeTag>` 和 `GraphCreateRequest + HardEdgeTag`。affected set 由 Body 模块的 source command、graph dirty bridge 和 destroy dirty 系统从这些正式请求中派生，adapter 不成为 Body dirty authority。

## 测试清单

```text
Adapter_RightLeftAdjacentPortsCreateHardEdgeRequestOnly
RigidSourceTagCreatesGrantRequestOnly
MissingRigidSourceTagReleasesOnlyAdapterGrant
Adapter_MatchesAllCardinalComplementaryDirections
Adapter_NonAdjacentPortsDoNotCreateRequest
Adapter_NonComplementaryPortsDoNotCreateRequest
Adapter_MissingGridPresenceDoesNotCreateRequest
Adapter_PendingDestroyEndpointDoesNotCreateRequest
Adapter_ExistingHardEdgePreventsDuplicateRequest
Adapter_PendingHardEdgeRequestPreventsDuplicateRequest
Adapter_ManyPortTilesCreateOnlyAdjacentComplementaryRequests
Adapter_SamePairDiscoveredFromBothPortDirectionsCreatesOneRequest
Adapter_MultiTileSceneStillWritesOnlyRelationProtocolRequests
RigidSourceGrantRequestSkipsExistingAdapterGrantAndPendingRequest
RigidBodySourceGameplayTagMaterializesRigidBody
AdapterDoesNotDirectlyWriteAuthorityFacts
RigidPortAndSourceTagsComposeRigidBodyInOneRelationRun
GameplayRigidBodyRelationAdapterCompositeMovesTogetherThroughStandardMovePushPipeline
GameplayRigidBodyRelationAdapterCompositeMoveBlockedByWall
```

## 手动端到端验证

```text
1. 运行 `DG Entity/Debug/Setup Move Push Playtest`。
2. Play `BootStrap` 进入 `MovePushDebug`。
3. Runtime World Editor 放置 `Actor(0,0)` 与 `PushBox(1,0)`。
4. 选中 Actor，施加 `BodySource/Rigid` 和 `Port/Right` GE。
5. 选中 PushBox，施加 `BodySource/Rigid` 和 `Port/Left` GE。
6. 点击 `Full Tick`。
7. 确认 inspection 显示 owned port tag，且 hard edge 数量增加。
8. 确认 Actor / PushBox 已属于同一个 `Body<RigidBodyScopeTag>`。
9. 选中 Actor 创建 Move Right，再 Full Tick。
10. 确认 Actor 到 `(1,0)`、PushBox 到 `(2,0)`，且没有生成 PushRequest 旁路。
11. 全程确认 RuntimeWorldEditor / adapter 没有直接写 `GraphEdge`、`BodyMember`、`GridPosition` 或 `BehaviorRequest`。
12. 移除 Actor 上的 `BodySource/Rigid` GE 后 Full Tick，确认 adapter 只释放自己的 grant；如果 Actor 仍有 RuntimeWorldEditor 静态 fixture grant，最终 `BodySourceTag<RigidBodyScopeTag>` 不应立即消失。
13. 再移除最后一个 rigid source grant 后 Full Tick，确认最终 source 才被 revoke，Body lifecycle 后续拆分或销毁对应 rigid body。
```

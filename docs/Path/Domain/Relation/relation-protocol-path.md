# Relation Protocol 路径

## 目的

Relation Protocol 是 Relation 域内的对外 CRUD / Query 门面。

它解决：

```text
外部不直接拼 Tree / Graph / Body 的底层请求和 dirty tag
外部通过 RelationCrud 表达 Tree、Graph、Body source 变更
协议层只创建 request / command，不直接写最终权威事实
Relation 内部系统继续负责事实落地、生命周期和派生索引
```

它不解决：

```text
Behavior Resolver
Gameplay Request
行为后果求解
Commit
Presentation materialization
runtime scope registry
EventBus
独立缓存管线
```

在 Gameplay Pipeline Contract 中，Relation Protocol 是 future relation adapter 的唯一批准写入门面。GE tag / intent、Behavior outcome 或其他 gameplay bridge 如需改变 Relation，只能创建 Relation Protocol command request，不能直接写 `GraphEdge`、`TreeChild`、`BodyMember` 或 dirty tag。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Components/RelationCrud.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Components/RelationProtocolComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Components/BodySourceGrantComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Components/RelationProtocolGenericRegistrations.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Systems/ScopedBodySourceCommandSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Systems/ScopedBodySourceGrantRequestSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Systems/ScopedBodySourceReleaseRequestSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Systems/ScopedBodySourceGrantResolutionSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Systems/BodySourceCommandSystems.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RelationProtocolSystemTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Relation Protocol 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：Tree attach / detach / move / destroy subtree command 只落成 Tree lifecycle request，TreeLifecycleSystem 仍是 Tree 权威事实写入者。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：Graph create / retag / destroy command 只落成 Graph lifecycle request，GraphLifecycleSystem 仍是 GraphEdge 与 edge semantic tag 的权威写入者。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Body source declare / revoke command 只改变 `BodySourceTag<TScope>`，后续 scoped Body 仍由 Body lifecycle materialize。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Body source command systems 只在 TickPipelineEvent.Flags 包含 ActiveGameplay 时消费 declare / revoke request。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Protocol 使用 EntityLifecycle 判断目标可用性，Graph destroy 继续通过 GraphLifecycleSystem 和 Deferred Destroy 落地。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Relation Protocol 作为 future relation adapter 的批准 request 门面，受 Adapter / Bridge 与 authority ownership 边界约束。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：RigidBody relation adapter 通过 RelationCrud 提交 source grant / release 与 hard edge request。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\health-body-relation-adapter-path.md：HealthBody relation adapter 通过 RelationCrud 提交 health source grant / release。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 依赖 Relation Protocol 作为 future GE / Behavior relation adapter 的批准写入口。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Body 对外 source 声明收口到 Relation Protocol 的 declare / revoke request，避免外部直接写 `BodySourceTag<TScope>`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Propagation Resolver 当前通过 declaration validation 与 concrete strategy systems 只读 Relation public facts，不调用 Relation Protocol CRUD 写入口；后续 Behavior / Resolver 若要提交 Relation 变更，只能通过 Relation Protocol，不直接写底层 Relation 事实、dirty tag 或生命周期细节。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Gameplay RigidBody relation adapter 通过 RelationCrud 创建 rigid source grant 和带 `HardEdgeTag` 的 GraphCreateRequest，不直接写 Graph / Body 权威事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\health-body-relation-adapter-path.md：Gameplay HealthBody relation adapter 通过 RelationCrud 创建 health source grant，不直接写 Body 权威事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 通过 RelationCrud 创建 / 删除 rope edge request，不直接写 `GraphEdge` / `RopeEdgeTag`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-forced-adjacency-constraint-path.md：Forced Adjacency Constraint 依赖 Relation Protocol 把外部强制相邻约束创建 / 删除收口到 Graph request，求解系统只读落地后的 edge。

## 当前对外写入口

```text
RelationCrud.Attach(parent, child)
RelationCrud.Detach(child)
RelationCrud.MoveSubtree(newParent, child)
RelationCrud.DestroySubtree(root)

RelationCrud.CreateEdge(a, b).WithEdgeTag<TEdgeTag>()
RelationCrud.RetagEdge(edge).WithEdgeTag<TEdgeTag>()
RelationCrud.DestroyEdge(edge)

RelationCrud.DeclareBodySource<TScope>(source)
RelationCrud.RevokeBodySource<TScope>(source)
RelationCrud.GrantBodySource<TScope>(source, key)
RelationCrud.ReleaseBodySource<TScope>(source, key)
```

当前 Gameplay RigidBody relation adapter 是 Relation Protocol 的具体 Service/Gameplay 调用方：`BodySource.Rigid` tag view 被翻译为 `RelationCrud.GrantBodySource<RigidBodyScopeTag>`，port tag view 被翻译为 `RelationCrud.CreateEdge(a, b).WithEdgeTag<HardEdgeTag>()`，不新增独立 Graph 写入口。

`TScope` 当前只允许：

```text
RigidBodyScopeTag
HealthBodyScopeTag
```

`TEdgeTag` 当前只允许 Relation Graph 已批准的 edge semantic：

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

rope edge 可通过 approved metadata command 携带静态 definition：

```text
RelationCrud.CreateEdge(a, b).WithEdgeTag<RopeEdgeTag>().WithRopeDefinition(definitionId)
RelationCrud.RetagEdge(edge).WithEdgeTag<RopeEdgeTag>().WithRopeDefinition(definitionId)
```

`WithRopeDefinition` 只把 `RopeEdgeDefinitionRef(DefinitionId)` 写到 Graph request / retag request entity 上，不写最终 `GraphEdge`，也不携带当前距离、blocker、winner、correction、unresolved 或 presentation state。Relation Protocol 不检查 endpoint 是否 Ropeable；RWE debug UX 可以在创建 rope edge 前检查 Ropeable tag view，但正式 Graph authority 不把 GE 能力检查塞进协议或 lifecycle。

不引入 runtime registry。未批准的泛型类型会在 helper 层拒绝。

## 当前流程

```text
RelationCrud.Attach(parent, child)
-> 创建 TreeAttachRequest(parent, child)
-> 不写 TreeChild / TreeDirtyTag / Tree event
-> TreeLifecycleSystem 在 ActiveGameplay 阶段消费 request 并写 Tree 权威事实
```

```text
RelationCrud.CreateEdge(a, b).WithEdgeTag<HardEdgeTag>()
-> 创建 GraphCreateRequest(a, b)
-> request entity 上携带 HardEdgeTag
-> 不写 GraphEdge
-> Body 模块的 graph dirty bridge 可在 GraphLifecycleSystem 前读取该 request 并标记对应 BodyDirtyTag<TScope>
-> GraphLifecycleSystem 在 ActiveGameplay 阶段创建 GraphEdge 并复制 edge tags
```

```text
RelationCrud.CreateEdge(a, b).WithEdgeTag<RopeEdgeTag>().WithRopeDefinition(definitionId)
-> 创建 GraphCreateRequest(a, b)
-> request entity 上携带 RopeEdgeTag + RopeEdgeDefinitionRef
-> 不写 GraphEdge / RopeEdgeTag authority
-> GraphLifecycleSystem 在 ActiveGameplay 阶段创建 GraphEdge，并复制 rope tag 与 definition ref
```

```text
RelationCrud.CreateEdge(endpointA, endpointB).WithEdgeTag<ForcedAdjacencyConstraintEdgeTag>()
-> 创建 GraphCreateRequest(endpointA, endpointB)
-> request entity 上携带 ForcedAdjacencyConstraintEdgeTag
-> 不写 GraphEdge / ForcedAdjacencyConstraintEdgeTag authority
-> GraphLifecycleSystem 在 ActiveGameplay 阶段创建 GraphEdge，并复制强制相邻约束 tag
```

```text
RelationCrud.RetagEdge(edge).WithEdgeTag<HardEdgeTag>()
-> 创建 GraphRetagRequest(edge)
-> request entity 上携带目标完整 edge semantic 集合
-> 不直接改 edge entity
-> Body 模块可按旧 edge tag 与 request 目标 tag 的差异标记对应 BodyDirtyTag<TScope>
-> GraphLifecycleSystem 以 request 上的 edge tags 作为目标全集更新 Graph edge
```

```text
RelationCrud.DestroyEdge(edge)
-> 创建 GraphDestroyRequest(edge)
-> 不写 PendingDestroy / DestroyRequest
-> Body 模块可按当前 edge 上的 scope edge tag 标记对应 BodyDirtyTag<TScope>
-> GraphLifecycleSystem 调用 EntityLifecycle.TryRequestDestroy
-> DeferredDestroySystem 在 Cleanup 阶段标记 PendingDestroy 并最终销毁
```

```text
RelationCrud.DeclareBodySource<TScope>(source)
-> 创建 BodySourceDeclareRequest<TScope>(source)
-> 不写 BodySourceTag<TScope> / BodyDirtyTag<TScope>
-> scoped Body source command system 在 ActiveGameplay 阶段验证 EntityLifecycle.CanUse
-> 写 BodySourceTag<TScope>
-> 写 BodyDirtyTag<TScope>
-> 后续 Body lifecycle materialize Body<TScope> / BodyMember
```

```text
RelationCrud.RevokeBodySource<TScope>(source)
-> 创建 BodySourceRevokeRequest<TScope>(source)
-> 不直接改 BodyMember
-> scoped Body source command system 在 ActiveGameplay 阶段验证 EntityLifecycle.CanUse
-> 移除 BodySourceTag<TScope>
-> 写 BodyDirtyTag<TScope>
-> 后续 Body lifecycle reconcile scoped Body
```

BodySource grant 是多来源 source 贡献层，流程拆为三段：

```text
RelationCrud.GrantBodySource<TScope>(source, key)
-> 创建 BodySourceGrantRequest<TScope>(source, key)
-> grant request system 只在 ActiveGameplay 阶段消费
-> target 通过 EntityLifecycle.CanUse 且同 Source + Key 尚无 grant 时创建 BodySourceGrant<TScope>
-> request entity 被销毁
-> 不写 BodySourceTag<TScope> / BodyDirtyTag<TScope> / BodyMember
```

```text
RelationCrud.ReleaseBodySource<TScope>(source, key)
-> 创建 BodySourceReleaseRequest<TScope>(source, key)
-> release request system 只在 ActiveGameplay 阶段消费
-> 只销毁匹配 Source + Key 的 BodySourceGrant<TScope>
-> 其他 grant key 保留
-> request entity 被销毁
-> 不移除 BodySourceTag<TScope> / BodyMember
```

```text
BodySourceGrant<TScope> 当前集合
-> scoped BodySource grant resolution 在 ActiveGameplay 阶段聚合可用 Source
-> 有 grant 且 Source 尚无 BodySourceTag<TScope> 时提交 BodySourceDeclareRequest<TScope>
-> 已由 grant 管理且最后一个 grant 消失时提交 BodySourceRevokeRequest<TScope>
-> 通过 BodySourceManagedByGrants<TScope> 标记“最终 source 是 grant resolution 创建的”
-> declare / revoke 仍由 scoped Body source command system 写最终 source fact
```

resolution 只做 `Source + TScope` 粒度判断，不读取 edge、不 materialize Body、不判断 movement 规则。它的输出仍是底层 declare / revoke request，因此最终 `BodySourceTag<TScope>` 的写入点只有 `ScopedBodySourceCommandSystem<TScope>`；最终 `Body<TScope>` / `BodyMember` 的写入点仍只有 scoped Body lifecycle。

`BodySourceManagedByGrants<TScope>` 的作用是避免 resolution 撤销低层直接 declare 的 source。只有 resolution 曾经为该 source 提交过 declare，且最终 `BodySourceTag<TScope>` 仍存在时，最后一个 grant 消失才会触发 revoke。这样 debug fixture、GE adapter、authoring 等来源可以并存，任意一个来源释放时不会误删其他来源的 source 资格。

grant key 是来源身份，不是 gameplay tag id，也不是 scope id。当前已落地 key：

```text
411001: GameplayRigidBodyRelationAdapterSystem 管理 BodySource.Rigid
412001: GameplayHealthBodyRelationAdapterSystem 管理 BodySource.Health
9201001: RuntimeWorldEditor 静态 fixture 管理 Actor / PushBox / Wall rigid source
```

新增来源必须选择自己的稳定 key，并写入对应 Path / 测试；不能复用其他来源 key 来“帮忙释放” grant。

## Query 边界

外部 Behavior / Resolver 可以读取：

```text
TreeFirstChild
TreeChild
GraphEdge
edge semantic tags
GraphIncidentEdge
BodyTag
BodyTag<TScope>
BodyMember
Tree / Body lifecycle transient event
```

外部 Behavior / Resolver 不应依赖或写入：

```text
TreeDirtyTag
BodyDirtyTag<TScope>
ScopedBody* generic core systems
GraphIncidentIndexBuildSystem
TransientEventWriter
EntityLifecycle.TryRequestDestroy
PendingDestroy
DestroyRequest
```

`GraphIncidentEdge` 是只读派生索引，不是 Graph 权威事实。Graph 权威事实仍是 `GraphEdge` 加 edge semantic components。

Behavior Propagation Resolver v0 已接入这条只读边界：declaration validation 只读 request marker，concrete strategy systems 读取 `GraphIncidentEdge`、`GraphEdge`、edge semantic tag、`BodyTag<TScope>` 和 `BodyMember` 输出候选；它不调用 `RelationCrud`，不调用 Graph / Body source command helper，不提交 Relation 写请求。

## 当前边界

```text
Relation Protocol 不写 TreeChild
Relation Protocol 不写 GraphEdge
Relation Protocol 不写 BodyMember
Relation Protocol 不写 BodyDirtyTag<TScope>，Graph request 对 Body 的 dirty 标记由 Body 模块完成
Relation Protocol 不写 PendingDestroy
Relation Protocol 不创建 transient event
Relation Protocol 不新增 Behavior Resolver
Relation Protocol 不新增 EventBus
Relation Protocol 不新增 runtime scope registry
Relation Protocol 不新增独立缓存管线
BodySource grant 不成为最终 Body source authority
BodySource grant resolution 只提交 declare / revoke request，不写最终事实
BodySource grant key 只表示来源身份，不表示 gameplay tag、scope 或 target 分组
```

## 当前问题

```text
Relation Protocol 只有最小 CRUD helper，没有 resolver 查询 helper；当前 Behavior Propagation Resolver 直接读取 public facts，不把 Protocol 扩展成 Service resolver。
Body lifecycle 旧底层测试仍可以直接设置 BodySourceTag<TScope> 来覆盖内部事实系统。
非法 Relation Protocol request 当前静默消费，不产生 rejected event / trace。
```

## 下一步

```text
1. 后续 Behavior / Resolver 若需要 query helper，只提供只读判断，不写 Relation 权威事实。
2. 后续 Behavior / Resolver 若需要提交 Relation 变更，仍通过 RelationCrud 创建 request。
3. 如果需要 rejected trace，通过独立 OpenSpec 设计统一失败结果或 trace。
```

## 测试清单

```text
CrudAttach_CreatesTreeAttachRequestOnly
CrudDetach_CreatesTreeDetachRequestOnly
CrudMoveSubtree_CreatesTreeMoveSubtreeRequestOnly
CrudDestroySubtree_CreatesTreeDestroySubtreeRequestOnly
CrudCreateEdgeWithGenericTag_CreatesGraphCreateRequestOnly
CrudCreateRopeEdgeWithDefinition_CreatesGraphCreateRequestOnly
CrudCreateForcedAdjacencyConstraintEdge_CreatesGraphCreateRequestOnly
CrudRetagEdgeWithGenericTag_CreatesGraphRetagRequestOnly
CrudDestroyEdge_CreatesGraphDestroyRequestOnly
CrudDestroyRopeEdge_CreatesGraphDestroyRequestOnly
CrudDestroyForcedAdjacencyConstraintEdge_CreatesGraphDestroyRequestOnly
ProtocolRopeEdge_DoesNotRequireRopeableTag
CrudDeclareBodySource_CreatesDeclareRequestOnly
RigidDeclareRequest_ActiveGameplayWritesSourceAndDirty
RigidDeclareRequest_WaitsWithoutActiveGameplay
RigidDeclareRequest_PendingTargetIsConsumedWithoutSource
RigidDeclareRequest_MissingTargetIsConsumedWithoutSource
RigidRevokeRequest_RemovesSourceAndMarksDirty
RigidRevokeRequest_PendingTargetIsConsumedWithoutRemovingSource
RigidRevokeRequest_MissingTargetIsConsumedWithoutDirty
DeclareAndRevoke_DoNotWriteBodyMember
HealthDeclare_DoesNotDirtyRigidScope
CrudHelper_DoesNotWriteInternalDirtyTags
RetagBuilder_DeclaresFullSemanticSet
GraphDestroy_StillUsesDeferredDestroy
CrudGrantBodySource_CreatesGrantRequestOnly
RigidGrantRequest_ActiveGameplayCreatesGrantState
RigidGrantRequest_WaitsWithoutActiveGameplay
RigidReleaseRequest_RemovesOnlyMatchingGrant
RigidGrantResolution_GrantCreatesDeclareRequestOnly
RigidGrantResolution_StillGrantedDoesNotCreateRevokeRequest
RigidGrantResolution_LastGrantRemovedCreatesRevokeRequestOnly
RigidGrantResolution_DoesNotRevokeDirectDeclaredSource
HealthGrant_DoesNotDirtyRigidScope
```

## 手动端到端验证

```text
1. 在测试 world 或临时调试系统中创建 A / B 两个可用 entity。
2. 使用 RelationCrud.DeclareBodySource<RigidBodyScopeTag>(A / B) 提交 rigid source 声明。
3. 使用 RelationCrud.CreateEdge(A, B).WithEdgeTag<HardEdgeTag>() 提交 hard edge。
4. 推进 ActiveGameplay，让 Body source command system 写 BodySourceTag<RigidBodyScopeTag>，GraphLifecycleSystem 写 GraphEdge。
5. 推进 Body source dirty / graph dirty / lifecycle，确认生成一个包含 A / B 的 Body<RigidBodyScopeTag>。
6. 确认外部过程没有直接写 TreeDirtyTag、BodyDirtyTag<TScope>、GraphEdge、BodyMember、PendingDestroy 或 transient event。
7. 再使用两个不同 grant key 对同一 source 提交 `GrantBodySource<RigidBodyScopeTag>`。
8. 推进 ActiveGameplay，确认最终只存在一个 `BodySourceTag<RigidBodyScopeTag>`。
9. 释放其中一个 key 并推进 ActiveGameplay，确认 `BodySourceTag<RigidBodyScopeTag>` 仍存在。
10. 释放最后一个 key 并推进 ActiveGameplay，确认先产生 revoke request，再由 command system 移除最终 source，Body lifecycle 后续 reconcile。
```

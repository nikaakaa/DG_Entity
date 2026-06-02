# Body 路径

## 目的

Body 是 Relation 域下的 Domain 子模块，用于把单个可作用实体和组合关系统一成行为、传力、push、位移系统面对的作用单位。

当前实现是泛型 scope Body 视图：

```text
Body<TScope>
```

同一个 entity 可以同时属于不同 scope 的 Body，但在同一个 `TScope` 下最多属于一个 Body。第一版 concrete scope 是：

```text
RigidBodyScopeTag
HealthBodyScopeTag
```

`RigidBodyScopeTag` 读取 `HardEdgeTag` 作为传播边；`HealthBodyScopeTag` 读取 `HealthEdgeTag` 作为传播边。`HealthBodyScopeTag` 当前只用于验证泛型并行 Body 视图和 health edge 传播，不实现 Health commit、伤害结算或生命值权威事实写入。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Components/BodyComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Components/GenericBodyComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Components/BodyScopeComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Components/BodyGenericComponentRegistrations.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Components/GenericBodyEvents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Components/BodyGenericEventRegistrations.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodySourceDirtySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyGraphDirtySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyDirtyFromDestroySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/ScopedBodyLifecycleSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/RigidBodyScopeSystems.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Body/Systems/HealthBodyScopeSystems.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Components/BodySourceGrantComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Systems/ScopedBodySourceCommandSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Systems/ScopedBodySourceGrantRequestSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Systems/ScopedBodySourceReleaseRequestSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Systems/ScopedBodySourceGrantResolutionSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Systems/BodySourceCommandSystems.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BodyLifecycleSystemTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RelationProtocolSystemTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayBodyRelationAdapterTests.cs
```

当前源码按 generic core 和 concrete scope 聚合拆分。

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Relation Body 组件、系统和 EditMode 测试需要通过 ECS asmdef 编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：Body 不表达 ownership，Tree 提供结构身份、保存边界和删除边界；Body resolver 后续需要能从 Tree 查结构上下文。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：Body lifecycle 读取 `GraphIncidentEdge` 作为邻接入口，并逐条验证当前 `GraphEdge`、scope 对应 edge tag 与 endpoint 可用性；Graph 只提供边事实和 endpoint incident index，Body 模块自己判断某个 scope 的连通性变化是否需要 reconcile。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Rigid / Health SourceCommand、SourceDirty 兼容壳、GraphDirty、DirtyFromDestroy、Lifecycle 和 MemberOwnerIndex systems 只在 TickPipelineEvent 授权阶段工作，Lifecycle 只在存在对应 `BodyDirtyTag<TScope>` 时 reconcile Body。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Body 成员、来源边或 Body 自身进入 PendingDestroy 时，Body lifecycle 通过 EntityLifecycle 判断可用性；废弃 Body entity 通过 DestroyRequest 进入延迟销毁流程。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：scoped Body created / changed / merged / split / destroyed 事件通过 TransientEventWriter 创建。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：外部 Body source 声明通过 Relation Protocol declare / revoke request 或 scoped BodySource grant resolution 进入，避免外部直接写 `BodySourceTag<TScope>`。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Propagation Resolver 的 TargetScopedBody / IncidentEdgeScopedBody concrete strategy systems 只读 `BodyMemberOwner<TScope>`、`BodyTag<TScope>` 和 `BodyMember`，把 Actor / Target / candidate member 解析到候选 Body 与成员；后续 push / force / move 后果通过 resolver output 进入 consequence / plan / commit，只有显式声明的资源锁才进入 claim。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Contribution Reducer 按 resolver 输出的 Body<RigidBodyScopeTag> 聚合同 tick contribution，并读取 BodyMember 生成 grid displacement effect。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-forced-adjacency-constraint-path.md：Forced Adjacency Constraint 把 endpoint 归一到 `RigidBodyScopeTag` Body，单 tile 作为自己的 Body，并以 Body 为节点扩展无向 movement scope。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 通过 TargetScopedBody + RigidBodyScopeTag 把 actor / push subject 解析为作用 Body 与成员，再进入 consequence / plan / commit；默认移动冲突不再通过 claim 抢占 Body。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 的 `Actor / PushBox / Wall` debug fixture 通过 Relation Protocol grant 输入声明 `RigidBodyScopeTag` source，并在需要时创建最小 RigidBody membership，供 Move / Push 调试入口验证现有 Body resolver 链路。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 复用 Body scope、source tag、dirty tag 和 scoped lifecycle 作为底层落地事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Gameplay RigidBody relation adapter 依赖 Body lifecycle 把已落地 source / edge 合并成 `Body<RigidBodyScopeTag>`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\health-body-relation-adapter-path.md：Gameplay HealthBody relation adapter 依赖 Health Body lifecycle materialize `Body<HealthBodyScopeTag>`。

## 当前组件

```text
BodyTag
BodyTag<TScope>
BodyMember
BodySourceTag<TScope>
BodySourceGrant<TScope>
BodySourceGrantRequest<TScope>
BodySourceReleaseRequest<TScope>
BodySourceManagedByGrants<TScope>
BodyDirtyTag<TScope>
BodyAffectedSource<TScope>
BodyAffectedEndpoint<TScope>
BodyAffectedEdge<TScope>
BodyAffectedBody<TScope>
BodyMemberOwnerIndexDirtyTag<TScope>
BodyMemberOwnerAffectedBody<TScope>
BodyMemberOwnerAffectedMember<TScope>
BodyMemberOwner<TScope>
RigidBodyScopeTag
HealthBodyScopeTag
```

`BodyTag` 和 `BodyMember` 保留在 `BodyComponents.cs`。`BodyTag<TScope>`、`BodySourceTag<TScope>`、`BodyDirtyTag<TScope>`、`BodyAffectedSource<TScope>`、`BodyAffectedEndpoint<TScope>`、`BodyAffectedEdge<TScope>`、`BodyAffectedBody<TScope>`、`BodyMemberOwnerIndexDirtyTag<TScope>`、`BodyMemberOwnerAffectedBody<TScope>`、`BodyMemberOwnerAffectedMember<TScope>` 和 `BodyMemberOwner<TScope>` 放在 `GenericBodyComponents.cs`。`RigidBodyScopeTag`、`HealthBodyScopeTag` 放在 `BodyScopeComponents.cs`。

`BodyTag` 是所有 Body entity 的统一查询标记。`BodyTag<TScope>` 表达具体 scope。`BodyMember` 不泛型化，因为 scope 已在 body entity 上表达。

`BodySourceTag<TScope>` 是 Body lifecycle 读取的最终 source 资格。`BodySourceGrant<TScope>` 是 Relation Protocol 的上游多来源贡献状态，Body lifecycle 不直接读取 grant，也不把 grant 当作 Body membership。grant 只能通过 resolution 生成 `BodySourceDeclareRequest<TScope>` / `BodySourceRevokeRequest<TScope>`，再由 source command system 写入或移除最终 `BodySourceTag<TScope>`。

`BodySourceManagedByGrants<TScope>` 挂在 source entity 上，表示当前最终 source 资格是由 grant resolution 负责维护的。它只用于 resolution 判断最后一个 grant 消失后是否允许提交 revoke，不参与 Body 连通性计算。

Unity Entities 对 closed generic component 需要显式注册，因此当前在 `BodyGenericComponentRegistrations.cs` 中注册了：

```text
BodyTag<RigidBodyScopeTag>
BodyTag<HealthBodyScopeTag>
BodySourceTag<RigidBodyScopeTag>
BodySourceTag<HealthBodyScopeTag>
BodyDirtyTag<RigidBodyScopeTag>
BodyDirtyTag<HealthBodyScopeTag>
BodyAffectedSource<RigidBodyScopeTag>
BodyAffectedSource<HealthBodyScopeTag>
BodyAffectedEndpoint<RigidBodyScopeTag>
BodyAffectedEndpoint<HealthBodyScopeTag>
BodyAffectedEdge<RigidBodyScopeTag>
BodyAffectedEdge<HealthBodyScopeTag>
BodyAffectedBody<RigidBodyScopeTag>
BodyAffectedBody<HealthBodyScopeTag>
BodyMemberOwnerIndexDirtyTag<RigidBodyScopeTag>
BodyMemberOwnerIndexDirtyTag<HealthBodyScopeTag>
BodyMemberOwnerAffectedBody<RigidBodyScopeTag>
BodyMemberOwnerAffectedBody<HealthBodyScopeTag>
BodyMemberOwnerAffectedMember<RigidBodyScopeTag>
BodyMemberOwnerAffectedMember<HealthBodyScopeTag>
BodyMemberOwner<RigidBodyScopeTag>
BodyMemberOwner<HealthBodyScopeTag>
```

旧 `BodySourceTag`、`BodyDirtyTag`、`SingleEntityBodyTag`、`HardBodyTag` 已删除。单体 Body 用 `BodyMember.Length == 1` 判断，不保留额外调试标签。

## 当前事件

```text
BodyCreatedEvent<TScope>
BodyChangedEvent<TScope>
BodyMergedEvent<TScope>
BodySplitEvent<TScope>
BodyDestroyedEvent<TScope>
```

这些事件继续通过 `TransientEventWriter` 创建，并带 `TransientEventTag`。事件定义在 `GenericBodyEvents.cs`，closed generic event component 在 `BodyGenericEventRegistrations.cs` 中显式注册 Rigid / Health 两组类型。

## 当前系统

```text
RigidBodySourceDirtySystem
RigidBodyGraphDirtySystem
RigidBodyDirtyFromDestroySystem
RigidBodyLifecycleSystem

HealthBodySourceDirtySystem
HealthBodyGraphDirtySystem
HealthBodyDirtyFromDestroySystem
HealthBodyLifecycleSystem
```

系统入口是 concrete 类型，并按 scope 聚合在 `RigidBodyScopeSystems.cs` 与 `HealthBodyScopeSystems.cs`。内部复用泛型核心：

```text
ScopedBodySourceDirtySystem<TScope>
ScopedBodyGraphDirtySystem<TScope, TEdgeTag>
ScopedBodyDirtyFromDestroySystem<TScope, TEdgeTag>
ScopedBodyLifecycleSystem<TScope, TEdgeTag>
ScopedBodyMemberOwnerIndexSystem<TScope>
```

泛型核心分别位于 `ScopedBodySourceDirtySystem.cs`、`ScopedBodyGraphDirtySystem.cs`、`ScopedBodyDirtyFromDestroySystem.cs`、`ScopedBodyLifecycleSystem.cs` 和 `ScopedBodyMemberOwnerIndexSystem.cs`。

不引入 runtime scope registry、反射注册、独立事件分发或新的缓存管线。

`refactor-ecs-hot-path-query-hygiene` 后，Relation Body 热路径系统在 `OnCreate` 缓存稳定 `EntityQuery` 字段。缓存的是查询契约，不缓存跨 tick 的 `ToEntityArray` 结果；每次 update 仍只读取当前 ECS 状态并在当前 update 内释放临时数组。

`refactor-relation-body-derived-hot-path` 后，`ScopedBodySourceDirtySystem<TScope>` 只保留 tick 授权兼容壳，不再缓存或扫描全量 source / body coverage，也不再写 `BodyDirtyTag<TScope>`。正式 runtime dirty 来源收口到 source command、graph request dirty bridge 和 destroy dirty。

`refactor-relation-body-local-reconcile` 后，`BodyAffectedSource<TScope>`、`BodyAffectedEndpoint<TScope>`、`BodyAffectedEdge<TScope>` 和 `BodyAffectedBody<TScope>` 作为 scoped affected set 输入存在。affected set 只说明本次 Body lifecycle 需要检查哪些 source / endpoint / edge / old body，不是 membership、Graph 连通性或 source 资格的权威事实；最终 membership 仍从当前可用 `BodySourceTag<TScope>` 出发，通过 endpoint 上的 `GraphIncidentEdge` 读取 edge entity，并验证当前 `GraphEdge + TEdgeTag + EntityLifecycle` 后计算。affected set 在 lifecycle 消费后销毁，不跨 tick 保存。

`BodyMemberOwnerAffectedBody<TScope>` 和 `BodyMemberOwnerAffectedMember<TScope>` 是 owner index affected set。Body lifecycle 在 create / patch / retire body 时记录需要重设 owner 的当前 body 与需要移除旧 owner 的 member；`ScopedBodyMemberOwnerIndexSystem<TScope>` 只消费这些派生索引输入，不反向影响 Body membership。

## 当前流程

外部 Body source 写入口已经收口到 Relation Protocol：

```text
RelationCrud.DeclareBodySource<TScope>(source)
-> BodySourceDeclareRequest<TScope>
-> scoped Body source command system 在 ActiveGameplay 阶段写 BodySourceTag<TScope> 和 BodyDirtyTag<TScope>
-> 记录 BodyAffectedSource<TScope>，若 source 已有 BodyMemberOwner<TScope> 则记录 old body
```

```text
RelationCrud.RevokeBodySource<TScope>(source)
-> BodySourceRevokeRequest<TScope>
-> scoped Body source command system 在 ActiveGameplay 阶段移除 BodySourceTag<TScope> 并写 BodyDirtyTag<TScope>
-> 记录 BodyAffectedSource<TScope> 和 source 所在 old body
```

多来源 Body source 通过 grant 入口进入：

```text
RelationCrud.GrantBodySource<TScope>(source, key)
-> BodySourceGrantRequest<TScope>
-> ScopedBodySourceGrantRequestSystem<TScope>
-> BodySourceGrant<TScope>(source, key)
-> ScopedBodySourceGrantResolutionSystem<TScope>
-> BodySourceDeclareRequest<TScope>
-> ScopedBodySourceCommandSystem<TScope>
-> BodySourceTag<TScope> + BodyDirtyTag<TScope>
-> ScopedBodyLifecycleSystem<TScope, TEdgeTag>
-> Body<TScope>
```

释放其中一个来源时：

```text
RelationCrud.ReleaseBodySource<TScope>(source, key)
-> BodySourceReleaseRequest<TScope>
-> ScopedBodySourceReleaseRequestSystem<TScope>
-> 只删除匹配 source + key 的 BodySourceGrant<TScope>
-> 如果 source 仍有其他 grant，resolution 不提交 revoke
-> 如果 source 没有任何 grant 且带 BodySourceManagedByGrants<TScope>，resolution 提交 BodySourceRevokeRequest<TScope>
-> command system 移除 BodySourceTag<TScope> 并写 BodyDirtyTag<TScope>
-> Body lifecycle reconcile
```

grant key 是来源身份。当前 Runtime World Editor 静态 fixture、RigidBody relation adapter、HealthBody relation adapter 分别使用独立 key；互相不能释放对方的 grant。外部 Behavior / Resolver 不应直接添加或移除 `BodySourceTag<TScope>`，也不应直接写 `BodyDirtyTag<TScope>`。

`PlayerControllerBodySource` 属于 Presentation debug input 数据，只说明玩家输入当前指向哪个 Actor / body member。它不是 `BodySourceTag<TScope>`，不会让实体成为 Body source，也不触发 BodyDirty / Body lifecycle。Runtime World Editor 创建或更新该组件时，也不能借它绕过 Relation Protocol 写正式 Body membership；它只允许在自己管理的 `Actor / PushBox / Wall` debug fixture 上通过 `RelationCrud.GrantBodySource<RigidBodyScopeTag>` 提交静态 fixture grant，并在需要时创建或修复最小 `BodyTag<RigidBodyScopeTag> + BodyMember + BodyMemberOwner<RigidBodyScopeTag>`，供 Move / Push 调试链路读取。

Runtime World Editor 的最小 RigidBody membership 是 Presentation/Debug fixture 兼容切片，不是长期 Body 写入口。它只覆盖自己创建的单成员调试实体，目的是让 `Set Player`、按钮 Move 和 inspection 在当前帧能找到一个可读 body；同一实体仍会提交静态 fixture grant，后续 ActiveGameplay 授权阶段仍按 Relation Protocol / Body lifecycle 落地 source、dirty 和正式 reconcile。新 gameplay、authoring、GE adapter 或 resolver 不能复用这段 debug 创建逻辑来绕过 Body lifecycle。

Behavior Propagation Resolver 当前只读 Body public facts，具体求解已拆到 concrete strategy systems：

```text
TargetScopedBody
-> 通过 BodyMemberOwner<TScope> 查找包含 Target 的 Body<TScope>
-> 输出 BehaviorResolvedBody / BehaviorResolvedMember

IncidentEdgeScopedBody
-> 通过 BodyMemberOwner<TScope> 查找 origin 所在 Body<TScope>
-> 从 origin body 的 BodyMember 读取 GraphIncidentEdge
-> 通过 BodyMemberOwner<TScope> 把 edge 另一端解析回同一 TScope 的 candidate Body
```

Resolver 不写 `BodyMember`，不写 `BodyMemberOwner<TScope>`，不写 `BodyDirtyTag<TScope>`，不写 `BodySourceTag<TScope>`，不创建或销毁 Body entity。Body lifecycle 和 `ScopedBodyMemberOwnerIndexSystem<TScope>` 仍是 Body 权威事实与派生索引的 materialize / reconcile 路径。

```text
BodySourceDeclareRequest<TScope>
-> scope 对应 SourceCommand system 写 BodySourceTag<TScope>
-> 写 BodyDirtyTag<TScope> 和 BodyAffectedSource<TScope>
-> scope 对应 Lifecycle system reconcile Body<TScope>
-> 创建带 BodyTag + BodyTag<TScope> 的 Body entity
-> 写 BodyMember(entity)
-> Lifecycle 写 BodyMemberOwnerIndexDirtyTag<TScope>
-> Lifecycle 记录 BodyMemberOwnerAffectedBody<TScope> / BodyMemberOwnerAffectedMember<TScope>
-> scope 对应 MemberOwnerIndex system patch affected owner index
-> 清除 BodyMemberOwnerIndexDirtyTag<TScope> 和 owner affected set
-> 通过 TransientEventWriter 产生 BodyCreatedEvent<TScope>
```

```text
GraphCreateRequest / GraphRetagRequest / GraphDestroyRequest + scope 对应 edge tag 变化
-> scope 对应 GraphDirty system 在 GraphLifecycleSystem 前读取 request
-> 写 BodyDirtyTag<TScope>，并记录 affected endpoint / edge / old body
-> GraphLifecycleSystem 仍只写 GraphEdge / edge tag 或 DestroyRequest
-> GraphIncidentIndexBuildSystem 在 dirty 时重建 endpoint incident buffer
-> Lifecycle 优先按 affected set 局部 reconcile；缺少 affected set 时才 fallback 到全 scope reconcile
-> Lifecycle 读取当前可用 BodySourceTag<TScope> 和 GraphIncidentEdge，并逐条验证 GraphEdge + TEdgeTag
-> 只沿同时满足 source 资格和 edge 传播规则的节点连通
-> materialize Body<TScope>
-> 产生 scope 可识别的 BodyChangedEvent<TScope> / BodyMergedEvent<TScope>
```

`RigidBodyGraphDirtySystem` / `HealthBodyGraphDirtySystem` 不再在稳定 `ActiveGameplay` 或空 `Cleanup` 管线里全量审计 `BodySourceTag`、`BodyMember` 与 `GraphEdge` 的一致性。它们只在 `ActiveGameplay` 阶段读取当前 tick 的 Graph lifecycle request，并在 request 上的 scope edge tag 集合可能改变该 scope 连通性时写 coarse `BodyDirtyTag<TScope>` 和 scoped affected set。Body lifecycle 有 affected set 时只重算 affected old body / source / endpoint 的候选集合；没有 affected set 但存在 `BodyDirtyTag<TScope>` 时保留全量 fallback，保护测试、调试修复和旧入口。

`ScopedBodySourceDirtySystem<TScope>` 只保留 `TickPipelineEvent` 授权壳，不再做 source coverage 兼容补偿，也不在 `ActiveGameplay` 或默认空 `Cleanup` 管线里扫描 source / body coverage。Cleanup 下的合法 dirty 来源是 `EntityDestroyingEvent`：

```text
DeferredDestroySystem(Cleanup)
-> EntityDestroyingEvent
-> ScopedBodyDirtyFromDestroySystem<TScope, TEdgeTag> 在 TickCommitSystemGroup 中晚于 DeferredDestroySystem 读取事件
-> 如果销毁 source / scope edge / endpoint / body 会影响 Body lifecycle，写 BodyDirtyTag<TScope>
-> 记录 affected source / edge / endpoint / old body
-> 下一次 ActiveGameplay 或 Cleanup 授权的 relation lifecycle 消费 dirty 和 affected set
```

局部 reconcile 流程：

```text
BodyDirtyTag<TScope> + affected set
-> 收集 affected old body 的旧成员
-> 加入 affected source / endpoint 中当前仍可用且仍有 BodySourceTag<TScope> 的 source
-> 通过 source endpoint 的 GraphIncidentEdge 扩展候选集合
-> 对每条 incident edge 验证当前 GraphEdge、TEdgeTag、endpoint 可用性和 opposite BodySourceTag<TScope>
-> 计算 connected components
-> 最大 component 或 overlap 最多的 component 复用 old body identity
-> 其他 split / new component 创建新 Body entity
-> 无剩余可用 component 的 old body 移除 Body 组件并通过 EntityLifecycle.TryRequestDestroy 延迟销毁
-> 写 BodyMemberOwnerIndexDirtyTag<TScope>
-> 记录 BodyMemberOwnerAffectedBody<TScope> / BodyMemberOwnerAffectedMember<TScope>
-> 清理 BodyDirtyTag<TScope> 和 affected set
```

局部 reconcile 不建立长期 Graph adjacency cache，不新增分帧调度器，不让 Graph / Behavior / Presentation 写 Body facts。候选 graph lookup 只在当前 lifecycle update 内存在。

`BodyMemberOwner<TScope>` 是 resolver 读取的派生索引。`ScopedBodyMemberOwnerIndexSystem<TScope>` 只有同时存在 `TickPipelineEvent` 和 `BodyMemberOwnerIndexDirtyTag<TScope>` 时才更新索引；存在 owner affected set 时只移除 affected member 的旧 owner，并从 affected body 当前 `BodyMember` 写回 owner。只有 dirty tag 存在但缺少 owner affected set 时才保留全量 clear + rebuild fallback；稳定帧和空 Cleanup 不再重建 owner index。

GE port 连接形成组合体时也走同一条路径：bridge 不写 Body facts，只让 GraphLifecycleSystem 先落地 `GraphEdge + HardEdgeTag`，随后 RigidBodyGraphDirtySystem / RigidBodyLifecycleSystem reconcile `Body<RigidBodyScopeTag>`。

GE body source 连接形成组合体时分成 source 与 edge 两条输入：

```text
OwnedGameplayTag(BodySource.Rigid)
-> GameplayRigidBodyRelationAdapterSystem
-> BodySourceGrantRequest<RigidBodyScopeTag>
-> BodySourceTag<RigidBodyScopeTag>
```

```text
OwnedGameplayTag(Port.Right / Port.Left)
-> GameplayRigidBodyRelationAdapterSystem
-> GraphCreateRequest + HardEdgeTag
-> GraphEdge + HardEdgeTag
```

只有 source 和对应 edge 都落地后，RigidBody lifecycle 才能把多个 source 合并到同一个 `Body<RigidBodyScopeTag>`。`BodySource.Rigid` grant 本身不会创建 edge；`Port.*` edge marker 本身也不会让缺少 source 资格的 entity 加入 Body。

```text
edge 连接到缺少 BodySourceTag<TScope> 的 endpoint
-> 该 scope 的传播在该 endpoint 截断
-> 无 source 的 entity 不会被拉进 Body<TScope>
```

```text
source、edge、endpoint 或 body 进入 PendingDestroy
-> DirtyFromDestroy 在 commit cleanup 阶段标记对应 BodyDirtyTag<TScope>
-> 下一次授权的 Body lifecycle 消费 dirty 和 affected set
-> Lifecycle 跳过不可用 source、edge、endpoint 和 body
-> 废弃旧 Body 时移除 BodyTag<TScope> / BodyTag / BodyMember
-> 调用 EntityLifecycle.TryRequestDestroy 创建 DestroyRequest
-> 真实销毁交给 DeferredDestroySystem
```

## 设计边界

```text
Body 有 ECS entity 和完整生命周期
Body scope 用泛型 tag 表达，不用 enum / bitmask 或 runtime registry
同一 entity 在同一 TScope 下最多属于一个 Body
同一 entity 可以在不同 TScope 下属于不同 Body
BodyMember 不表达 scope，scope 属于 body entity
entity 侧 BodySourceTag<TScope> 定义成员资格
BodySourceGrant<TScope> 只表达上游来源贡献，不定义最终成员资格
edge 侧业务 tag 定义传播规则
edge tag 不是 TScope
Body 不表达 Tree ownership
Body 不直接创建 GraphEdge
Body 不绕过 Commit 写 GridPosition
Body 不替代 Actor / Caster / BehaviorRuntime owner
Body 保留局部细节入口：成员、Tree 上下文、GraphEdge、传播路径仍可被 resolver 查询
TScope 类型放在 Domain 公共 Body scope 契约中；Behavior 消费 scope，不让 Body lifecycle 依赖 Behavior 程序集
scope lifecycle 复用现有 transient event 系统，不新增事件分发路径
Graph lifecycle 不写 BodyDirtyTag<TScope>；Body 模块只读取 Graph request 来标记 scoped dirty
Graph lifecycle 不写 BodyAffected*<TScope>；affected set 由 Body source command、Body graph dirty bridge 和 Body dirty-from-destroy 系统写入
BodyMemberOwner<TScope> 只由 Body owner index 系统 patch 或 fallback rebuild；Body lifecycle 只记录 owner affected set，并通过 BodyMemberOwnerIndexDirtyTag<TScope> gate 触发
```

## 当前未实现

```text
BodyMember 位移 request / solver / commit
BehaviorRequest 的 request type / typed declaration 到 resolver marker 的配置生成 / 参数解释
真实 Health commit、伤害结算或生命值共享事实写入
Presentation cue 迁移到 Body result
复杂 Body 合并 / 拆分状态迁移
Body Result / Event 与 BehaviorRuntime 的 RequestId 回链
```

## 下一步

```text
1. 通过独立 OpenSpec 设计 BehaviorRequest 的 request type / typed declaration 到 resolver marker 的配置生成，让行为请求显式声明 strategy marker、`BehaviorResolveScope<TScope>` 和 EdgeFilter marker。
2. 新增显式 scope 的 BodyMember 位移 request / result。
3. 在 Claim / 行为后果求解中消费 resolver candidate。
4. 将 Presentation cue 接到 Body displacement result。
5. 如果需要把 HardEdgeTag 改名为 RigidEdgeTag，另开 OpenSpec 做命名迁移。
```

## 测试清单

```text
GenericBodyScope_CreatesRigidSingleBodyForRigidSource
GenericBodyScope_CreatesHealthSingleBodyForHealthSource
GenericBodyScope_AllowsSameEntityInRigidAndHealthBodies
GenericBodyScope_PreventsDuplicateMembershipWithinRigidScope
GenericBodyScope_PreventsDuplicateMembershipWithinHealthScope
RigidBodyScope_HardEdgeMergesRigidSources
HealthBodyScope_HealthEdgeMergesHealthSources
RigidBodyScope_HealthEdgeDoesNotMergeRigidSources
HealthBodyScope_HardEdgeDoesNotMergeHealthSources
GenericBodyScope_EdgeWithoutScopeSourceEndpointIsCut
GenericBodyScope_TreeMembershipDoesNotMergeScopeBodies
GenericBodyScope_PendingDestroySourceIsExcluded
GenericBodyScope_PendingDestroyEdgeIsExcluded
GenericBodyScope_PendingDestroyEndpointIsExcluded
RigidBodyScope_DirtyOnlyRebuildsRigidScope
HealthBodyScope_DirtyOnlyRebuildsHealthScope
GenericBodyScope_WaitsWithoutAuthorizedTick
GenericBodyScope_WaitsWithoutScopedDirty
GenericBodyScope_EventsUseTransientEventWriter
GenericBodyScope_EventsIdentifyScope
GenericBodyScope_DoesNotWriteGridPositionTreeChildOrGraphEdge
GenericBodyScope_ObsoleteBodyUsesDeferredDestroy
RigidBodyDirtyFromDestroy_MarksOnlyRigidDirtyForHardEdgeAndEndpoint
HealthBodyDirtyFromDestroy_MarksOnlyHealthDirtyForHealthEdge
RigidBodyGraphDirty_HardCreateRequestMarksRigidDirtyBeforeGraphLifecycle
HealthBodyGraphDirty_HealthCreateRequestMarksOnlyHealthDirty
BodyGraphDirty_CreateRequestWithoutScopeTagDoesNotMarkDirty
RigidBodyGraphDirty_RetagAddingHardTagMarksRigidDirty
RigidBodyGraphDirty_RetagRemovingHardTagMarksRigidDirty
RigidBodyGraphDirty_RetagKeepingHardTagDoesNotMarkDirty
RigidBodyGraphDirty_DestroyHardEdgeRequestMarksRigidDirty
BodyGraphDirty_DestroyRequestWithoutScopeTagDoesNotMarkDirty
BodyGraphDirty_MissingRetagTargetDoesNotWriteGraphOrBodyFacts
BodyGraphDirty_InvalidCreateRequestDoesNotMarkDirty
RigidBodyGraphDirty_EmptyCleanupDoesNotAuditGraphBodyMismatch
RigidBodyGraphDirty_StableActiveGameplayWithoutRequestDoesNotAuditGraphBodyMismatch
RigidBodySourceDirty_EmptyCleanupDoesNotAuditSourceCoverage
RigidBodySourceDirty_StableActiveGameplayDoesNotAuditUncoveredSource
RigidBodySourceDirty_StableActiveGameplayDoesNotAuditInvalidBodyMember
RigidBodyMemberOwnerIndex_WaitsWithoutOwnerIndexDirty
RigidBodyLifecycle_GraphCreateRequestMergesAfterIncidentIndexRebuild
RigidBodyLifecycle_IncidentEdgeWithoutScopeTagIsIgnored
RigidBodyLifecycle_StaleIncidentEdgeIsIgnored
RigidBodyLifecycle_OwnerIndexAffectedPatchDoesNotClearUnrelatedOwner
RigidBodyLifecycle_OwnerIndexPatchRemovesRevokedMemberOwner
RigidBodyLifecycle_OwnerIndexPatchUpdatesSplitMembers
RigidBodyLifecycle_OwnerIndexPatchRemovesRetiredBodyMemberOwner
RigidBodyLifecycle_ReconcileMarksOwnerIndexDirtyAndOwnerIndexRebuilds
RelationBodyHotPathSystemsCacheStableEntityQueries
RelationBodyDerivedHotPathDoesNotKeepGlobalCoverageOrEdgeScanQueries
TargetHotPathSystemsDoNotCreateEntityQueryInsideUpdateHelpers
BehaviorPropagationResolver_TargetScopedBody_ResolvesRigidBody
BehaviorPropagationResolver_TargetScopedBody_ResolvesHealthBody
BehaviorPropagationResolver_TargetScopedBody_RejectsWrongScope
BehaviorPropagationResolver_IncidentEdgeScopedBody_UsesSelectedHardEdgeFilter
BehaviorPropagationResolver_AmbiguousScopedBodyFailsDeterministically
BehaviorPropagationResolver_DoesNotWriteWorldFactsDirectly
```

## 手动端到端验证

```text
1. 在测试场景或调试 world 中创建 A / B / C 三个可用 entity。
2. 给 A / B 添加 BodySourceTag<RigidBodyScopeTag>。
3. 给 A / C 添加 BodySourceTag<HealthBodyScopeTag>。
4. 创建 GraphCreateRequest(A, B) + HardEdgeTag。
5. 创建 GraphCreateRequest(A, C) + HealthEdgeTag。
6. 推进 ActiveGameplay，确认生成一个包含 A/B 的 Body<RigidBodyScopeTag>。
7. 确认生成一个包含 A/C 的 Body<HealthBodyScopeTag>。
8. 确认 A 同时出现在两个不同 scope 的 BodyMember 中。
9. 移除或 pending destroy HardEdgeTag 对应 edge，推进 Cleanup / ActiveGameplay。
10. 确认 destroy event 或 graph request 驱动 rigid dirty，rigid body 拆分或更新，但 health body 不被重建或销毁。
11. 移除或 pending destroy HealthEdgeTag 对应 edge，推进 Cleanup / ActiveGameplay。
12. 确认 health body 拆分或更新，但 rigid body 不被重建或销毁。
13. 连续推进多个没有 graph/source/destroy 变化的默认 Cleanup 帧，确认 RigidBodyGraphDirtySystem 与 RigidBodyMemberOwnerIndexSystem 不持续产生全量审计 / 重建成本。
```

# Body 路径

## 目的

Body 是 Relation 域下的 Domain 子模块，用于把单个可作用实体和组合刚体统一成行为、传力、push、位移系统面对的作用单位。

当前已实现第一版 Relation Body lifecycle：`BodySourceTag` 产生单体 Body，`RelationEdge + HardRelationTag` 产生 HardBody，BodySource 覆盖不一致、Hard relation 变化或 PendingDestroy 会写入 `BodyDirtyTag`，随后由 lifecycle reconcile BodyMember。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/Body/BodyComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation/Body/BodyEvents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Body/RelationBodySourceDirtySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Body/RelationBodyDirtyFromDestroySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation/Body/RelationBodyLifecycleSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BodyLifecycleSystemTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Relation Body 组件、系统和 EditMode 测试需要通过 ECS asmdef 编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：Body 不表达 ownership，Tree 提供结构身份、保存边界和删除边界；Body resolver 需要能从 Tree 查结构上下文。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：Body lifecycle 读取 RelationEdge 和业务 relation tag；`HardRelationTag` 是 HardBody 合并 / 拆分的图边输入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：RelationBodySourceDirtySystem 和 RelationBodyLifecycleSystem 只在 TickPipelineEvent 包含 ActiveGameplay 或 Cleanup 时工作，RelationBodyLifecycleSystem 只在存在 BodyDirtyTag 时 reconcile Body。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Body 成员、来源边或 Body 自身进入 PendingDestroy 时，Body lifecycle 通过 EntityLifecycle 判断可用性；废弃 Body entity 通过 DestroyRequest 进入延迟销毁流程。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Body created / changed / merged / split / destroyed 事件通过 TransientEventWriter 创建。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior VM Runtime 后续的 push / force / move intent 应解析到 Body，而不是 Subject。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Subject\subject-displacement-path.md：SubjectDisplacement 是迁移前测试切片，目标迁移方向是删除 Subject 概念并改为 BodyMember 位移。

## 目标组件

```text
BodyTag
BodyMember
SingleEntityBodyTag
HardBodyTag
BodySourceTag
BodyDirtyTag
BodyCreatedEvent
BodyChangedEvent
BodyMergedEvent
BodySplitEvent
BodyDestroyedEvent
```

具体实现时优先使用 tag / data component 表达 Body 类型和来源，不用共享 enum 把业务语义塞进同一个字段。

## 目标流程

```text
BodySourceTag entity 出现
-> RelationBodySourceDirtySystem 检测到可用 source 没有 BodyMember 覆盖
-> 写 BodyDirtyTag
-> RelationBodyLifecycleSystem 创建 SingleEntityBody
-> 写 BodyMember(entity)

RelationEdge(A, B) + HardRelationTag 出现
-> RelationLifecycleSystem 写 BodyDirtyTag
-> RelationBodyLifecycleSystem 读取当前可用 relation facts
-> A / B 所在连通分量 materialize 为 HardBody
-> 写 BodyMember buffer
-> 产生 BodyCreated / BodyChanged / BodyMerged 事件

HardRelationTag 移除或 edge 进入 PendingDestroy
-> RelationLifecycleSystem 或 RelationBodyDirtyFromDestroySystem 写 BodyDirtyTag
-> Body lifecycle 重新计算受影响连通分量
-> 拆分为新的 SingleEntityBody 或 HardBody
-> 旧 Body 移出普通 Body 查询并通过 DestroyRequest 延迟销毁
-> 产生 BodySplit / BodyDestroyed 事件

Grid displacement / push / force request
-> Resolve target 到 Body
-> 读取 BodyMember
-> Solver / Commit 写 GridPosition 或其他事实
```

## 当前旧语义

当前代码中已经存在：

```text
RelationGroup
RigidRelationGroupTag
RelationGroupMember
SubjectDisplacementRequest
SubjectDisplacementResult
```

这些是 Body 之前的窄切片：

```text
RelationGroup 当前只从 HardRelationTag 派生 rigid cache
SubjectDisplacement 当前只保留 request / result 组件；系统实现不作为 Body lifecycle 的依赖
```

目标迁移方向：

```text
删除 Subject 概念
用 Body 表达单体和组合刚体的统一作用单位
HardRelationTag 从 rigid RelationGroup cache 输入升级为 HardBody lifecycle 输入
Grid 位移改为读取 BodyMember
```

## 设计边界

```text
Body 有 ECS entity 和完整生命周期
Body 下的成员是 entity
Body 不表达 Tree ownership
Body 不直接创建 RelationEdge
Body 不绕过 Commit 写 GridPosition
Body 不替代 Actor / Caster / BehaviorRuntime owner
Body 可以作为行为 target，但非物理行为主体不必须是 Body
Body 保留局部细节入口：成员、Tree 上下文、RelationEdge、传播路径仍可被 resolver 查询
Body 不读取 RelationGroup 作为权威来源；RelationGroup 仍是旧派生缓存
RelationBodyLifecycleSystem 不在无 BodyDirtyTag 时主动全量 reconcile；BodySource 覆盖不一致由 RelationBodySourceDirtySystem 在 TickEnd 管线内转成 dirty
```

## 当前问题

```text
尚未实现 BodyMember 位移 request / solver / commit
尚未定义 PushableTag 是否替代或补充 BodySourceTag
尚未定义复杂 Body 合并 / 拆分状态迁移
尚未定义 Body 与现有 RelationGroup 的迁移步骤
尚未定义 Body Result / Event 与 BehaviorRuntime 的 RequestId 回链
SubjectDisplacement 仍是当前代码中的临时测试切片
```

## 下一步

```text
1. 将 SubjectDisplacement 迁移为 BodyMember 位移 request / result。
2. 设计 Body resolver，支持 entity / tree node / body / edge 入口解析。
3. 将 Presentation cue 从 SubjectDisplacementResult 迁移到 Body displacement result。
4. 后续 Behavior VM / Motion Resolve 读取 BodyMember，不再分叉处理单体和组合刚体。
```

## 测试清单

```text
BodyLifecycle_CreatesSingleEntityBodyForBodySource
BodyLifecycle_HardRelationMergesBodies
BodyLifecycle_RemovingHardRelationSplitsBodies
BodyLifecycle_PendingDestroyEdgeIsExcluded
BodyLifecycle_PendingDestroyEndpointIsExcluded
BodyLifecycle_DoesNotChangeTreeParent
BodyLifecycle_DoesNotWriteGridPosition
BodyLifecycle_WaitsWithoutActiveGameplayOrCleanupFlag
BodyLifecycle_WaitsWithoutDirty
BodySourceDirty_MarksDirtyForNewBodySource
BodySourceDirty_MarksDirtyWhenBodyMemberLosesBodySource
BodySourceDirty_MarksDirtyWhenBodyMemberPendingDestroy
BodyLifecycle_EmitsCreatedAndChangedEvents
BodyLifecycle_EmitsMergedAndSplitEvents
BodyLifecycle_UsesTransientEventWriterEvents
BodyLifecycle_DoesNotCreateBodyFromTreeMembershipAlone
BodyLifecycle_DoesNotConsumeRelationGroupAsAuthority
```

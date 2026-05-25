# Tree 路径

## 目的

Tree 是 Relation 域内的结构边界维护层。
它只维护强归属树，不表达行为传播、力传播、硬连接、绳子、电路或接触传播。

它负责：

```text
建立父子关系
断开父子关系
重挂 subtree
维护 FirstChild / Parent / NextSibling 链表
防止 parent cycle
标记 TreeDirtyTag
发送 Tree 关系事件
```

它不负责：

```text
GridPosition
GraphEdge
派生传播缓存
行为后果求解
行为展开
真实删除 subtree
外部引用清理
连续 subtree 缓存重建
```

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Tree/Components/TreeComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Tree/Components/TreeEvents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Tree/Components/TreeLifecycleComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Tree/Systems/TreeLifecycleSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Event/Systems/TransientEventWriter.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/TreeLifecycleSystemTests.cs
```

## 依赖了谁
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Tree 组件、系统和 EditMode 测试需要通过 ECS asmdef 编译
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：TreeLifecycleSystem 挂在 TickDomainSystemGroup，并只在 TickPipelineEvent.Flags 包含 ActiveGameplay 时消费结构请求
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：TreeLifecycleSystem 通过 TransientEventWriter 创建 TreeAttachedEvent / TreeDetachedEvent / TreeSubtreeDestroyingEvent
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Tree subtree delete 的真实销毁边界后续应接入 Deferred Destroy

## 被谁依赖
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：Relation Graph 使用 Tree 作为当前 Structure boundary / subtree 删除边界
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Program Runtime Foundation 当前不读取 Tree；后续 Resolver 计划通过 TreeChild / Tree root 解析结构目标和边界
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Body 不表达 ownership，Tree 提供结构身份、保存边界和删除边界；Body resolver 需要能从 Tree 查结构上下文
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 通过 Tree lifecycle request 收口外部 Tree 写入口，TreeLifecycleSystem 仍负责写 Tree 权威事实

## 当前组件

```text
TreeTag
TreeFirstChild
TreeChild
TreeDirtyTag
TreeAttachRequest
TreeDetachRequest
TreeMoveSubtreeRequest
TreeDestroySubtreeRequest
TreeAttachedEvent
TreeDetachedEvent
TreeSubtreeDestroyingEvent
```

## 当前结构

Tree 的权威事实是链表：

```text
Parent.TreeFirstChild.Value -> 第一个 child
Child.TreeChild.Parent -> parent
Child.TreeChild.NextSibling -> 下一个兄弟
```

新增 child 采用头插：

```text
oldFirstChild = parent.FirstChild
parent.FirstChild = child
child.NextSibling = oldFirstChild
```

child 遍历顺序只表达当前链表顺序，不表达业务顺序。

## 当前流程

外部写入口已经收口到 Relation Protocol：

```text
RelationCrud.Attach(parent, child) -> TreeAttachRequest
RelationCrud.Detach(child) -> TreeDetachRequest
RelationCrud.MoveSubtree(newParent, child) -> TreeMoveSubtreeRequest
RelationCrud.DestroySubtree(root) -> TreeDestroySubtreeRequest
```

Protocol helper 只创建 request，不直接写 `TreeChild`、`TreeDirtyTag` 或 Tree transient event。

TreeLifecycleSystem 的执行入口：

```text
TickPipelineEvent
-> TickDomainSystemGroup
-> Flags 必须包含 ActiveGameplay
-> TreeLifecycleSystem 才消费 Attach / Detach / MoveSubtree / DestroySubtree 请求
```

没有 TickPipelineEvent，或 event 不包含 ActiveGameplay 时，Tree 请求保留。

### Attach

```text
TreeAttachRequest
-> Parent / Child 必须通过 EntityLifecycle.CanUse
-> 检查 Parent != Child
-> 检查不会形成 parent cycle
-> 如果 Child 已有 Parent，先从旧 Parent detach
-> Child 头插到 Parent 的 child 链
-> Parent 到 root 全部标 TreeDirtyTag
-> 通过 TransientEventWriter 发 TreeAttachedEvent
```

### Detach

```text
TreeDetachRequest
-> Child 必须通过 EntityLifecycle.CanUse
-> 从旧 Parent 的 child 链中摘掉 Child
-> 移除 Child 的 TreeChild
-> 旧 Parent 到 root 全部标 TreeDirtyTag
-> 通过 TransientEventWriter 发 TreeDetachedEvent
```

### MoveSubtree

```text
TreeMoveSubtreeRequest
-> NewParent / Child 必须通过 EntityLifecycle.CanUse
-> Detach Child
-> Attach Child 到 NewParent
```

MoveSubtree 会标脏：

```text
旧 Parent 到旧 root
新 Parent 到新 root
```

Child 自己的 descendants 没变，因此不因为 reparent 标脏。

## Dirty 冒泡规则

TreeDirtyTag 表示这个节点的 flattened subtree 缓存失效，不是权威链表的一部分。
权威链表每次修改后立刻生效，不依赖 dirty。

Dirty 向上冒泡用于未来的连续 subtree 缓存：

```text
MarkDirtyUpward(entity)
-> 标 entity
-> 读取 entity.Parent
-> 标 parent
-> 重复到 root
```

原因是任意节点的 child 链变化，都会让自己和所有祖先的 flattened subtree 缓存失效。

## 当前边界

```text
Tree 只维护强归属树和 dirty 标记
Tree 是 Structure boundary，不是行为传播图
Tree 不定义 PendingDestroy 可用性规则，只调用底层 EntityLifecycle
Tree 不定义瞬时事件创建规则，只调用底层 TransientEventWriter
行为传播、力传播、硬链接、绳子、电路等应进入 Relation Graph
临时连接不写入 Tree 父子链，避免污染删除 / 保存 / 血量边界
FlattenedSubtreeCache 后续由独立缓存系统消费 TreeDirtyTag 并重建
当前 dirty 只向上冒泡，不标被挂载或被摘除的 child
TreeDestroySubtreeRequest 目前只发 TreeSubtreeDestroyingEvent
真实 subtree 删除应接入 Deferred Destroy
接入后 subtree 内实体在 PendingDestroy 期间视为逻辑死亡，普通 Tree / Relation / Behavior 业务查询应跳过
非法请求现在静默失败
还没有 rejected event / trace
```

## 下一步

```text
1. 明确 Tree 只作为 Structure boundary
2. 增加 FlattenedSubtreeCache 与缓存重建系统
3. 缓存系统消费 TreeDirtyTag 后清理 dirty
4. 单独设计 Tree subtree delete，并通过 Relation Graph 清理跨边界关系
5. 增加 rejected event 或 trace
```

## 测试清单

```text
AttachRequest_LinksChildToParentAndEmitsEvent
DetachRequest_RemovesMiddleChildAndRepairsSiblingChain
MoveSubtreeRequest_ReparentsChildWithoutChangingDescendants
AttachRequest_MarksParentAncestorsDirty
DetachRequest_MarksOldParentAncestorsDirty
MoveSubtreeRequest_MarksOldAndNewParentAncestorsDirty
AttachRequest_RejectsAncestorCycleAndConsumesRequest
AttachRequest_DefaultCleanupTickDoesNotConsumeRequest
AttachRequest_ConsumesPendingTargetWithoutLinking
DetachRequest_ConsumesPendingChildWithoutDetaching
MoveSubtreeRequest_ConsumesPendingTargetWithoutMoving
DestroySubtreeRequest_ConsumesPendingRootWithoutEvent
```

# 组合体 Entity 架构目标

## 目标

建立一套用于玩家搭建结构、蛇、车、Boss 和机关的组合体 Entity 架构。

这套架构要解决：

```text
地图上只有具体实体
具体实体可以被系统识别并组织成组合体
组合体可以嵌套
行为可以作用于任意节点
行为最终通过仲裁和计划写入事实
新增行为不修改主管线
硬链接、绳子、轮轴等约束不污染父子关系
```

## 核心结论

组合体父子关系是组合体专用的 Entity 级抽象关系。

它只表达：

```text
谁属于谁
谁被谁组织
哪一组 Entity 形成一个组合体结构
```

它不表达：

```text
运动约束
硬链接
绳子链接
推挤传递
行为控制权
格子占用
Transform 父子
```

## 关系分层决策

当前架构按三层理解关系：

```text
Tree = Boundary
Graph = Propagation
Body = Action Unit
```

含义：

```text
组合体树表达强归属、删除边界、保存边界
关系图表达行为传播、力传播、硬链接、绳子、电路、接触关系
Body 表达行为、传力、push、位移面对的作用单位
```

因此行为层不默认递归组合体树。行为层先决定意图，再通过 Body / Graph / Tree resolver 选择作用单位、传播路径和边界策略。

示例：

```text
Delete(Arm)
-> 只沿组合体 Structure boundary 删除 Arm subtree
-> 不沿 HardConnection 删除临时武器

Push(Hand)
-> 沿 MotionPropagation / HardConnection / Contact 传播力
-> 可以带上临时武器

Signal(BatteryBody)
-> 沿 Circuit graph 传播
-> 可以成环，结果作用到相关 Body
```

## 组合体树

组合体 ownership 是严格树。

规则：

```text
一个 Entity 同一时刻最多只有一个组合体 parent
组合体节点可以拥有 children
组合体节点也可以作为另一个组合体节点的 child
组合体树必须无环
组合体父节点尽量不持有 GridPosition
地图上可见、可交互、可占格的真实实体通常是叶节点
叶节点不等于 tile，tile 只是具体实体的一种能力
```

推荐组件：

```csharp
public struct TreeTag : IComponentData
{
}

public struct TreeFirstChild : IComponentData
{
    public Entity Value;
}

public struct TreeChild : IComponentData
{
    public Entity Parent;
    public Entity NextSibling;
}
```

含义：

```text
TreeTag 表示这个 Entity 参与组合体语义
TreeFirstChild 表示这个 Entity 当前有 child 链
TreeChild 表示这个 Entity 是某个组合体 parent 的 child
```

## 具体实体与能力

叶节点是具体实体，不是固定类型。

具体实体可以是：

```text
蛇头
蛇身
车轮
车身
机关按钮
Boss 手臂
Boss 核心
AI 脑
炮塔
箱子
```

具体实体通过组件获得能力：

```text
GridPosition
GridOccupierTag
Ropeable
PushableTag
PathfindingAgent
Health
Wheel
DamageReceiver
Interactable
Faction
```

`GridPosition` 不代表节点类型，只代表该实体有格子位置事实。

`GridOccupierTag` 表示该实体参与格子占用系统。

推荐替换当前 `TileTag`：

```csharp
public struct GridOccupierTag : IComponentData
{
}
```

## 连接关系

连接关系独立于组合体父子关系。

```text
Tree = 组织归属
Relation graph = 行为传播和连接传播
HardConnection graph = 硬链接约束，可参与运动传播
RopeConnection graph = 绳子约束，可参与拉扯传播
WheelMount / Hinge / Socket = 其他业务约束
```

HardConnection 不改变 parent。

RopeConnection 不改变 parent。

临时用绳子把车绑到石头，不代表石头属于车。

推荐最小组件：

```csharp
public struct HardConnection : IComponentData
{
    public Entity A;
    public Entity B;
}

public struct RopeConnection : IComponentData
{
    public Entity A;
    public Entity B;
    public int Length;
}
```

Body 是行为和传递系统面对的作用单位。HardConnection / HardEdgeTag 可以把多个具体实体合并成一个 HardBody；单个可 pushable 实体也应拥有 SingleEntityBody。

```text
HardConnection 是权威输入
GraphEdge / HardConnection / RopeConnection / CircuitConnection 是权威输入
Body 是由结构和关系事实维护出来的作用单位
结构变化时标脏
识别或重建系统刷新 Tree / Graph / Body
行为运行时通过 resolver 读取 Body
```

## 行为边界

行为可以作用于任意 node。

行为层决定入口、传播视图、边过滤规则和边界策略：

```text
Target entity / tree node / body / edge
ResolveToBody
SubtreeBoundary
RelationGraph propagation
Contact propagation
TreeBoundary + GraphPropagation
```

行为不直接写事实。

推荐管线：

```text
BehaviorProposal
Arbitration
Intent
Resolve
Plan
Commit
ResultEvent
```

含义：

```text
Behavior 只产出 proposal
Arbitration 决定哪些 proposal 被接受
Resolve 按意图解析 Body、遍历 tree / graph / contact，并生成候选 claim
Plan 记录将要写入的事实
Commit 是唯一事实写入层
ResultEvent 给表现、日志、调试消费
```

## 行为冲突与去重

父节点行为和子节点行为不应该简单互斥。

同一 tick 可以存在：

```text
CarRoot Move
Wheel Spin
Cannon Fire
Wheel Move
```

是否冲突不能只由 claim 决定。Claim 只处理显式独占执行资源；movement 业务族会先按 Body / Relation / Grid 求解或聚合同类来源，最终写事实冲突再交给 Plan Arbitration。

示例：

```text
CarRoot Move
  Movement contribution: Body(CarRoot), Direction(+X)

Wheel Spin
  Claim Rotation(Wheel)

Cannon Fire
  Claim ActionSlot(Cannon)
  Claim WeaponSlot(Cannon)

Wheel Move
  Movement contribution: Body(WheelTile), Direction(+X)
```

规则：

```text
claim 不冲突的行为可以继续进入后果求解
claim 冲突的显式独占执行资源按优先级和稳定 key 仲裁
movement 来源不默认用 claim 互斥，后续由 Movement Contribution Reducer / Plan Arbitration 处理
结构层只提供边界，不负责行为去重
行为 Resolve 负责按意图解析 Body、遍历关系图、展开作用对象并去重
Commit 前必须再次防止同一事实被写两次
```

## 玩家搭建与结构识别

玩家不一定直接创建组合体父节点。

玩家通常在地图上放置真实实体：

```text
轮子
车身
绳子
蛇头
核心
机关件
```

然后由识别系统建立或重排组合体树。

需要的系统：

```text
StructureRecognitionSystem
TreeRebuildSystem
TreeCacheBuildSystem
```

识别系统根据业务组件和连接关系判断：

```text
哪些实体形成一个结构
哪些父节点需要创建
哪些旧父节点需要拆除
哪些 child 需要重新挂载
哪些缓存需要重建
```

## 删除与外部关系清理

删除 subtree 时必须清理外部关系。

流程：

```text
1. 展开待删除 subtree
2. 得到 deletedSet
3. 扫描所有外部关系
4. 如果关系一端在 deletedSet，另一端不在 deletedSet，则断开或销毁该关系
5. 生成结果事件
6. 删除 subtree
```

需要处理：

```text
HardConnection
RopeConnection
CircuitConnection
MotionPropagation edge
TargetReference
ControllerReference
SocketMount
AI target
Ownership reference
```

推荐事件：

```csharp
public struct TreeSubtreeRemovingEvent : IComponentData
{
    public Entity Root;
}

public struct ExternalLinkBrokenEvent : IComponentData
{
    public Entity Link;
    public Entity RemovedSide;
    public Entity SurvivedSide;
}
```

## 链表修改边界

组合体父子使用链表时，不能让业务系统随便写链表字段。

禁止散落写入：

```text
TreeFirstChild.Value
TreeChild.Parent
TreeChild.NextSibling
```

必须通过专门 request 或 API：

```text
TreeAttachRequest / TreeLinkRequest
TreeDetachRequest / TreeUnlinkRequest
TreeMoveSubtreeRequest / TreeReparentRequest
```

统一系统负责：

```text
插入 child
移除 child
移动 subtree
防环检查
断链修复
缓存标脏
外部关系清理
```

## 无环要求

组合体树必须无环。

需要防止：

```text
parent 指向自己
parent 指向自己的 descendant
NextSibling 链表回到已访问节点
同一个 child 被挂到多个 parent
```

错误示例：

```text
A child = B
B child = C
再把 A 挂到 C 下
结果 A -> B -> C -> A
```

这会导致递归解析、删除 subtree、行为展开和缓存构建死循环。

## DoD

满足以下条件才算完成这一阶段：

```text
组合体父子关系只表达组织归属
组合体 ownership 是严格树
组合体父节点不持有 GridPosition
GridOccupierTag 替代 TileTag 的节点类型含义
HardConnection / RopeConnection 不改变组合体父子
行为传播通过 Body、Relation Graph 或明确的 tree boundary 解析
行为可以作用于任意 node
行为层能以 entity / tree node / body / edge 为入口，并解析到 Body / Graph / Tree 边界
父子行为冲突通过 claim 仲裁
组合体链表修改只能走统一 request/system
删除 subtree 会清理外部关系
结构识别系统可以从地图真实实体建立组合体树
Unity TestFramework 覆盖核心规则
用户完成手动端到端验证
```

## 自动测试范围

使用 Unity TestFramework，优先 EditMode。

建议测试：

```text
Tree_AttachChild_CreatesParentAndSiblingLink
Tree_DetachChild_RemovesParentAndFixesSiblingLink
Tree_MoveSubtree_MovesChildWithDescendants
Tree_PreventsParentCycle
Tree_PreventsSiblingCycle
Tree_PreventsMultipleParents
Tree_ParentDoesNotRequireGridPosition
GridOccupier_IsAbilityNotNodeType
HardConnection_DoesNotChangeTreeParent
RopeConnection_DoesNotChangeTreeParent
Behavior_CanTargetAnyTreeNode
Behavior_ResolvesTreeNodeToBody
Behavior_GraphPropagationReachesAdjacentBody
Arbitration_AllowsNonConflictingParentChildActions
Arbitration_RejectsConflictingParentChildMotion
TreeDestroy_BreaksExternalRopeLink
TreeDestroy_BreaksExternalHardConnection
TreeCache_RebuildsWhenTreeChanges
```

## 手动端到端验证

手动验证不替代自动测试。

验证步骤：

```text
1. 在地图上放置车身、两个轮子、一个可连接部件
2. 通过连接或识别系统生成 Car 组合体父节点
3. 选中地图上的轮子实体
4. UI 或调试工具能反查到 Car 组合体
5. 对 Car 发出 Subtree Move 行为
6. 所有参与 GridOccupier 的真实实体移动
7. 对 Wheel 发出 Spin 行为
8. Spin 与 Car Move 不冲突时可以同 tick 成功
9. 对 Wheel 发出单独 Move 行为
10. Wheel Move 与 Car Move 冲突时按 claim 仲裁
11. 用 RopeConnection 把 Car 绑到外部石头
12. 删除 Car subtree
13. RopeConnection 被断开或销毁，并生成 ExternalLinkBrokenEvent
```

验证点：

```text
玩家选中的是地图真实实体，不是抽象父节点
组合体父节点不占格
连接关系不改变父子关系
父子行为不是无脑互斥
删除 subtree 不留下脏引用
```

## 暂不处理

当前文档不展开：

```text
完整寻路
完整 Boss AI
完整车轮物理
完整 rope 求解
网络同步
存档格式
Burst / Job 性能优化
表现层动画
OpenSpec 具体变更格式
```

这些应建立在组合体边界稳定之后。





父节点能不能有 GridPosition？
推荐：可以，但不要默认参与整体占格。
理由：你刚才说叶节点是具体东西，这意味着一个父节点也可能是具体东西同时拥有子结构，比如“车身本体同时挂载轮子”。所以不能禁止父节点有事实组件。行为 Resolve 时要按组件筛选，而不是按 leaf 筛选。

Move 作用到父节点时，是移动所有 descendants，还是只移动自己？
推荐：默认移动整个 subtree，但允许行为指定 Scope = SelfOnly / Subtree。
理由：大部分组合体行为是整体行为，但机关里可能只想移动某个父节点自身，不动挂载物，或者反过来只动子结构。

一个 child 离开 parent 时，是否自动带走自己的 subtree？
推荐：是。
理由：严格树下，child 本身如果有 children，它就是一整棵子树。拆装、复制、删除都应该以 subtree 为单位，除非显式 detach children。

HardConnection 是属于 tree tree，还是独立图？
推荐：独立图，但可以限制默认只连接同一 tree subtree 内的节点。
理由：HardConnection 是约束，不是 ownership。以后 rope 可以跨结构，hard 也可能用于临时焊接，不能混进父子。

HardConnection 是否需要 Body 父子？
推荐：不要手写 Body 父子。玩家造结构时只建连接边；Body lifecycle 从 HardConnection / HardEdgeTag 维护 Body。
理由：Body 是作用单位，不是 ownership。Tree 父子仍然只表达结构归属。

RopeConnection 是否改变 tree ownership？
推荐：不改变。
理由：绳子绑住车和石头，不代表石头属于车。

行为仲裁主体是谁？
推荐：行为 proposal 里显式写 Actor / Target。Target 可以是任意 tree node、具体 entity、Body 或 relation edge；push / force / move 等行为在 Resolve 阶段解析到 Body。
理由：不要强制所有行为都归最高 root，也不要用 Subject 作为额外层。蛇头、车、Boss 手臂或某个 Body 都可能是行为入口。

同一 tick 父和子都发行为怎么办？
推荐：用 claim 解决，不靠父子提前去重。
例如父 Move 影响子，子 Attack 不影响位置，可以并行；父 Move 和子 Move 都写同一 GridPosition，则冲突，高优先级胜。

组合体树里能不能有非占格控制节点？
推荐：可以。
比如 BossBrain、CarController、SnakeMind。这些 node 没有 GridPosition，但可以发 proposal 或持有状态。

组合体树里能不能有占格父节点？
推荐：可以，但 Resolve 必须明确：
SelfOnly 只影响自己；Subtree 影响自己加 descendants 中所有符合能力的节点。

保存/蓝图边界按什么定？
推荐：按某个 tree node 的 subtree 定。
比如保存一辆车，就保存 Car node 的 subtree，以及 subtree 内部 links。跨 subtree 的 rope/link 作为外部引用另存。

删除父节点时怎么处理跨外部连接？
推荐：删除 subtree 时，所有连接到 subtree 内 entity 的外部 link 要断开或生成 OrphanLinkEvent。
这个要进 DoD，不然后面会脏引用。

Tree环怎么处理？
推荐：构建/修改时禁止；测试必须覆盖。
Parent 不能指向自己，不能指向自己的 descendant。

NextSibling 链表断链怎么处理？
推荐：提供专门的修改 API/System，不允许散落系统随便写 NextSibling。
否则链表非常容易坏。

是否保留 TileTag？
推荐：保留，但含义改成“这个 entity 是格子占用者/可被格子系统处理”，不是 leaf 标记。
如果以后更明确，可以改名 GridOccupierTag。

1.感觉不要有,行为的时候递归解析,但是可以定义这个子树的一些东西
2.行为层决定
3.两者都允许,不同的业务逻辑不同
4.独立图
5.这个可能需要性能优化,应该是用会额外用链表缓存组合体的内容
6.把父子关系抽象出来,然后之后根据业务逻辑Component的关系赋予父子关系,有些不用有些要
7.任意node,然后会在行为层设置是否需要抛向树
8.这个可以讲一下
9可以,而且肯定可以,但是这个就感觉玩家无法自上而下的创造,可能需要一个识别结构系统,然后在玩家搭成那样的时候重排设置树
10.尽量不要的感觉,我不知道有什么用呢?感觉无法解决什么问题
11.我的设想里,你应该是没办法选中一个特定的compose节点的,在地图上的只有叶节点的实际实体,
12.展开说说,我的设想应该是如果一个subtree都被删除了,他应该有相应的回调来清理和外部的联系的
13.无环,关系图肯定无环,但是你说一下什么情况下会涉及你这个,可能是我没考虑到
14.肯定要
15.等等重新命名看看

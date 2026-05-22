# 行为 VM、仲裁与运动求解目标

## 目标

建立一套能支撑运行时玩家搭建、组合体行为变化、复杂移动、推挤、反弹、绳子、打断和未来网络预测回滚的行为执行架构。

这套架构不把行为树硬塞进 ECS，也不让行为层直接写事实。

核心方向：

```text
运行时玩家搭建结构
-> 结构识别
-> 运行时行为图构建
-> 编译成 Gameplay VM Program
-> VM 输出请求
-> ECS 仲裁
-> Body / Motion Resolve 求解复杂后果
-> Commit 写权威事实
```

## 核心结论

行为层最终是 VM 级别复杂度。

推荐边界：

```text
VM 负责想做什么
ECS 仲裁负责能不能尝试
Motion Resolve 负责会发生什么运动后果
Plan Arbitration 负责多个后果计划如何并存或互斥
Commit 负责世界真实发生
Trace 负责解释为什么发生或没发生
```

VM 不直接写 ECS 事实。

ECS 权威层集中写事实。

## 分层

### Runtime Builder / Compiler

这是运行时层，不是 Unity 编辑器 Authoring。

职责：

```text
读取玩家搭建出来的结构
读取结构识别结果
构建运行时行为图
编译成 VM Program
生成调试信息
```

允许使用普通 C# class 或 OOP。

禁止直接写权威事实。

### Gameplay VM

职责：

```text
执行 VM Program
读取只读事实快照或上下文
读取 tag / attribute / state / structure fact
输出 GameplayRequest
```

VM 不能直接写：

```text
GridPosition
GridPresence
GridBlocker
Health
TreeChild
HardConnection
RopeConnection
GameplayTag
GameplayEffect
```

### ECS Authority

职责：

```text
接收 GameplayRequest
执行行为仲裁
执行 ability 生命周期和打断
执行 Motion Resolve
执行 Plan Arbitration
执行 Commit
记录 ResultEvent / Trace
```

## VM 输出

VM 输出的是请求，不是事实。

示例：

```text
MoveRequest
PushRequest
CastAbilityRequest
InteractRequest
ApplyEffectRequest
AttachRequest
DetachRequest
```

请求必须是纯数据，未来可序列化。

推荐字段：

```text
Tick
RequestId
SourceStableId
Actor
Target
TargetBody
Kind
Scope
Priority
Params
```

当前 ECS 组件里的 `BehaviorProposal` 可以视为早期请求形态，后续可以重命名为 `GameplayRequest`。

## 行为仲裁

行为仲裁不计算完整运动后果。

它只决定：

```text
谁可以尝试行动
哪个 ability 可以启动
谁抢到 ActionSlot
谁能打断谁
哪些请求被拒绝
```

它不负责：

```text
push chain
rope 拉动
硬链接组求解
反弹
多格物体目标格验证
```

这些交给 Motion Resolve。

## Claim

Claim 是行为或计划要占用的资源锁。

父子关系本身不决定互斥。

Claim 要落到真正冲突的资源上：

```text
ActionSlot(Entity)
AbilitySlot(Entity)
MotionSlot(Entity)
RotationSlot(Entity)
GridCell(cell)
HealthWrite(Entity)
TagWrite(Entity, Tag)
StructureWrite(Entity)
AnimationChannel(Entity, Channel)
```

例子：

```text
Car Move
  Claim MotionSlot(Car)
  Claim GridCell(10,5)
  Claim GridCell(11,5)

Wheel Spin
  Claim RotationSlot(WheelFL)

Cannon Fire
  Claim ActionSlot(Cannon)
  Claim Ammo(Cannon)
```

这些可以并行。

但：

```text
Car Move
  Claim MotionSlot(WheelFL)

Wheel Move
  Claim MotionSlot(WheelFL)
```

会冲突。

第一阶段 claim 可以先做 Exclusive，后续再支持：

```text
Additive
Merge
MaxOnly
Queue
```

## Motion Resolve

Motion Resolve 是离散格子玩法物理层。它面向 Body，而不是分叉处理单个 entity 和组合刚体。

它负责：

```text
Move 撞到物体
Push 传递
多格物体整体移动
HardConnection 解析
RopeConnection 拉动
Reflective 反弹
Blocker 阻挡
自身旧格不算 blocker
```

行为层只表达意图：

```text
我想向右移动
我想推它
我想释放技能
```

Motion Resolve 决定后果：

```text
移动成功
被挡住
推动成功
推动链失败
被反弹
绳子拉动其他节点
Body 成员一起移动
```

### Push

Push 可以来自主动请求，也可以来自 Move 撞到东西。

统一进入 Motion Resolve。

示例：

```text
A Move Right
A 目标格是 B
B Pushable
=> 生成 PushAttempt
```

### Rebound

反弹是 Motion Resolve 的结果。

示例：

```text
A Move Right
右侧是 Reflective B
=> Resolve 生成 A Rebound Left
```

反弹也要继续验证目标格。

必须设置最大求解深度，防止两个反弹体之间无限弹。

## Plan Arbitration

同 tick 多个行为可能都获得尝试权，但最终运动计划冲突。

例子：

```text
A 推 B 往右
C 推 B 往左
B 自己想往上
```

第一层行为仲裁可能都接受。

Plan Arbitration 要决定：

```text
B 最终能否移动
B 往哪个方向移动
哪些计划失败
哪些事件生成
```

第一阶段规则建议：

```text
Priority 高者优先
Priority 相同看 Force
Force 相同看 StableEntityId
保证确定性
失败计划生成 Blocked / Rebound / Interrupted event
```

## Tag、Attribute、Effect、Event

不要把所有状态都塞进 tag。

参考 GAS 思路拆分：

```text
Tag：分类、条件、状态标签
Attribute：数值属性
Effect：持续效果或修改器
Event：一次性事件
State：明确生命周期状态
```

示例：

```text
Stunned = Tag
Rooted = Tag
Health = Attribute
PushWeight = Attribute
Charging = AbilityState 或 Tag
Burning = GameplayEffect
HitEvent = GameplayEvent
BossPhase = State 或 Attribute
```

行为条件可以读取：

```text
Tag
Attribute
State
Effect
Event
StructureFact
```

GameplayTag 推荐用 id 存储，不为每个 tag 写一个 ECS struct。

## Grid 事实

不要把格子位置、格子存在、阻挡混成一个概念。

推荐拆分：

```csharp
public struct GridPosition : IComponentData
{
    public int2 Value;
}

public struct GridPresenceTag : IComponentData
{
}

public struct GridBlockerTag : IComponentData
{
}

public struct GridLayer : IComponentData
{
    public int Value;
}
```

含义：

```text
GridPosition：在哪个 cell
GridPresenceTag：参与 cell 查询和排序
GridBlockerTag：阻挡其他实体进入
GridLayer：同 cell 内排序或层级
```

这样可以表达：

```text
地板在 cell 里，但不阻挡
草在 cell 里，但不阻挡
陷阱在 cell 里，但允许站上去
角色在 cell 里，并阻挡其他角色
```

## Body、组合体与多格物体

多格物体、单个 pushable 物体和组合刚体在 push / force / move 里都应先解析为 Body。

Body 是：

```text
世界里的可作用单位
单个 pushable entity 可以是 SingleEntityBody
HardRelationTag 连通的多个 entity 可以是 HardBody
Tree subtree 可以作为结构边界参与 Body 解析
```

移动时：

```text
Resolve target to Body
读取 BodyMember
筛选参与运动或格子阻挡的具体实体
生成 BodyMotion
验证所有目标格
全部可用才提交
任意外部 blocker 阻挡则整体失败
自身旧格不算 blocker
```

Tree 父子只表达组织关系。

Hard/Rope 是独立图。

Subject 不作为独立领域层存在；它不能替代 Body。

## 运行时结构识别

玩家通常只在地图上搭建真实实体。

识别系统负责：

```text
识别结构类型
创建或重排 Tree
建立或刷新 Connection
标记缓存 dirty
标记 VM Program dirty
触发 Runtime Builder / Compiler
```

流程：

```text
玩家放置 / 连接 / 拆除实体
-> StructureRecognitionSystem
-> TreeRebuildSystem
-> BehaviorProgramDirty
-> Runtime Compiler
-> 新 VM Program 下 tick 生效
```

## Trace

Trace 是调试和验证记录，不是玩法事实。

它解释：

```text
为什么某个行为触发
为什么某个行为失败
哪个 claim 冲突
哪个 ability 被打断
push chain 怎么传递
反弹为什么失败
客户端预测和服务器权威哪里分歧
```

示例：

```text
VM 选择 MoveRight
Proposal 仲裁成功
MotionResolve 撞到 Reflector
Rebound 尝试失败，因为左边有 Wall
最终 MotionPlan Blocked
```

第一阶段可以 debug-only。

## 网络同步与 AOI 预测回滚预留

目标预留：

```text
AOI chunk 内玩家全量预测回滚
AOI chunk 外只保留摘要、边界事件或可见状态
```

必须从现在坚持：

```text
所有权威变化按 tick 发生
请求是纯数据、可序列化
排序稳定，不依赖 ECS query 顺序
Entity 有 StableEntityId
Commit 层集中产出 fact delta
VM Program / 结构变化可 hash 或序列化
AOI chunk 内状态能完整快照和恢复
缓存可重建，不作为唯一真相
```

建议组件：

```csharp
public struct StableEntityId : IComponentData
{
    public ulong Value;
}
```

确定性排序：

```text
Priority desc
Tick asc
StableEntityId asc
RequestSequence asc
```

随机数：

```text
不要直接使用 UnityEngine.Random
使用 MatchSeed + Tick + StableEntityId 派生
```

预测回滚依赖：

```text
VM 不写事实
Commit 集中写事实
所有变化可记录为 tick delta
缓存可从权威事实重建
```

## DoD

满足以下条件才算这一阶段架构目标成立：

```text
VM 只输出请求
ECS Commit 是唯一事实写入层
行为仲裁只决定行动权和打断，不求解完整运动
Motion Resolve 处理 move / push / rebound / rope / Body
Plan Arbitration 能处理多个运动计划冲突
Claim 落到具体资源
Tag 不再是唯一状态系统
GridPosition / GridPresence / GridBlocker / GridLayer 拆分
单体和组合体通过 Body + BodyMember 统一表达
Trace 能解释行为失败原因
StableEntityId / Tick / 确定性排序预留网络回滚
```

## 自动测试范围

使用 Unity TestFramework。

建议测试：

```text
Vm_DoesNotWriteFacts
Vm_EmitsSerializableRequest
Arbitration_AcceptsHigherPriorityActionSlot
Arbitration_AllowsNonConflictingClaims
Arbitration_RejectsConflictingMotionSlot
Motion_MoveSucceeds_WhenTargetCellFree
Motion_MoveBlocks_WhenExternalBlockerExists
Motion_MultiCellMoveIgnoresOwnOldCells
Motion_PushChainMovesTailFirst
Motion_PushChainBlocksAtomically
Motion_ReboundCreatesReverseAttempt
Motion_ReboundBlocks_WhenReverseCellBlocked
PlanArbitration_ChoosesDeterministicWinner
GridPresence_DoesNotBlockWithoutGridBlocker
GridLayer_SortsSameCellEntities
Trace_RecordsRejectedClaim
Trace_RecordsMotionBlockReason
Network_RequestSort_IsDeterministic
Network_CommitDelta_CanRestoreSnapshot
```

## 手动端到端验证

```text
1. 玩家在地图上搭建一个多格结构
2. 识别系统生成组合体
3. VM 输出 MoveRequest
4. 行为仲裁接受请求
5. Motion Resolve 展开多格结构
6. 自身旧格不算 blocker
7. 外部 blocker 阻挡时整体不动
8. 放置 Reflective 实体
9. Move 撞到 Reflective 后生成反弹
10. 反弹目标格被挡时不移动
11. Trace 显示请求、仲裁、反弹、阻挡原因
12. 对同 tick 多个请求验证确定性排序
13. 回滚一个 tick 后重放，结果一致
```

## 暂不处理

当前文档只定边界，不实现：

```text
完整 VM 指令集
完整 ability 生命周期
完整 tag/attribute/effect 系统
完整网络协议
完整 AOI 系统
完整预测回滚实现
完整可视化调试器
完整 Burst / Job 优化
```

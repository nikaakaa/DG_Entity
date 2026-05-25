# 行为 VM、仲裁与后果求解目标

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
-> Body / 行为后果求解处理复杂后果
-> Commit 写权威事实
```

## 核心结论

行为层最终是 VM 级别复杂度。

推荐边界：

```text
VM 负责想做什么
ECS 仲裁负责能不能尝试
行为后果求解负责会发生什么运动后果
Plan Arbitration 负责多个后果计划如何并存或互斥
Commit 负责世界真实发生
Trace 负责解释为什么发生或没发生
```

当前 Behavior Service 的主阶段应收敛为：

```text
Runtime / Request
Resolver
Claim Arbitration
Consequence Resolve
Plan Arbitration
Commit
Result Lifecycle
```

`RequestDeclaration`、Resolver declaration / count reset、`ClaimMapping`、`TagPolicy` 是内部 stage 或 adapter，不是和这些主阶段并列的新层。它们不能绕过 Plan / Commit 写事实，也不能成为新的 request / result 路径。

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
执行行为后果求解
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

这些交给行为后果求解。

## Claim

Claim 是行为或计划要占用的资源锁。

父子关系本身不决定互斥。

当前已落地的是 Claim Candidate 和 Claim Arbitration v0。它们共同属于 Claim Arbitration 主阶段：Claim Candidate / ClaimMapping 是内部 candidate build stage，Claim Arbitration v0 才做 exclusive 资源互斥裁决。Tag gate / interrupt policy 属于 Runtime / Request 的 request gate / execution policy，不属于 Claim，也不写权威 tag 事实。

Claim Candidate 的职责是把 resolver 输出转换成资源锁候选：

```text
BehaviorResolvedBody
-> ActionSlot(body)
-> MotionSlot(body)

BehaviorResolvedMember
-> CurrentGridCell(member 当前 GridPosition)
-> RotationSlot(member)

BehaviorResolvedEdge
-> TagWrite(edge)
```

Claim 只处理“能否尝试”的执行资源锁。目标格占用、写 `GridPosition`、MoveTarget 或后续 push / rope / relation effect 的已求解后果冲突，必须由 Consequence Resolve 写 `BehaviorPlanConflictKey`，再交给 Plan Arbitration。Claim candidate 不能被当成 plan conflict key 的替代品。

Claim candidate build 运行在 `BehaviorClaimCandidateBuildSystemGroup`，只写在同一个 `BehaviorRequest` entity 上，不选择 winner，不拒绝冲突败者，不做 motion resolve，不创建 `BehaviorResult`。当前 v0 mapper 保留 Body / Member / Edge 到 `BehaviorClaimResourceKind` 的映射；新增 mapper 可以先输出 `BehaviorClaimCandidate`，中心 mapper 只在最终没有任何 candidate 时标记 `BehaviorRequestTerminal(ClaimFailed)`，由 request-result lifecycle 统一产生结果。

Claim Arbitration v0 消费同 tick 已生成的 `BehaviorClaimCandidate`，按具体资源 key 做 exclusive winner 选择。winner 在原 request entity 上获得 `BehaviorAcceptedClaimIntent`；loser 只标记 `BehaviorRequestTerminal(ArbitrationFailed)` 并记录非权威 resource key detail，最终 `BehaviorResult` 仍由 request-result lifecycle 统一产生。仲裁本身不写 GridPosition、TreeChild、GraphEdge、BodyMember 等权威事实，也不创建 transient event。

`BehaviorAcceptedClaimIntent` 不是事实，也不是最终成功。它只表示该 request 在当前资源锁裁决中可以进入后续行为后果求解 / 具体规则系统。后续规则仍可能因为 blocker、距离、免疫、消耗、目标失效或策略 gate 失败而 terminal。

Claim 资源锁长期必须可配置。Resolver output 只说明“解析到了哪些候选对象”；`RequestTypeId` 或行为配置决定本 request 需要锁哪些资源、锁当前格还是目标格、是否锁 tag / attribute / structure write、是否允许 additive / merge / queue。当前 `BehaviorClaimResourceKind` 是 v0 的最小枚举，不是最终扩展模型。

Claim 要落到真正冲突的资源上：

```text
ActionSlot(Entity)
AbilitySlot(Entity)
MotionSlot(Entity)
RotationSlot(Entity)
CurrentGridCell(cell)
TargetGridCell(cell)
AffectedGridCell(cell)
HealthWrite(Entity)
TagWrite(Entity, Tag)
StructureWrite(Entity)
AnimationChannel(Entity, Channel)
```

例子：

```text
Car Move
  Claim MotionSlot(Car)
  Claim TargetGridCell(10,5)
  Claim TargetGridCell(11,5)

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

第一阶段 claim 已先做 Exclusive。一个 request 只要任意资源 claim 输掉，就整体进入 `ArbitrationFailed`，避免部分 accepted intent 继续下游。后续再支持：

```text
Additive
Merge
MaxOnly
Queue
```

`ArbitrationFailed` 后续应记录更细的非权威调试信息，例如失败的 resource key、winner request id、双方 priority 和 tie-break 来源。该信息属于 Trace / Result detail，不是权威事实。

## Behavior Consequence Resolve

Behavior Consequence Resolve 是 Service / Behavior 内部的离散格子玩法后果求解阶段。它面向 Body，而不是分叉处理单个 entity 和组合刚体。

它不是独立 Motion 层，不新增并行管线，也不写权威事实。所有权威事实仍由 Commit 或具体规则系统写入。

当前 v0 已落地通用 `BehaviorConsequencePlan` / `BehaviorGridDisplacementEffect` / `BehaviorPlanConflictKey` envelope，并用 rigid body grid displacement rule 验证该层。v0 只处理已经获得 `BehaviorAcceptedClaimIntent` 的 request，只读取 `BehaviorResolvedBody` / `BehaviorResolvedMember`、`GridPosition` 和 `GridSpatialIndex` blocker 快照；自身旧格不算 blocker，外部 blocker 只让 request 进入 `BehaviorRequestTerminal(Blocked, ConsequenceBlocked)`。每个 grid displacement effect 会声明 `WriteGridPosition`、`OccupyGridCell` 和 `MoveTarget` conflict key。v0 不实现 push、rebound、rope 或 rotate。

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

行为后果求解决定后果：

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

统一进入行为后果求解。

示例：

```text
A Move Right
A 目标格是 B
B Pushable
=> 生成 PushAttempt
```

Move / Push 第一版业务目标选择分 tick request 连锁：Move 或 Push 命中可推动 blocker 时，不在当前 request 内递归求解整条链，而是创建带 ready tick 的标准 PushRequest。后续 PushRequest 必须通过 request gate 后重新经过 Resolver、Claim Arbitration、Consequence Resolve、Plan Arbitration、Commit 和 Result Lifecycle，并按后续 tick 的当前权威事实重新判定。

当前 v1 已落地为 `docs/Path/Service/Behavior/move-push-business-path.md`：Move / Push consequence resolve 只在当前 request 内生成当前 step 的 plan / terminal，或创建后续标准 PushRequest；下游位移不进入当前 request plan。

因此，Plan 仍然只是单个 request 在当前 tick 的后果聚合点：

```text
当前 request 能移动
-> 当前 plan 写本 request 的 GridDisplacement plan item 和 conflict key

当前 request 需要传播 push
-> 当前 request 创建带 ready tick 的标准 PushRequest
-> 不把 downstream push 的位移写进当前 plan
```

同 tick 原子推整条链属于 `AtomicPushChain` 后续能力，不进入分 tick push v1。

### Rebound

反弹是行为后果求解的结果。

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
Priority 相同看 StableSortKey
StableSortKey 相同看 RequestId
保证确定性
失败计划写 BehaviorRequestTerminal(Rejected, PlanRejected)
```

当前 Plan Arbitration v0 只处理 GridDisplacement 的 exclusive 冲突：同一 request 多 plan、同一 `WriteGridPosition` key、同一 `OccupyGridCell` key、同一 `MoveTarget` key。它只读取 conflict key、priority、stable sort、request id 和 plan id，不看行为类型，也不从 effect 或 ECS query 顺序临时猜 winner。它只把 plan 标记为 Accepted / Rejected，不写 GridPosition，不创建 BehaviorResult，也不创建 transient event。

## Commit

Commit 是行为链路中把已批准、已求解计划提交为权威事实的边界。它不负责“想做什么”、不负责资源锁仲裁，也不负责 move / push / rebound / rope / blocker 求解。

Commit v0 的边界是：

```text
输入：Plan Arbitration 接受的 BehaviorConsequencePlan + BehaviorGridDisplacementEffect
第一版事实写入：GridPosition
成功回链：BehaviorRequestTerminal(Succeeded) -> request-result lifecycle -> BehaviorResult(Succeeded)
失败回链：BehaviorRequestTerminal(Failed, CommitFailed) -> request-result lifecycle -> BehaviorResult(Failed)
tick 授权：TickPipelineEvent.Flags 包含 Commit
```

Commit 不能把 `BehaviorAcceptedClaimIntent` 直接当作可写事实。accepted intent 只表示 request 通过资源锁仲裁，可以进入后续规则求解；没有显式计划时，Commit 不推导目标格、不执行移动、不做 blocker 判断。

当前 Commit v0 已迁移为 `BehaviorConsequencePlan` / `BehaviorGridDisplacementEffect` / `BehaviorCommitApplied` / `BehaviorGridPositionCommitSystem`。系统只消费 accepted GridDisplacement plan，并在写入前重新校验每个 effect target 可用、仍在 FromCell 且 request 仍有 accepted intent；任一 effect 失败时不写任何 partial GridPosition。

Commit v0 不承担：

```text
Rigid Move Consequence Resolve
push / rebound / rope
Plan Arbitration winner 选择
Trace 事件化
GA result branch
runtime 恢复
BehaviorResult 直接创建
Tree / Graph / Body / Destroy / GameplayTag 权威事实写入
```

后续扩展 tag、attribute、effect、structure change、destroy、trace delta 或 rollback delta 时，仍需要独立 OpenSpec 明确事实边界、测试和手动验证。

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

当前 Behavior Tag Policy 只定义行为策略词表：

```text
GrantedTags：行为策略上声明会授予的 tag，但当前层不写权威 tag。
BlockedByTags：命中 observed tag 时阻止 request 继续推进，并通过 request-result lifecycle 回链。
InterruptByTags：命中 observed tag 时生成 BehaviorControlRequest(Interrupt)，复用 runtime control 入口。
RemovedTags：行为结束边界要移除的策略记录，但当前层不直接移除权威 tag。
```

`BehaviorTagPolicyObservedTag` 是第一版测试视图，不是完整 GameplayTag 存储。后续完整 tag / effect 系统接入时，行为层应读取权威 tag fact 或快照窗口，而不是让 policy 层成为权威事实来源。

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
HardEdgeTag 连通的多个 entity 可以是 HardBody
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
ConsequenceResolve 撞到 Reflector
Rebound 尝试失败，因为左边有 Wall
最终 ConsequencePlan Blocked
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
RequestId(RuntimeId, LocalSequence) asc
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
行为后果求解处理 move / push / rebound / rope / Body，且不作为独立 Motion 层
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
BehaviorTagPolicy_BlockedRequestUsesRequestResultLifecycle
BehaviorTagPolicy_InterruptTagDrivesControlRequest
BehaviorTagPolicy_DoesNotWriteWorldFactsDirectly
Consequence_MoveSucceeds_WhenTargetCellFree
Consequence_MoveBlocks_WhenExternalBlockerExists
Consequence_MultiCellMoveIgnoresOwnOldCells
Consequence_PushChainMovesTailFirst
Consequence_PushChainBlocksAtomically
Consequence_ReboundCreatesReverseAttempt
Consequence_ReboundBlocks_WhenReverseCellBlocked
PlanArbitration_ChoosesDeterministicWinner
GridPresence_DoesNotBlockWithoutGridBlocker
GridLayer_SortsSameCellEntities
Trace_RecordsRejectedClaim
Trace_RecordsConsequenceBlockReason
Network_RequestSort_IsDeterministic
Network_CommitDelta_CanRestoreSnapshot
```

## 手动端到端验证

```text
1. 玩家在地图上搭建一个多格结构
2. 识别系统生成组合体
3. VM 输出 MoveRequest
4. 行为仲裁接受请求
5. 行为后果求解展开多格结构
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

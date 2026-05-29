# 分层架构与实施路线

## 目标

这份文档只回答一个问题：

```text
从底层开始，应该按什么顺序一步步做？
```

原则：

```text
先做权威事实
再做结构关系
再做请求和仲裁
再做行为后果求解与提交计划
再做 VM
再做网络预留
```

不要一开始写完整行为 VM。

每一层都要有自己的 DoD 和 Unity TestFramework 测试。

## 总体层级

```text
Layer 0: Stable Id / Tick / 基础确定性
Layer 1: Grid Fact
Layer 2: Structure Boundary Tree
Layer 3: Relation Graph
Layer 4: Query / Cache / Recognition
Layer 5: Gameplay Request
Layer 6: Claim Arbitration
Layer 7: Behavior Consequence Resolve
Layer 8: Plan Arbitration
Layer 9: Commit / Result Event / Trace
Layer 10: Ability / Tag / Attribute / Effect
Layer 11: Runtime Builder / Compiler
Layer 12: Gameplay VM
Layer 13: AOI / Prediction / Rollback
```

## Layer 0: Stable Id / Tick / 基础确定性

### 目标

建立所有后续系统的确定性基础。

Tick 的详细目标见：

```text
docs/Goal/Infrastructure/Tick/simulation-tick-goal.md
```

### 数据

```csharp
public struct StableEntityId : IComponentData
{
    public ulong Value;
}

public struct SimulationTick : IComponentData
{
    public uint Value;
}
```

### 规则

```text
不要用 Entity 做长期业务 id
同 tick 内排序必须稳定
排序不能依赖 ECS query 顺序
```

### DoD

```text
每个玩法实体有 StableEntityId
同一批输入在同一 tick 下排序结果稳定
```

### 测试

```text
StableId_IsUniqueInTestWorld
DeterministicSort_UsesPriorityThenStableId
```

## Layer 1: Grid Fact

### 目标

先把“在格子里”“能被空间查询”“阻挡”“普通密集地形”和“空间索引”拆清楚。

Grid 的模块目标见：

```text
docs/Goal/Domain/Grid/grid-spatial-index-goal.md
```

### 数据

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

目标语义推荐把 `GridPresenceTag` 命名为 `GridQueryableTag`，表示参与空间查询，而不是占用。当前代码已有 `GridPresenceTag`，改名需要单独 OpenSpec。

普通密集地形后续使用：

```text
GridChunk entity
GridTerrainCell buffer
```

空间查找后续使用派生索引：

```text
GridSpatialIndex
cell / chunk -> queryable entities
```

### 规则

```text
GridPosition 只表示坐标
GridPresenceTag / GridQueryableTag 表示参与 cell 查询
GridBlockerTag 表示实体阻挡移动
GridLayer 表示同 cell 内排序
GridSpatialIndex 从 Grid facts 批量构建，是 tick 只读快照，不是权威事实
GridSpatialIndex 查询不能按 cell 扫描全图
cell 默认不是 entity，只是 int2 坐标
chunk 可以是 entity，用于 terrain / AOI / dirty / snapshot
特殊地块、传送带、陷阱、空岛块可以是普通 queryable entity
普通密集地形来自 chunk terrain，不和动态 entity 占用事实混成一套来源
```

### DoD

```text
同一个 cell 可以有多个 GridPresence
没有 GridBlockerTag 的实体不阻挡移动
GridLayer 可以稳定排序同 cell 实体
可以通过坐标快速查询 entity，目标复杂度 O(1 + k)
PendingDestroy / 不可用 entity 不进入空间索引
负坐标 chunk 计算使用 floor-div 语义
行为后果求解期间索引只读，Commit 才写 GridPosition
```

### 测试

```text
GridPresence_AllowsMultipleEntitiesInSameCell
GridBlocker_BlocksMovement
GridPresenceWithoutBlocker_DoesNotBlockMovement
GridLayer_SortsEntitiesInSameCell
GridSpatialIndex_GetEntitiesAtCellReturnsOnlyMatchingCell
GridSpatialIndex_DoesNotIncludePendingDestroyEntity
GridSpatialIndex_BlockerRequiresPresenceEntity
GridSpatialIndex_NegativeCellUsesFloorDivChunk
GridSpatialIndex_DoesNotWriteGridPosition
```

## Layer 2: Structure Boundary Tree

### 目标

建立组合体专用的强归属边界树。

### 数据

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

### 规则

```text
Tree 是组织归属和删除 / 保存边界，不是行为传播图
一个 child 同时只能有一个 parent
禁止环
父节点不持有 GridPosition
叶节点是具体实体，不等于 tile
临时硬链接、绳子、电路、接触传播不写入 Tree 父子链
```

### DoD

```text
可以 attach / detach child
可以移动 subtree
可以展开 subtree
能防止 parent cycle 和 sibling cycle
所有修改走 request/system
```

### 测试

```text
Tree_AttachChild_CreatesParentAndSiblingLink
Tree_DetachChild_RemovesParentAndFixesSiblingLink
Tree_MoveSubtree_MovesDescendants
Tree_PreventsParentCycle
Tree_PreventsSiblingCycle
Tree_PreventsMultipleParents
```

## Layer 3: Relation Graph

### 目标

把行为传播、力传播、连接传播从 Tree 中独立出来。

### 数据

```csharp
public struct GraphEdge : IComponentData
{
    public Entity A;
    public Entity B;
}

public struct HardEdgeTag : IComponentData
{
}
```

第一阶段可保留现有 `HardConnection` / `RopeConnection`，但语义上它们属于挂在 relation edge 上的具体业务 tag 或 data component。

### 规则

```text
GraphEdge 是行为传播和连接传播的权威输入
业务语义由挂在 relation edge 实体上的 tag / data component 表达
HardEdgeTag / RopeEdgeTag / CircuitEdgeTag 不改变 Tree parent
树提供强归属边界
图提供传播关系
Group 只是图遍历或树展开后的缓存结果
```

### DoD

```text
可以创建 / 删除 relation edge
可以按 endpoint 建 incident index
可以沿指定传播 tag 做图遍历
图遍历能防环
删除 subtree 时能发现并清理跨边界外部 relation
```

### 测试

```text
GraphEdge_CanRepresentUndirectedConnection
GraphEdge_CanCarryMultipleBusinessTags
IncidentIndex_AddsEdgeToBothEndpoints
GraphTraversal_FollowsMotionPropagationEdges
GraphTraversal_StopsOnVisitedCycle
DeleteBoundaryEdgeTag_DoesNotFollowHardEdgeTag
```

## Layer 4: Query / Cache / Recognition

### 目标

把递归和图解析变成可复用查询。

### 数据

```text
FlattenedSubtreeCache
Body
BodyMember
HardBody
CircuitBody
GridOccupancyView
Dirty tags
```

Body 是有生命周期的作用单位；普通缓存仍然不是权威事实。

### 规则

```text
权威事实 = Structure boundary tree + Relation graph + Grid facts
Body 由权威事实维护，push / force / move 面向 Body
普通缓存可以丢弃重建
结构变化后标 dirty
```

### DoD

```text
能展开 subtree
能筛选 GridPresence / GridBlocker
能从 Relation graph 维护 Body
单个可作用实体和组合刚体都能解析为 Body
结构变化后缓存重建
```

### 测试

```text
SubtreeCache_RebuildsWhenTreeChanges
SubtreeQuery_ReturnsAllDescendants
BodyLifecycle_CreatesSingleEntityBody
BodyLifecycle_HardRelationMergesBodies
BodyLifecycle_RemovingHardRelationSplitsBodies
GridOccupancyView_IgnoresNonBlockersForMovement
```

## Layer 5: Gameplay Request

### 目标

所有上层行为只输出请求。

### 数据

```text
GameplayRequest
RequestKind
RequestScope
RequestPriority
```

当前 `BehaviorProposal` 可以先承担这个角色。

### 规则

```text
请求是纯数据
请求可序列化
请求不写事实
请求带 tick / source / subject / target / priority
```

### DoD

```text
输入系统能生成 MoveRequest
测试系统能生成 PushRequest
请求处理后会被消费
```

### 测试

```text
Request_IsPureData
Request_CanBeSortedDeterministically
Request_IsConsumedOnce
```

## Layer 6: Claim Arbitration

### 目标

先解决“谁可以占用显式独占执行资源”。

### 数据

```text
Claim
ClaimKind
AcceptedIntent
RejectedRequest
```

### 规则

```text
父子关系本身不互斥
claim 冲突才互斥
claim 不做运动合法性、movement 合成、目标格冲突或 attribute modifier 聚合
priority 高者优先
priority 相同用 StableEntityId
```

### DoD

```text
不冲突请求可并行
冲突请求稳定选出赢家
RejectedRequest 有原因
```

### 测试

```text
Arbitration_AllowsNonConflictingClaims
Arbitration_RejectsConflictingActionSlot
Arbitration_RejectsConflictingWeaponSlot
Arbitration_UsesStableTieBreak
```

## Layer 7: Behavior Consequence Resolve

### 目标

建立行为后果求解阶段。

这个阶段属于 Service / Behavior 内部的规则求解阶段，不是独立 Motion 层，也不是新的事实写入入口。

### 范围

```text
Move
Push
Movement 业务族内的 typed reducer
Multi-cell movement
Hard group movement
Rebound
Rope pull
Blocker check
```

### 规则

```text
Claim 只决定显式独占执行资源
行为后果求解决定移动、push、反弹、绳子和 Body 相关后果
同 tick 多来源运动融合由 Movement Contribution Reducer 处理，不新增泛化 Channel
行为后果求解只产出待提交计划，不写权威事实
自身旧格不算 blocker
外部 GridBlocker 才阻挡
多格移动必须原子提交
反弹需要最大求解深度
```

### DoD

```text
单格移动可用
多格移动可用
push chain 可用
反弹可用
blocked 有原因
```

### 测试

```text
Consequence_MoveSucceeds_WhenTargetFree
Consequence_MoveBlocks_WhenTargetHasExternalBlocker
Consequence_MultiCellMove_PlansAllWhenFree
Consequence_MultiCellMove_PlansNoneWhenBlocked
Consequence_MultiCellMove_IgnoresOwnOldCells
Consequence_PushChain_MovesTailFirst
Consequence_PushChain_BlocksAtomically
Consequence_Rebound_CreatesReverseAttempt
Consequence_Rebound_BlocksWhenReverseCellBlocked
```

## Layer 8: Plan Arbitration

### 目标

多个已求解并聚合后的最终计划之间再做冲突处理。

### 规则

```text
同一 target 同 tick 不能有两个互斥最终写入计划
同一 blocking cell 不能被两个外部 blocker 同时占用
Priority 高者优先
Priority 相同看 StableSortKey
StableSortKey 相同看 RequestId
```

### DoD

```text
多个 ConsequencePlan 可以并存
冲突 ConsequencePlan 能稳定选赢家
失败计划生成事件
```

### 测试

```text
PlanArbitration_AllowsIndependentPlans
PlanArbitration_RejectsConflictingNodeMove
PlanArbitration_UsesForceThenStableId
```

## Layer 9: Commit / Result Event / Trace

### 目标

只有 Commit 写事实。第一版 Commit v0 已落地：只提交显式 GridPosition plan，不把 accepted intent 直接当作事实。

### 规则

```text
Commit v0 只写 GridPosition
Commit 只消费已接受、已求解、未提交的显式 plan
Commit 成功或失败只写 BehaviorRequestTerminal，最终 BehaviorResult 由 request-result lifecycle 统一创建
Commit 不执行后果求解、不做 Plan Arbitration、不直接恢复 runtime、不决定 GA result branch
ResultEvent / Trace / tick delta 留给后续切片，不混入 v0
```

当前实现已迁移到 `BehaviorConsequencePlan` / `BehaviorGridDisplacementEffect` / `BehaviorCommitApplied` / `BehaviorGridPositionCommitSystem`。Commit 不再要求 `BehaviorAcceptedClaimIntent`，只要求 plan 已由 Plan Arbitration accepted，并在写入前重新校验 target 可用性和 FromCell。

### DoD

```text
Commit 是唯一事实写入口
Commit v0 不按 ECS query 顺序选择多个 plan
Commit v0 不写 Tree / Graph / Body / Destroy / GameplayTag 事实
Commit v0 的成功和失败都能通过 request-result lifecycle 回链
后续 ResultEvent / Trace 能说明发生了什么以及为什么失败
后续 tick delta 可以记录和回放
```

### 测试

```text
BehaviorCommit_WritesSingleTargetGridPosition
BehaviorCommit_SuccessUsesRequestResultLifecycle
BehaviorCommit_WaitsWithoutCommitFlag
BehaviorCommit_RejectsMissingAcceptedIntent
BehaviorCommit_RejectsFromCellMismatch
BehaviorCommit_RejectsMultiplePlansForSameTarget
BehaviorCommit_DoesNotCreateBehaviorResultDirectly
BehaviorCommit_DoesNotWriteTreeGraphBodyDestroyOrGameplayTagFacts
Trace_RecordsRejectedClaim
Trace_RecordsConsequenceBlockReason
CommitDelta_CanRestorePreviousSnapshot
```

## Layer 10: Ability / Tag / Attribute / Effect

### 目标

建立小 GAS 的基础，但按可落地的玩法服务层分阶段推进。第一阶段先补 Gameplay Effect v0，让持续状态、granted tag 和简单 modifier 能作为 `Service/Gameplay` 下的权威玩法状态存在；Ability、Attribute、Damage、Cost、Cooldown 和 periodic executor 后续再分层接入。

### 范围

```text
GameplayEffectSpec static provider
GameplayEffectApplyRequest
ActiveGameplayEffect
GameplayEffectRemoveRequest
SimulationTick duration
GameplayTag id
OwnedGameplayTag derived view
int modifier
GameplayModifierAggregate derived view
```

### 规则

```text
ActiveGameplayEffect 是 Service/Gameplay 权威玩法状态
Apply / Remove 必须走 request + ActiveGameplay tick
Tag 用 id 表达，v0 只做精确匹配，层级查询后续再做
Modifier v0 只做 deterministic int Add / Override
Owned tag / modifier aggregate 是派生视图，不是来源事实
GE v0 不自动创建 BehaviorRequest
GE v0 不直接写 Grid / Tree / Graph / Body / Presentation 事实
Behavior / Relation / MovePush 读取 GE 派生视图，不按具体 GE spec 写业务规则
```

### DoD

```text
apply request 在 ActiveGameplay tick 创建 active effect
缺少 ActiveGameplay 时 apply request 等待
finite duration 到 tick 后过期
DurationTicks = 0 不自动过期
remove request 能移除 active effect
effect active 时 grant tag，过期后 tag contribution 消失
多个 effect grant 同 tag 时使用 count 聚合
Add modifier 求和
Override modifier 用 priority + stable tie-break 选择
GE lifecycle 不写 Grid / Tree / Graph / Body / BehaviorRequest
```

### 测试

```text
GameplayEffectApply_WaitsWithoutActiveGameplay
GameplayEffectApply_CreatesActiveEffect
GameplayEffectDuration_ExpiresAtSimulationTick
GameplayEffectDuration_ZeroIsInfinite
GameplayEffectRemove_RemovesActiveEffect
GameplayEffectTagView_CountsSharedGrantedTags
GameplayEffectModifierView_SumsAddModifiers
GameplayEffectModifierView_SelectsOverrideDeterministically
GameplayEffectLifecycle_DoesNotWriteGridTreeGraphBodyOrBehaviorRequest
```

## Layer 11: Runtime Builder / Compiler

### 目标

运行时把玩家结构变成 VM Program。

### 规则

```text
这不是编辑器 Authoring
可以用 OOP class 辅助构建和调试
Builder / Compiler 不写权威事实
结构变化标记 program dirty
```

### DoD

```text
结构变化能触发 program rebuild
同一结构编译结果稳定
编译结果可 hash
```

### 测试

```text
RuntimeBuilder_BuildsProgramFromRecognizedStructure
RuntimeCompiler_ProducesDeterministicProgram
RuntimeCompiler_ChangesHashWhenStructureChanges
```

## Layer 12: Gameplay VM

### 目标

VM tick 输出 GameplayRequest。
对于 GA-like 行为程序，VM 还负责根据世界返回的 `BehaviorResult` 做最小控制流跳转。

### 规则

```text
VM 不写事实
VM 程序是纯数据
VM 输出请求可序列化
VM 读 snapshot / context
Result branch 是 Program Runtime 的 step / transition，不属于 Consequence Resolve
运行时分支主键使用 ResultClassId / ReasonMatchMode / ReasonId，不依赖字符串匹配，也不让 ReasonId=0 隐式承担 wildcard
LastResult 是 BehaviorRuntimeEntity 上的 runtime-local latest request answer register，不是世界事实或多历史 result slot
```

### DoD

```text
最小指令集能跑
能按 runtime-local LastResult / ResultTransition 跳转 StepIndex
能检查 tag / attribute / state
能输出 MoveRequest / AbilityRequest
能记录 trace
```

### 测试

```text
Vm_CheckTag_BranchesCorrectly
Vm_BranchOnLastResult_UsesResultClassIdAndReasonId
Vm_EmitsMoveRequest
Vm_EmitsAbilityRequest
Vm_DoesNotWriteFacts
Vm_TraceRecordsExecutedInstructions
```

## Layer 13: AOI / Prediction / Rollback

### 目标

为未来网络预留。

### 规则

```text
AOI chunk 内可以完整 snapshot
chunk 内可以预测
收到权威 tick 后可以回滚重放
chunk 外只保留摘要和边界事件
缓存可重建
```

### DoD

```text
可以保存 chunk snapshot
可以应用 tick delta
可以回滚一个 tick
可以重放请求得到一致结果
```

### 测试

```text
Rollback_RestoresChunkSnapshot
Rollback_ReplaysRequestsDeterministically
Rollback_RebuildsCachesAfterRestore
```

## 推荐实施顺序

第一阶段只做到 Layer 7 的最小闭环：

```text
StableEntityId
Grid facts
Structure boundary tree
Relation graph 最小版
MoveRequest
Claim arbitration 最小版
行为后果求解：单格 + 多格移动
Commit
Trace 最小版
```

第一阶段不要做：

```text
完整 VM
完整 GAS
完整网络
完整 rope
完整 boss 行为
```

第二阶段：

```text
Push chain
Rebound
Plan Arbitration
Body lifecycle
GridLayer
```

第三阶段：

```text
Ability / Tag / Attribute / Effect
Interrupt
Runtime Builder
最小 VM
```

第四阶段：

```text
结构识别驱动 VM Program rebuild
复杂 Boss / 机关
AOI snapshot
预测回滚试验
```

## 当前最小可做切片

当前行为层已经先行落地了一组 Service 层基础能力：

```text
Behavior Runtime Kernel v0
Behavior Program Runtime Foundation
Behavior Request / Result Lifecycle
Behavior Propagation Resolver v0
Resolver strategy systems 拆分
Claim Candidate
Claim Arbitration v0
Tag Gate / Interrupt Policy
GA Result Branch / Program Control Flow
```

因此后续计划不再从“VM 输出 MoveRequest”直接跳到完整仲裁和运动闭环，而是先把现有 resolver 输出接入资源锁、仲裁和结果生命周期。

剩余行为层切片按下面顺序推进：

```text
1. Movement Contribution Reducer / MovePush v0
   已落地为 BehaviorRequest、resolver 输出、显式方向输入和 Body 视图 -> Movement contribution -> Reducer / Solve -> final GridDisplacement plan 或 ready tick PushRequest；不要求默认 MotionSlot，不写事实，不新增独立 Motion 层。

2. Commit v0
   已落地为 accepted BehaviorConsequencePlan + BehaviorGridDisplacementEffect -> GridPosition 写入 -> request-result lifecycle 回链；Trace / tick delta 后续单独切片。
```

更早的关系底座已经不再作为“下一刀”重复规划；它们作为 Domain / Relation 与 Behavior Resolver 的前置事实继续被读取。

历史最小切片曾建议拆成两个更小阶段。

第一刀只做关系底座：

```text
GraphEdge
特定业务 relation tag / data component
Relation 创建 / 删除请求
Incident index
最小 GraphTraversal
DeleteBoundaryEdgeTag 不沿 HardEdgeTag
```

第二刀再做玩法闭环：

```text
一个 3 格 L 形组合体
一个 MoveRequest
一个外部 GridBlocker
一次仲裁
一次行为后果求解
一次 Commit
一个 Trace
```

验证：

```text
目标格空时 3 个具体实体一起移动
任意目标格被外部 GridBlocker 挡住时全部不动
自身旧格不算 blocker
Trace 说明成功或失败原因
```

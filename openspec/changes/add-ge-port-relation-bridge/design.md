# GE Port Relation Bridge 设计

## Context

当前已有链路：

```text
GameplayEffectApplyRequest
-> ActiveGameplayEffect
-> OwnedGameplayTag / GameplayModifierAggregate
```

```text
RelationCrud.CreateEdge(a, b).WithEdgeTag<HardEdgeTag>()
-> GraphCreateRequest
-> GraphLifecycleSystem
-> GraphEdge + HardEdgeTag
-> RigidBodyLifecycleSystem
-> Body<RigidBodyScopeTag>
```

```text
MoveRequest
-> Resolver 读取 Body<RigidBodyScopeTag>
-> Movement contribution / solve / plan / commit
-> GridPosition
```

缺口是 GE 状态到 Relation Protocol 的批准翻译点。Runtime World Editor 不能为了测试方便直接写 Relation 权威事实，否则 port 会变成 Presentation / Debug 旁路。

## Goals

- 保持 GE 核心通用，只补 tag view 查询能力。
- 把 port 当作具体玩法 GE，通过普通 GE granted tag 表达方向性 port 状态。
- 用单一 bridge 把 GE port view 翻译为 Relation Protocol request。
- 保持 Graph / Body / MovePush 现有权威边界不变。
- 让 Runtime World Editor 只负责施加 GE 和推进 tick，不直接创建连接。
- 提供足够小的 EditMode 测试，证明完整链路可验证。

## Non-Goals

- 不实现 GE 周期执行器或触发执行器。
- 不实现完整 GE stacking、immunity、attribute、cost、cooldown、periodic / triggered execution。
- 不把 port 做成新的 Relation scope、Graph edge data 或独立 authority。
- 不在 bridge 中写 `GraphEdge`、`BodyMember`、`GridPosition` 或 `BehaviorRequest`。
- 不处理 GE 过期后的自动断边；本 change 只覆盖连接创建和组合体移动 E2E。

## Decisions

### Decision: GE 核心只补通用 tag view 查询

本 change 不把 port 做进 GE 核心模型。GE 核心只补一个通用只读查询能力，供后续 Rooted、PushWeight、Port 等具体玩法语义复用：

```text
GameplayTagViewQuery
```

`GameplayTagViewQuery` 只读 `OwnedGameplayTag`，提供精确 tag 查询；它不读 concrete spec id，不读取或修改 `ActiveGameplayEffect`。

### Decision: Port 是具体玩法 GE catalog，不是 GE 核心

port 的 tag id 和 spec id 放在具体玩法 catalog / debug spec 注册里，而不是放进 GE 核心组件或 lifecycle：

```text
Port.Right
Port.Down
Port.Left
Port.Up
```

测试和 Runtime World Editor 通过 `GameplayEffectApplyRequest` 给实体施加对应 spec。GE 系统照常创建 active effect 和 `OwnedGameplayTag`，不理解 port 连接规则。

### Decision: Bridge 读取相邻互补 port

Bridge 在 `ActiveGameplay` 阶段读取：

```text
OwnedGameplayTag
GridPosition
GridPresenceTag
GraphEdge + HardEdgeTag
```

匹配规则：

```text
A 有 Port.Right，B 在 A + (1,0)，B 有 Port.Left -> 创建 HardEdge(A,B)
A 有 Port.Left，B 在 A + (-1,0)，B 有 Port.Right -> 创建 HardEdge(A,B)
A 有 Port.Up，B 在 A + (0,1)，B 有 Port.Down -> 创建 HardEdge(A,B)
A 有 Port.Down，B 在 A + (0,-1)，B 有 Port.Up -> 创建 HardEdge(A,B)
```

Bridge 只提交：

```csharp
new RelationCrud(entityManager).CreateEdge(a, b).WithEdgeTag<HardEdgeTag>();
```

不直接写 `GraphEdge`。如果当前已有可用 `HardEdgeTag` edge 连接同一 unordered endpoint pair，则不重复提交请求。

### Decision: Bridge 不拥有 port 权威事实

Bridge 没有长期缓存。是否有 port 只由 GE view 决定；是否已经连接只由 Graph facts 决定。Bridge 可以做局部扫描和 deterministic 排序，但不能把扫描结果保存为新 authority。

### Decision: Runtime World Editor 只施加 GE

Runtime World Editor 增加调试按钮：

```text
Apply Port Right GE
Apply Port Down GE
Apply Port Left GE
Apply Port Up GE
```

按钮只创建 `GameplayEffectApplyRequest`，并提交包含 `ActiveGameplay` 的 tick request。连接是否产生由 GE view rebuild 与 Relation bridge 决定。

### Decision: 系统顺序依赖现有 TickPipeline

建议顺序：

```text
GameplayEffectApplySystem
-> GameplayEffectViewRebuildSystem
-> GameplayRelationPortBridgeSystem
-> GraphLifecycleSystem
-> GraphIncidentIndexBuildSystem
-> RigidBodyLifecycleSystem
```

如果现有 system group 无法在同一个 tick 稳定保证顺序，任务中需要用最小 approved group / UpdateAfter 调整，但不得新增独立 tick 或隐藏队列。也可以接受手动验证中需要第二次 Full Tick 才让 Body reconcile，只要文档和测试明确。

## Risks / Trade-offs

- 风险：tag id 用裸数字不够可读。缓解：新增常量类集中定义 `GameplayPortTagIds` 和 `GameplayPortEffectSpecIds`，不让规则散落在测试和 UI 中。
- 风险：bridge 扫描所有 grid entity 成本较高。缓解：本 change 只服务 debug / v0 E2E，数据量小；后续性能优化必须独立 OpenSpec。
- 风险：GE 过期后连接仍存在。缓解：本 change 明确非目标；断边需要另一个 change 定义 edge provenance 与 remove 策略。

## Manual Verification Shape

```text
1. Runtime World Editor 放 Actor(0,0) 与 PushBox(1,0)。
2. 选中 Actor，Apply Port Right GE。
3. 选中 PushBox，Apply Port Left GE。
4. Full Tick，确认 GE tag view 出现。
5. 再 Full Tick 或同 tick 后确认 GraphEdge + HardEdgeTag 出现，Rigid Body 合并。
6. 选中 Actor，Move Right。
7. Full Tick，确认 Actor 到 (1,0)，PushBox 到 (2,0)，且不是 PushRequest 链路。
8. 在前方放 Wall，重复 Move Right，确认组合体整体被阻挡。
```

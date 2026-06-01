# Design: SnakeLink 无向移动约束

## 状态

本设计已废弃旧的固定 `leader -> follower` 方向，也废弃“整个 connected component 永远刚体平移”的临时方案。新的业务依据见 `snake-link-business-redesign.md`。

当前代码和部分 OpenSpec delta 仍保留旧的 `SnakeTendonEdgeTag` 单向语义；后续实现前必须先按 `snake-link-business-redesign.md` 重写 proposal、spec delta、tasks 和测试。

## Context

用户希望蛇键保持组件式：蛇键只是普通 tile 通过 GE、tag 或等价组件获得的能力，不是特殊 Snake entity。蛇键之间的连接也不应绕过现有 Relation Protocol、Relation Graph、Body lifecycle 和 Movement pipeline。

旧方案把蛇键理解为：

```text
A -> B
B 进入 A 的旧格
```

这个方案会产生分离、方向困惑、中段 push 语义不稳定、分叉无法自然表达、以及 RigidBody / Pushable 边界不清的问题。

新方案把蛇键理解为：

```text
A -- B
A 与 B 是无向 SnakeLink
```

行为作用单位始终是现有 `Body`。单个 tile 是 Body，组合体是 Body，SnakeLink endpoint 在 movement 求解时先归一到 Body。

## Goals

- 用无向 `SnakeLink` 表达蛇键连接，不再暴露 leader / follower 业务语义。
- 让已有 movement contribution 命中的 Body 可以沿 SnakeLink body graph 触发蛇行传播。
- 支持多连接和分叉。
- 暂缓环旋转；触达环时先失败，不伪装成刚体平移。
- 保持复杂度为 O(V + E)。
- 保持 Relation Graph 为连接事实 authority。
- 保持 Movement pipeline 为位置提交 authority。
- 保留详细日志，辅助定位 Pushable、RigidBody、分离和 blocker 边界问题。

## Non-Goals

- 不做固定单向 leader / follower。
- 不做 joint / PBD / force / velocity 模型。
- 不做多轮迭代约束求解。
- 不做环自然轮转或无限转圈。
- 不新增行为作用单位、EventBus、私有 TickPipeline 或私有 Commit。
- 不直接写 `GridPosition`、`BodyMember`、`GraphEdge`、Presentation authority state。

## Decisions

### Decision: SnakeLink 是无向 Relation

业务上使用 `A -- B`。Relation Graph 可以短期继续落在现有 `SnakeTendonEdgeTag` tag 上，但 movement 求解不得再按 `EndpointA = leader`、`EndpointB = follower` 解读。

如果要正式重命名到 `SnakeLinkEdgeTag`，应在 tasks 中单独列出代码、测试、RWE、layout 和 Path 更新。

### Decision: Movement scope 以 Body 为节点

SnakeLink endpoint 必须先归一到所属 Body：

```text
tile endpoint -> owning Body
SnakeLink(tileA, tileB) -> BodyA -- BodyB
```

同 Body 内的 SnakeLink 在本次 movement scope 中忽略。RigidBody 内部整体移动仍由现有 Body / HardEdge / RigidBody 路径负责。

### Decision: v1 是 O(n) tree trail propagation

当任意已批准 movement producer 产生 root Body movement contribution，SnakeLink 系统沿无向 body graph 从 root 向外传播。root 使用原始 direction；若某个未访问相邻 Body 能明确进入父 Body 的旧格，则该 Body 使用 `parentCell - childCell` 作为 direction；其余侧向分支或歧义分支继承父 Body direction，以避免分叉断裂。

传播树会记录本次 component 内已分配 Body 的 proposed final endpoint cell。旧格蛇行候选如果会进入已预定 final cell，先回退为继承父 Body direction；若回退后仍会与已预定目标格重叠，则本次 request terminal / invalid。这样保持 O(V + E) 的局部决策，同时避免“每条边距离都为 1 但两个 Body 最终落在同一格”的非法 plan。

该规则只识别 movement 行为，不读取 actor / subject / target 的业务身份，也不依赖 MovePush 私有请求类型。外部 Push、普通 Move、debug movement 进入 `BehaviorMovementContribution(LinkMode = DrivesLinkedMovement)` 后都按同一几何传播规则处理。

所有贡献仍进入 Movement Reducer / Solve / Plan / Arbitration / Commit。SnakeLink 不写最终位置，不写 relation，不创建 BodyMember。

### Decision: cycle v1 terminal

无向 SnakeLink graph 若在本次触达的 component 中形成 cycle，v1 不做环方向选择、不做自然轮转、不做无限转圈。系统记录日志并将相关 request terminal 为 invalid / unresolved。后续若要支持环轮转，需要单独 change 定义环入口、轮转方向、多 root 合并和 Pushable 边界。

### Decision: Blocking 和 Pushable 使用现有 Movement 语义

scope 内 co-moving Body 互相腾出格子时，应由现有 movement solve 判断。

scope 外 Pushable blocker 继续走 `BlockedByPushable -> PushRequestCreated` 路径；SnakeLink 不抢先提交半成品。墙或不可推动 blocker 使本次 scope movement failed / terminal。

### Decision: 距离 1 是最终约束

任何被本 tick 触达的 SnakeLink endpoint，最终 proposed distance 必须保持 Manhattan distance = 1。否则相关 request terminal，且不能部分提交。

已分离的 link 或触达环不应通过整体平移隐藏错误；被触达时应输出日志并进入 invalid / unresolved / terminal 收口。

### Decision: 多 root movement 先保守冲突

同一 connected component 同 tick 内出现多个 root movement 时，v1 先只允许同 request / 同方向重复贡献去重。不同方向或不同 request 先按 conflict / terminal 处理。

后续若要合并同方向不同 request，需要单独定义优先级、因果关系和测试。

### Decision: RWE 只通过现有 authority 保存和重建

RWE 可以提供点击创建、overlay、inspect、layout save / load，但不能直接写 Graph authority。

保存时记录已落地 SnakeLink relation；加载时通过 Relation Protocol 重建。蛇键能力可以来自 GE / tag / 配置，但关系事实仍由 Relation Graph 负责。

## Risks / Trade-offs

- 该版本只做 O(n) 的树形传播，不做多轮占位图搜索；因此分叉只有一条可明确旧格传递的主链，侧向分支继承父节点方向。
- 环不会自然转圈；v1 触达环时直接 terminal，后续若要支持轮转需要单独定义环方向和冲突规则。
- 侧向分支携带移动可能看起来局部像“组合体”，但它不是长期 RigidBody，只是本次 movement contribution 的结果。实现和日志必须明确这一点。
- 日志会增加 tick 噪声，但当前阶段用户明确需要保留，后续删除或降级必须再次确认。

## Implementation Notes

候选实现仍应改造现有蛇腱 Movement module，不新增并行路径。

核心流程：

```text
Collect:
  current tick movement contributions
  endpoint -> Body snapshot
  SnakeLink edge -> Body graph adjacency

Decide:
  root Body + direction
  BFS / DFS tree propagation
  choose trail-old-cell neighbor or carry-parent-direction branch
  reserve proposed final cells inside touched component
  detect same Body edge / duplicate / conflict
  output movement contribution candidates or terminal reason

Apply:
  append BehaviorMovementContribution
  write terminal through approved request terminal path
  never write GridPosition / GraphEdge / BodyMember / Presentation
```

核心 decider 应尽量保持纯数据输入输出，方便后续 Burst/job 化和测试。

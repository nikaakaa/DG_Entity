## Context

当前 rope 一期已经提供：

```text
Relation Protocol -> GraphCreateRequest / GraphDestroyRequest
Graph lifecycle -> GraphEdge + edge tag authority
Movement module -> BehaviorMovementContribution
Movement Reducer -> Solve -> Plan -> Arbitration -> Commit
Runtime World Editor -> Editor / Development Build debug entry
```

蛇腱不是 rope 的参数变体。rope 约束距离，蛇腱约束“follower 的目标格 = leader 的上一格”。它更接近生物结构材料：玩家之后可以观察蛇身如何逐节跟随，再把这个组件拆下来组合自己的结构。

## Goals

- 用最小 v1 验证蛇身跟随核心语义。
- 让蛇身由普通 tile + 单向 relation edge 组合，而不是硬编码 Snake entity。
- 保持 Relation Graph 是链接事实权威，Movement module 只是消费链接并产生 movement contribution。
- 保持 Runtime World Editor 只是调试入口，最终玩家输入形态另行决定。
- 明确不使用 4 向 port；port 继续只服务刚体组合适配。

## Non-Goals

- 不实现最终玩家 UI、道具、背包、材料采集、自动连接规则或生物掉落。
- 不实现连续物理绳、弹性、旋转、斜向跟随、可变长度或端点 port 匹配。
- 不新增 EventBus、私有 TickPipeline、私有 Commit、长期跨 tick cache 或第二套 relation authority。
- 不让 RWE 直接写 `GraphEdge`、`SnakeTendonEdgeTag`、`GridPosition` 行为结果或 Presentation authority state。

## Decisions

### Decision: 蛇腱边是有方向的 Relation Graph 事实

v1 使用：

```text
GraphEdge.EndpointA = leader
GraphEdge.EndpointB = follower
SnakeTendonEdgeTag
```

`SnakeTendonEdgeTag` 只说明 A->B 存在一条蛇腱跟随关系。是否能移动、如何失败、上一格在哪里，都不是 edge metadata。创建和删除必须走 Relation Protocol request，再由 Graph lifecycle 写最终事实。

### Decision: 每个 leader v1 只有一个 outgoing 蛇腱

RWE 和 Relation Protocol helper 要避免同一个 leader 同时创建多个 outgoing `SnakeTendonEdgeTag`。如果正式 Graph 中已经存在 A->B，重复创建应跳过；如果存在 A->C，则 v1 的 RWE 创建入口应拒绝或要求先删除旧边。

后续如果要分叉、肌腱束或多 follower，需要单独 change 定义优先级和冲突语义。

### Decision: 跟随目标是 leader 的上一格，外力移动保持线性组件内聚

Movement snake tendon module 在 Movement Reducer 前运行，读取 current tick movement contribution 快照、当前 `GridPosition` 和 `SnakeTendonEdgeTag`：

```text
leader current cell = L0
leader proposed cell = L1
follower current cell = F0
follower target cell = L0
follower correction = L0 - F0
```

相邻头节点主动移动时，v1 只接受 `follower correction` 是 cardinal 单步。如果 follower 已经在 `L0`，不生成 correction。

链式蛇身通过迭代传播实现：A 的原始移动让 B 进入 A0；B 的蛇腱 correction 又让 C 进入 B0。传播必须有固定预算和 visited 检测，cycle 或预算耗尽时 deterministic unresolved。

如果外力、debug move 或已经分离后的输入打在线性无环蛇腱组件中的任意节点，Snake Tendon Follow 不再按历史距离做非单步追赶，而是把该 `SnakeTendonEdgeTag` 连通组件作为当前 tick 的内聚移动集合，为其它可移动 body 追加同方向 `BehaviorMovementContribution`。这仍然只是 reducer 前的 movement contribution 生产：组件是否真的能一起移动，由 Movement Reducer / Solve / Plan / Arbitration / Commit 决定；任一段被阻挡时，相关 request 通过现有路径整体 blocked / failed，不部分提交。

这一内聚语义只适用于 v1 已批准的线性无环组件。分叉、多 follower、肌腱束、多个 relation material 的组合优先级、以及配置驱动的材料 catalog，都必须通过后续 change 定义 module adapter / 配置边界，不能把新规则塞进 reducer、solve 或 commit 核心。

### Decision: 蛇腱 correction 仍进入标准 movement pipeline

蛇腱系统只追加 `BehaviorMovementContribution`，并带上 root request / causality。最终是否能进入目标格、是否被墙挡、是否与其他 movement 冲突，继续交给 Movement Reducer / Solve / Plan / Arbitration / Commit。

如果 follower correction 被下游 blocker 阻挡，相关 root request 应整体失败或 blocked，不能提交 leader 已移动而 follower 留在原地的半成品。

### Decision: RWE 输入是两次点击，不是 port 点击

v1 RWE 提供一个开发期工具状态：

```text
SnakeTendon idle
click entity A -> pending leader A
click entity B -> submit A->B create request
click entity A when A already has outgoing snake tendon -> submit destroy request for that outgoing edge
cancel -> clear pending state
```

这个交互只用于验证编辑器可连两个 tile。它不代表最终玩家输入；最终形态可以以后改成道具、tile 组件、工作台装配、自动贴合或生物材料安装。

## Risks / Trade-offs

- 风险：把蛇腱做成“外部约束器”，玩家学不到系统组成。
  - 缓解：最终事实是普通 `GraphEdge + SnakeTendonEdgeTag`，行为只是读取 relation graph 的 Movement module。
- 风险：跟随链需要上一格，容易引入跨 tick cache。
  - 缓解：v1 只从当前 tick 的 `GridPosition` 和 current tick contribution 快照推导上一格，不写长期 cache。
- 风险：RWE 点击工具与最终玩法混淆。
  - 缓解：spec 明确 RWE 是 Editor / Development Build debug entry，最终玩家形态不在本 change 决定。
- 风险：多分叉和 cycle 复杂度过高。
  - 缓解：v1 单 outgoing，固定预算，cycle deterministic unresolved。

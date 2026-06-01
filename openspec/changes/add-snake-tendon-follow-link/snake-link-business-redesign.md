# SnakeLink 业务重设计记录

## 状态

本文记录 2026-06-01 针对蛇键业务逻辑重新讨论后的当前共识。当前 change 的 proposal、design、spec delta、tasks、实现和测试都应按本文理解；如果看到旧的 `leader -> follower`、one outgoing、actor / subject 分支，或“整个 connected component 永远刚体平移”的文案，应按本文修正。

代码命名短期继续沿用 `SnakeTendonEdgeTag` / `SnakeTendonFollow`，业务术语按 `SnakeLink` 理解。正式重命名应另拆任务。

## 当前 v1 决策摘要

v1 采用 O(V + E) 的无向 Body graph 几何传播：

```text
输入：current tick 已进入 Movement pipeline 的 movement contribution
构图：SnakeLink(endpointA, endpointB) 先归一为 BodyA -- BodyB
传播：从 root Body 沿无向 Body graph 建传播树
蛇行：能明确填入父 Body 旧格的相邻 Body 使用 parentCell - childCell
侧支：侧向分支或歧义分支继承父 Body direction
提交：仍交给 Movement Reducer / Solve / Plan / Arbitration / Commit
约束：触达的 SnakeLink 最终 Manhattan distance 必须为 1
```

这不是长期 RigidBody，也不写 Body authority。看起来“像组合体”的情况只来自侧向分支继承父节点 direction，用来避免分叉断裂；直线转弯和端点 push 应表现为蛇行旧格传递。

明确采用的规则：

```text
蛇键能力：普通 tile 通过 GE / tag / 配置获得，不是特殊 Snake entity
SnakeLink：无向 relation，不表达 leader / follower / head / tail
行为单元：始终是 Body，单 tile 也算 Body
命中方式：只响应已有 movement contribution，不按 actor / subject / target 分业务
RigidBody：endpoint 归一到整个 Body，并继续从该 Body 内其他 SnakeLink 扩展
同 Body：两个 endpoint 已在同一 Body 时，SnakeLink 在 movement scope 中忽略
分叉：一条明确旧格链蛇行，其余侧向 / 歧义分支继承父节点方向
环：v1 触达时 terminal / invalid，不刚体平移、不自然轮转
Pushable：外部 Pushable blocker 仍走现有 Push / Move downstream request
日志：`[DEBUG-snake-tendon]` 保留，直到用户明确说可以删除
```

明确不采用的方案：

```text
固定单向 leader / follower
按 actor / subject / target 身份拆业务分支
把 SnakeLink 变成 joint / PBD / force / velocity 物理约束
多轮迭代求解距离约束
环轮转 / 无限转圈
为了蛇键新增 EventBus、私有 TickPipeline、私有 Commit 或私有 push chain
整个 connected component 无条件同方向刚体平移
```

## 核心词汇

`SnakeKey` / 蛇键：
普通 tile 通过 GE、tag 或等价组件获得的蛇键能力。它不是特殊 Snake entity，也不应该绕过现有 tile / Body / GE / Relation 体系。

`SnakeLink`：
两个蛇键 endpoint 之间的无向连接关系。业务上写作 `A -- B`，不再写作 `A -> B`。它表达连接，不表达 leader、follower、actor、subject 或固定传播方向。

`Body`：
行为作用单元。单个 tile 也是 Body；多个 tile 的组合体由现有 HardEdge / RigidBody / Body lifecycle 管理。SnakeLink 的 movement 求解必须先把 endpoint 归一到所属 Body。

`movement root`：
本 tick 中由现有 Move / Push / debug 等路径产生的移动贡献。SnakeLink 不识别新的“蛇键动作”，只消费已经进入 movement pipeline 的移动意图。

`旧格蛇行`：
某个父 Body 移动后，如果相邻 SnakeLink Body 可以进入父 Body 的旧 endpoint cell，则该相邻 Body 的方向为 `parentCell - childCell`。

`侧向携带`：
当相邻 Body 不能明确进入父 Body 旧格，或同一父节点存在分叉歧义时，该相邻 Body 继承父 Body direction。本规则用于保持分叉连接，不代表创建长期刚体。

## 已确认业务规则

### 1. SnakeLink 是无向边

旧的固定方向废弃：

```text
A -> B
```

新语义：

```text
A -- B
```

SnakeLink 不自带方向，不区分 head / tail / leader / follower。传播方向只由本 tick 的 movement contribution 与 endpoint 几何关系决定。

### 2. 行为单元始终是 Body

蛇键之间的关系不能制造新的行为作用单位。所有求解都先归一到 Body：

```text
SnakeLink(tileA, tileB)
-> BodyA -- BodyB
```

如果两个 endpoint 已经属于同一个 `RigidBodyScopeTag` Body，则本次 movement 求解忽略这条 SnakeLink。Body 内部已经由 RigidBody / HardEdge 保证整体移动，SnakeLink 不能重复制造另一套组合体语义。

如果一个 Body 内有多个成员 tile 参与多条 SnakeLink，构图时从这些成员 endpoint 收集所有外连 SnakeLink，归一后都落到同一个 Body 节点上继续扩展。

### 3. SnakeLink 只识别 movement 行为

SnakeLink 不关心 actor、subject、target 这些请求字段的业务身份，也不新增独立动作类型。它只看现有 movement pipeline 中的移动贡献：

```text
BehaviorMovementContribution(LinkMode = DrivesLinkedMovement)
```

Move、Push 或 debug movement 进入 contribution 后都走同一套几何传播规则。不能因为 request type 是 Push 就整条链刚体平移，也不能因为某个字段叫 actor / subject 就产生另一条路径。

### 4. v1 做 O(n) 树形几何传播

当前 v1 的规则：

```text
1. 已有系统产生 root Body movement contribution，方向为 D。
2. 从 root Body 出发，沿无向 SnakeLink body graph 做 BFS / DFS。
3. 若 component 内存在 cycle，本次 request terminal / invalid。
4. 对每个已访问父 Body，选择可明确填入父旧格的未访问相邻 Body 作为蛇行延续。
5. 该蛇行 Body 使用 parentCell - childCell 作为 movement direction。
6. 其他未访问相邻 Body 继承父 Body direction，作为侧向携带分支。
7. 所有 contribution 仍进入 Movement Reducer / Solve / Plan / Arbitration / Commit。
```

典型直线链：

```text
A(0,0) -- B(-1,0) -- C(-2,0)
A 向上移动
=> A 到 (0,1)
=> B 到 A 旧格 (0,0)
=> C 到 B 旧格 (-1,0)
```

典型侧推：

```text
A(0,0) -- B(0,-1) -- C(0,-2)
B 向右移动
=> A、B、C 都向右移动
```

侧推看起来像一条杆，不是因为 SnakeLink 创建了长期刚体，而是因为没有明确的旧格延续方向；为保持距离 1，相邻 Body 继承父方向。

### 5. 支持多连接和分叉

无向图允许一个蛇键连接多个蛇键。分叉按传播树处理：

```text
a - b - c
    |
    d - e
        |
        f
```

如果 `b` 向左移动，当前期望是：

```text
b 向左
a 向左
c -> b 旧格
d 向左
e -> d 旧格
f -> e 旧格
```

这对应“一条可明确旧格延续的链蛇行，其余侧向分支继承父方向”。后续如果要在多个等价候选之间选择更聪明的分支，需要单独定义优先级。

### 6. 环 v1 先失败

环可以作为关系事实存在，但 v1 movement 触达时不做自然轮转、不做刚体平移伪装：

```text
A - B
|   |
D - C
```

本次触达环时 request terminal / invalid。自然轮转、无限转圈、自下而上的占位传播都不放进当前 v1。

### 7. 距离 1 是约束，不允许分离提交

SnakeLink 两端的有效 endpoint 在格子语义上应保持 Manhattan distance = 1。实现必须防止：

```text
A 移动了
B 没动
A -- B 距离变成 2
tick 仍提交成功
```

如果进入 tick 前 link 已经分离，SnakeLink 不应通过同方向平移把错误藏起来。被触达时应输出日志，并按 invalid / unresolved / terminal 收口。

### 8. Pushable blocker 走现有路径

如果 SnakeLink scope 的目标格遇到 scope 外 Pushable blocker，不新增蛇键专用 push 路径：

```text
Movement Solve 产生 BlockedByPushable
MovePush handler 创建 downstream PushRequest
当前 tick 不提交半成品
下一 tick 由 downstream PushRequest 作为普通 movement root 重新进入流程
```

SnakeLink 只扩大本次 movement 的传播 scope，不接管 Pushable 的业务。

### 9. 同一 component 的多 root movement 先保守处理

同一个 SnakeLink connected component 在同一 tick 内可能出现多个 root movement。v1 先采用保守策略：

```text
同 request / 同方向 / 同 Body 的重复贡献：去重
不同方向：terminal / conflict
不同 request：先 terminal / conflict
```

如果后续需要“同方向不同 request 合并”或“按优先级选择 root”，必须单独写清楚合并规则和测试。

### 10. Runtime World Editor 和保存

RWE 只是开发期入口，不是独立 authority。SnakeLink 关系必须通过现有 Relation Protocol 创建和删除，最终 authority 仍是 Relation Graph。

RWE 保存 / 序列化时应保存已落地的 SnakeLink relation，并在加载布局时通过 Relation Protocol 重建，而不是直接写 `GraphEdge` 或只依赖临时编辑器字段。

### 11. 日志必须保留

当前阶段不要删除蛇键日志。日志是定位分离、Pushable、外部 push、RigidBody 归一、blocking、多 root 冲突和传播方向选择的主要证据。

需要能从 Unity Console 看到至少这些信息：

```text
tick
root request
root Body
root direction
endpoint count
Body-normalized edge
ignored same-Body link
component size
trail candidate / selected
carry-parent-direction branch
generated contribution
blocked / pushable defer
distance validation
terminal / conflict reason
```

以后如果要删、降级或改成采样日志，必须等用户明确说可以删。

## 性能目标

首选复杂度：

```text
O(V + E)
```

其中 `V` 是本次触达的 Body 数，`E` 是本次触达的 SnakeLink body edges。当前实现按 tick 构建 adjacency，并对每个 component 做一次 BFS / DFS，避免每个 Body 反复扫描全量 edge。

可接受但不优先：

```text
O(n log n)
```

当前不把 `O(n^2)` 占位传播放入 v1。用户能接受 `O(n^2)` 的前提是它真的实现自然占位传播 / 环轮转等复杂效果；当前先保持 O(n)。

已观察到的性能风险：

```text
100 tile + 1 个蛇键，非编辑器约 50 FPS
空场景约 120 FPS
BehaviorMovementSolveSystem 曾出现 160ms+ 峰值
卡顿发生在 tick 求解阶段
```

## 后续单独 change 候选

这些内容已经讨论过，但不放入当前 v1：

```text
SnakeTendon* -> SnakeLink* 正式重命名
完整 GE 化的 SnakeKey 能力 authoring / 保存 / 加载
旋转 tile 的业务管理
Relation validation 层禁止或限制 SnakeLink cycle
同方向不同 request 的合并优先级
环轮转 / 自然转圈
复杂占位图搜索
更细粒度日志采样或日志降级
```

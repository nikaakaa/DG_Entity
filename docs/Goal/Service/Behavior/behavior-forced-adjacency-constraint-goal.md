# Behavior Forced Adjacency Constraint 目标

## 目标

强制相邻约束是 Movement 业务族中的固定一格关系约束。它只表达：

```text
GraphEdge 两端 endpoint 最终保持 Manhattan distance = 1
```

它不是蛇业务，不表达头尾、leader / follower 或固定链序；也不是刚体、二维力矩、质量、惯性、旋转矩阵或物理岛求解。它允许形状在格子上变形，只要求每条约束边在最终候选运动中仍保持一格相邻。

当同一个 connected component 中存在多个满足固定一格约束的候选移动结果时，系统需要一个稳定、可测试、低复杂度的解选择策略。当前目标是先支持离散格上的局部跟随、推入让位、侧枝挂载和平移 fallback，不做全局最优搜索、不做 torque / pivot / rotation、不引入第二套 movement path。

当前实现路径记录在：

```text
docs/Path/Service/Behavior/behavior-movement-forced-adjacency-constraint-path.md
```

## 核心结论

```text
强制相邻约束 = 固定一格相邻关系 + Movement 解选择策略
```

它和刚体的区别：

```text
刚体：保持整体形状和角度
强制相邻约束：只保持 edge 两端一格相邻，形状可以变
```

它和蛇 / 有序链的区别：

```text
蛇 / 有序链：有头尾、顺序、尾部语义
强制相邻约束：只有无向 GraphEdge，不保存头尾或顺序
```

它和力矩模型的区别：

```text
力矩模型：根据作用点、质心、扭矩、旋转候选求解
强制相邻约束：只按 grid direction、相邻 graph 和 blocker 处理离散位移
```

## 解选择规则

### Root

Root 是本 tick 中被原始 movement contribution 直接驱动的 Body。它不是头、尾或 leader，只是本次传播的起点。

```text
A -- B -- C
直接移动 A 时，A 是 root
直接推 B 时，B 是 root
```

### 推入让位

如果 parent 的目标格正好是 child 当前格，child 不失败，而是沿 parent direction 让位。

```text
初始：
A B C .

A →

结果：
. A B C
```

这类场景可以表现得像整体平移，但语义是沿相邻约束传播让位，不是把 component 变成刚体。

### 拉动跟随

如果 root 从链端向外移动，没有进入 neighbor 当前格，后续节点进入 parent 旧格。

```text
初始：
A B C

A ←

结果：
A B C
整体向左展开为：
A' A B
```

含义是 B 进入 A 的旧格，C 进入 B 的旧格。

### 中段垂直推

对一条横向单链从中段垂直推时，整条链同方向平移。原因是左右两侧都试图进入中段旧格会冲突，平移是保持所有约束一格相邻的稳定解。

```text
初始：
. . .
A B C
. . .

B ↑

结果：
A B C
. . .
. . .
```

### 侧枝挂载

当一条主传播带被推动时，挂在主传播带节点上的第一层侧枝跟随 parent 平移；侧枝后续节点再按旧格跟随。

```text
初始：
. C . .
A B D F
. E . .

A/B/D/F →

结果：
. . C .
. A B D F
. . E .
```

这里 A/B/D/F 是主传播带，C/E 是挂在 B 上的一层侧枝，随 B 向右平移。

另一个方向：

```text
初始：
. C . .
A B D F
. E . .

C/B/E ↓

结果：
. . . .
. C F .
A B D .
. E . .
```

这里 C/B/E 是主传播带；A 和 D 作为 B 的第一层侧枝随 B 向下平移；F 是 D 的后续，进入 D 的旧格。

### 形状可变

强制相邻约束不保持原始形状。L 形可以被拉成直线，只要每条 edge 最终仍保持一格相邻。

```text
初始：
A B
C .

A →

结果：
C A B
```

含义是 A 推 B 让位，C 进入 A 的旧格，最终 C--A、A--B 都仍是一格相邻。

另一个方向：

```text
初始：
A B
C .

C →

结果：
B .
A C
```

含义是 C 是 root，A 进入 C 的旧格，B 进入 A 的旧格；不要求变成直线，也不要求保持 L 形。

### 冲突 fallback

如果某个节点按旧格跟随会进入已预定格，优先 fallback 为 parent direction 平移。若平移目标仍冲突，才 terminal / invalid。

```text
旧格跟随目标被内部节点预定
-> 改为随 parent direction 平移
-> 平移仍冲突才失败
```

这条规则只处理内部传播冲突，不允许绕过外部 blocker。

当同一个 parent 同时存在“正面占位让位”和“旧格跟随”两类邻居时，正面占位邻居不应让唯一旧格跟随候选变成歧义。只要旧格跟随候选唯一，它仍然走旧格跟随；正面占位邻居继续按 parent direction 让位。

```text
初始：
A B
D C

C ←

结果：
B .
A D
```

这里 D 是正面占位让位，B 是唯一旧格跟随候选，A 继续进入 B 的旧格；不是整个 A/B/C/D 同方向平移。

### 外部 blocker

对外部 blocker，整个相关 movement 像一个整体碰撞体处理：

```text
A B C #

A →

结果：
撞墙，A/B/C 都不提交位移
```

如果外部 blocker 是 Pushable，则当前 tick 不提交 A/B/C 的位移，而是创建标准 downstream PushRequest：

```text
A B C P .

A →

结果：
当前 tick A/B/C 不动
创建 PushRequest(P, →)
后续 PushRequest 通过 ready tick 重新进入标准 Behavior pipeline
```

强制相邻约束不自己递归推箱子，不实现同 tick AtomicPushChain。

Pushable blocker 不要求一定直接挡在 root 正前方。只要它挡住的是同一 request 通过强制相邻约束传播得到的依赖 Body，当前 request 也应该先交给标准 MovePush downstream request 链路，而不是让上游 CanMove Body 先提交半截位移，也不是被 post-solve distance validation 抢先判成 `ForcedAdjacencyInvalidCorrection`。

### 牵引环

simple cycle core 可以作为牵引环参与同一次 movement scope。root 如果通过唯一非 cycle 外枝链触达 simple cycle core，外枝链先按旧格跟随 / parent direction carry 规则把运动传到 cycle entry。entry 能进入环内相邻旧格时，cycle core 生成 cyclic shift；entry 不能进入相邻旧格但整个已触达外枝链与 cycle core 可同方向稳定携带时，未分配的 cycle core 与挂在 cycle core 上的被动外枝按牵引路径末端 anchor motion direction 平移。

这不是通用图搜索。多入口、外枝路径分叉、带弦环、多环、额外非 cycle 外枝或需要选择多个占位方向的图仍 deterministic invalid / terminal。

### 已确认复杂牵引环样例

以下样例记录目标语义，不表示当前实现已经全部覆盖。图中 `R0` 到 `R7` 是 simple cycle core，`A/B/C` 是右上外枝链，`S0/S1/S2` 是挂在 `R4` 上的左下外枝链。样例二只确认前后状态；不要把它简化成无环链旧格补位、刚体平移或“除 root 外整体平移”的泛化规则。因为这里存在环，后续实现必须从牵引环传播、环方向选择和最终约束距离为 1 的候选结果推导该后态。

当 `A` 从右上外枝链向下推动时，右上外枝链向下压入环，环按顺时针 cyclic shift 让位，左下外枝链跟随其挂点移动，所有强制相邻边最终仍保持 Manhattan distance = 1。

```text
前：
.   .   .   .   A
.   .   .   .   B
.   R6  R7  R0  C
.   R5  .   R1  .
S0  R4  R3  R2  .
S1  .   .   .   .
S2  .   .   .   .

后：
.   .   .   .   .
.   .   .   .   A
.   R5  R6  R7  B
S0  R4  .   R0  C
S1  R3  R2  R1  .
S2  .   .   .   .
.   .   .   .   .
```

当 `A` 向右推动时，确认的目标后态是：`A` 保留原始向右 movement，`B` 位于 `A` 左侧，`C` 位于 `B` 下方，`R0` 到 `R7` 与 `S0/S1/S2` 到达下图位置，并保持所有约束距离为 1。这个后态看起来像非 root 节点整体上移一格，但它不是独立传播规则，只是该带环拓扑在此输入下的确认结果。

```text
前：
.   .   .   .   A   .
.   .   .   .   B   .
.   R6  R7  R0  C   .
.   R5  .   R1  .   .
S0  R4  R3  R2  .   .
S1  .   .   .   .   .
S2  .   .   .   .   .

后：
.   .   .   .   B   A
.   R6  R7  R0  C   .
.   R5  .   R1  .   .
S0  R4  R3  R2  .   .
S1  .   .   .   .   .
S2  .   .   .   .   .
.   .   .   .   .   .
```

## 多输入与复杂物体

同 tick 多个 movement source 作用到同一 Body 或同一约束 component 时，不能由强制相邻约束抢先替代 Movement Contribution Reducer 的多向量合成 / 抵消 / unresolved 语义。

```text
多个 movement source
-> Movement Contribution Reducer 负责同类 movement 合成与仲裁
-> Forced Adjacency Constraint 只基于可表达的 movement direction 做约束传播
```

复杂物体的作用位置、接触点、偏心推力和二维力矩不进入当前目标。要支持这些，需要新的 input contract，例如 contact cell / force application point / pivot / rotation candidate，并通过独立 Goal / OpenSpec 定义。

## 不做什么

```text
不做二维力矩、旋转矩阵、质心或惯性
不做全局最优移动搜索
不保存头尾、链序或 leader / follower
不把 GraphEdge 变成刚体形状约束
不绕过 Movement Reducer / Solve / Plan / Commit
不在强制相邻约束里递归创建 PushRequest 链
不在当前 request 内实现 AtomicPushChain
```

## 验收方向

```text
单链向链内推时整体让位
单链向链外拉时旧格跟随
中段垂直推时整条链同方向平移
主传播带侧枝第一层跟随 parent 平移
侧枝后续节点进入 parent 旧格
L 形允许变形，只保持 edge 两端一格相邻
内部旧格冲突时优先 fallback 为平移
外部墙 blocker 阻止整个相关 movement 提交
外部 Pushable blocker 创建标准 downstream PushRequest
依赖 Body 命中外部 Pushable blocker 时，原 request 不生成半截位移 plan，只创建 downstream PushRequest
唯一非 cycle 外枝链触达 simple cycle core 时形成牵引环
牵引环可触发 cyclic shift 或同方向平移 fallback
复杂牵引环样例的 A 向下与 A 向右后态必须保持所有 edge 距离为 1，并按环传播解释
分叉牵引路径、多入口牵引路径、带弦环和多环 deterministic invalid
多输入合成不绕过 Movement Contribution Reducer
```

## ADDED Requirements

### Requirement: Forced Adjacency Constraint Movement
Forced Adjacency Constraint Movement SHALL 作为 Movement module 读取 current tick movement contribution 和无向强制相邻约束 relation，将每个 endpoint 归一到所属 `Body` 后，沿 constraint body graph 传播每个 connected Body 的本 tick movement direction。root Body SHALL 使用原始 contribution direction；可明确填入父 Body 旧格的相邻 Body SHALL 使用 `parentCell - childCell` direction；侧向分支或歧义分支 SHALL 继承父 Body direction 以保持相邻关系。它 MUST NOT 表达 snake、tendon、leader、follower、head、tail 或固定传播方向，MUST NOT 创建新的行为作用单元，且 MUST NOT 写 `GridPosition`、`BodyMember`、`GraphEdge`、`BehaviorConsequencePlan`、`BehaviorResult` 或 Presentation authority facts。

#### Scenario: 直线链转弯时按旧格保持相邻
- **GIVEN** A、B、C 是三个可移动 Body
- **AND** A--B、B--C 是已落地强制相邻约束 relation
- **AND** A 位于 `(0,0)`，B 位于 `(-1,0)`，C 位于 `(-2,0)`
- **AND** A 在 current tick 收到向上移动一格的 Move contribution
- **WHEN** Forced Adjacency Constraint Movement 在 Movement Reducer 前求解
- **THEN** 系统为 B 追加向右 movement contribution，使 B 进入 A 的旧格 `(0,0)`
- **AND** 系统为 C 追加向右 movement contribution，使 C 进入 B 的旧格 `(-1,0)`
- **AND** A、B、C 的 movement 进入标准 Movement Reducer / Solve / Plan / Commit path

#### Scenario: 中段侧向 Push 时相邻 Body 被携带
- **GIVEN** A、B、C 通过强制相邻约束 A--B 和 B--C 连接
- **AND** B 收到向右移动一格的 Push contribution
- **WHEN** Forced Adjacency Constraint Movement 求解
- **THEN** A、B、C 均按向右方向参与本次 movement
- **AND** A 和 C 不会因为旧的单向关系被留在原地
- **AND** 因为 B 的移动方向垂直于约束边方向，A 与 C 作为侧向连接继承 B 的方向

### Requirement: Forced Adjacency Constraint Distance Invariant
Forced Adjacency Constraint Movement SHALL 对本 tick 触达的 constraint edge 保持最终 Manhattan distance = 1。已分离 edge 被触达时 MUST NOT 通过 connected set 同方向平移隐藏错误；相关 request SHALL terminal / unresolved。

#### Scenario: 已分离 edge 被触达时失败
- **GIVEN** A--B 是强制相邻约束 relation
- **AND** A 位于 `(0,0)`，B 位于 `(3,0)`
- **AND** A 收到向右 movement contribution
- **WHEN** Forced Adjacency Constraint Movement 或 post-solve distance validation 处理该 edge
- **THEN** 相关 request terminal / unresolved
- **AND** 日志记录 invalid separated edge
- **AND** 系统不通过让 A 和 B 同方向移动来把分离状态伪装成合法

#### Scenario: Solve 后距离不是一格时终止
- **GIVEN** A--B 是本 tick 触达的强制相邻约束 relation
- **AND** Movement Solve 认为 A 或 B 可以移动
- **WHEN** proposed final endpoint cell 的 Manhattan distance 不等于 1
- **THEN** 相关 request 被 terminal
- **AND** Movement Plan Build 不为已 terminal request 创建最终 displacement plan

### Requirement: Forced Adjacency Constraint Multiple Connections
Forced Adjacency Constraint Movement SHALL 支持同一个 Body 通过多个强制相邻约束连接到多个 Body。分叉 SHALL 按同一传播树处理：至多一条相邻边作为旧格传递主链，其余侧向或歧义分支继承父节点方向，避免分离。

#### Scenario: 分叉中一条链旧格传递，侧向分支被携带
- **GIVEN** A--B、B--C、B--D 是已落地强制相邻约束 relation
- **AND** B 收到向左 movement contribution
- **WHEN** Forced Adjacency Constraint Movement 求解
- **THEN** B 使用向左 direction
- **AND** 一个可明确填入 B 旧格的相邻 Body 使用旧格传递 direction
- **AND** 侧向或歧义分支继承 B 的向左 direction
- **AND** 本次 movement scope 中不得生成两个 Body 占用同一目标格的 plan

#### Scenario: 同 Body 内约束被忽略
- **GIVEN** tile A 和 tile B 已经属于同一个 `RigidBodyScopeTag` Body X
- **AND** A 与 B 之间存在强制相邻约束 relation
- **WHEN** Body X 收到 movement contribution
- **THEN** Forced Adjacency Constraint Movement 不因为 A--B 生成额外 contribution
- **AND** Body X 内部成员仍由现有 Body movement path 移动

### Requirement: Forced Adjacency Constraint Cycle Core Shift
Forced Adjacency Constraint Movement SHALL 在 graph 包含单一 simple cycle core 时稳定结束。若 root Body 位于 cycle core 上，且 root direction 指向 cycle core 上相邻 Body 的旧格，系统 SHALL 先为 cycle core 生成同方向 cyclic shift final cell reservation，再从 cycle core 向非 cycle 外枝继续现有 old-cell / carry 传播。cycle core reservation MUST 优先于外枝 reservation；外枝不得抢占 cycle core 已预定 final cell。若 root Body 位于 cycle core 上，但 root direction 不指向 cycle core 相邻 Body 的旧格，系统 SHALL 将整个 connected component 按 root direction 平移，为 component 中除 root 外的 Body 生成同方向 movement contribution。若 root Body 不在 cycle core 上，但直接连接到 cycle core，且 root direction 推动相邻 cycle Body 进入 cycle core 内相邻 Body 旧格，系统 SHALL 保留 root 原始 movement，并为 cycle core 生成对应 cyclic shift。若 root Body 通过唯一非 cycle 外枝路径触达 cycle core，系统 SHALL 将 cycle core 作为牵引环加入同一 movement scope：牵引路径先按现有 old-cell / carry 规则传播，cycle entry 能进入环内相邻旧格时生成 cyclic shift，不能进入相邻旧格但可稳定保持相邻时按牵引路径末端 anchor motion direction 平移未分配的 cycle core 与挂在 cycle core 上的被动外枝。唯一牵引路径本身 MUST NOT 分叉；但 cycle core 上除牵引 entry 之外的被动外枝 MAY 作为被 cycle motion 或 fallback translation 带动的依赖 Body 参与同一 movement scope。多入口、牵引路径分叉、带弦环、多环、需要选择多个 cycle 方向或需要全局占位搜索的 component SHALL deterministic terminal / unresolved。该能力 MUST NOT 创建新的 request type、resolver scope、authority fact、plan path、commit path 或 Presentation path。

#### Scenario: root 指向环上相邻旧格时环本体顺序位移
- **GIVEN** A、B、C、D 形成强制相邻约束 cycle A--B、B--C、C--D、D--A
- **AND** A 位于 `(0,1)`，B 位于 `(1,1)`，C 位于 `(1,0)`，D 位于 `(0,0)`
- **AND** A 收到向右 movement contribution
- **WHEN** Forced Adjacency Constraint Movement 求解
- **THEN** A 的 final cell reservation 为 B 的旧格 `(1,1)`
- **AND** B 的 final cell reservation 为 C 的旧格 `(1,0)`
- **AND** C 的 final cell reservation 为 D 的旧格 `(0,0)`
- **AND** D 的 final cell reservation 为 A 的旧格 `(0,1)`
- **AND** A、B、C、D 的 movement 进入标准 Movement Reducer / Solve / Plan / Commit path

#### Scenario: cycle core 外枝不能抢占环本体预定格
- **GIVEN** A、B、C、D 形成强制相邻约束 cycle A--B、B--C、C--D、D--A
- **AND** X 通过强制相邻约束连接到 B
- **AND** A 收到进入 B 旧格的 movement contribution
- **WHEN** Forced Adjacency Constraint Movement 先为 cycle core 生成 reservations
- **AND** X 按 old-cell transfer 想进入 B 的旧格
- **THEN** X 的 old-cell target 因已被 cycle core reserved 而不可用
- **AND** X 回退为 carry B 的 cycle shift direction
- **AND** 若 carry target 仍冲突，相关 request terminal / unresolved

#### Scenario: root 不指向相邻旧格时 simple cycle component 平移
- **GIVEN** A、B、C、D 形成强制相邻约束 cycle A--B、B--C、C--D、D--A
- **AND** X 通过强制相邻约束连接到 B
- **AND** A 位于 `(0,1)`，B 位于 `(1,1)`，C 位于 `(1,0)`，D 位于 `(0,0)`，X 位于 `(2,1)`
- **AND** A 收到向上 movement contribution
- **WHEN** Forced Adjacency Constraint Movement 求解
- **THEN** A 的 final cell reservation 为 `(0,2)`
- **AND** B 的 final cell reservation 为 `(1,2)`
- **AND** C 的 final cell reservation 为 `(1,1)`
- **AND** D 的 final cell reservation 为 `(0,1)`
- **AND** X 的 final cell reservation 为 `(2,2)`
- **AND** A、B、C、D、X 的 movement 进入标准 Movement Reducer / Solve / Plan / Commit path

#### Scenario: 直接外枝 root 推动 cycle core 顺序位移
- **GIVEN** A、B、C、D、E、F、G、H 形成强制相邻约束 cycle A--B--C--D--E--F--G--H--A
- **AND** X 通过强制相邻约束连接到 E
- **AND** A 位于 `(0,2)`，B 位于 `(0,1)`，C 位于 `(0,0)`，D 位于 `(-1,0)`，E 位于 `(-2,0)`，F 位于 `(-2,1)`，G 位于 `(-2,2)`，H 位于 `(-1,2)`，X 位于 `(-3,0)`
- **AND** X 收到向上 movement contribution
- **WHEN** Forced Adjacency Constraint Movement 求解
- **THEN** X 的 final cell reservation 为 `(-3,1)`
- **AND** E 的 final cell reservation 为 F 的旧格 `(-2,1)`
- **AND** F 的 final cell reservation 为 G 的旧格 `(-2,2)`
- **AND** G 的 final cell reservation 为 H 的旧格 `(-1,2)`
- **AND** H 的 final cell reservation 为 A 的旧格 `(0,2)`
- **AND** A、B、C、D 按同一 cyclic shift 方向继续占用下一个 cycle Body 的旧格
- **AND** 所有 movement 进入标准 Movement Reducer / Solve / Plan / Commit path

#### Scenario: 唯一外枝链触达 cycle core 时形成牵引环
- **GIVEN** A、B、C、D、E、F、G、H 形成强制相邻约束 cycle A--B--C--D--E--F--G--H--A
- **AND** P、Q、R 形成唯一外枝链 P--Q--R--E，其中 R 直接连接 cycle Body E
- **AND** P 收到向上 movement contribution
- **WHEN** Forced Adjacency Constraint Movement 求解
- **THEN** P、Q、R 先按现有 old-cell / carry 规则进入同一 movement scope
- **AND** E 作为 cycle entry 参与本次牵引环求解
- **AND** 若 E 能进入 cycle core 内相邻 Body 的旧格，cycle core 生成对应 cyclic shift reservations
- **AND** 若 E 不能进入相邻旧格但牵引路径与 cycle core 可按牵引路径末端 anchor motion direction 稳定保持相邻，未分配的 cycle core 与被动外枝按 anchor motion direction 平移
- **AND** 所有 movement 仍进入标准 Movement Reducer / Solve / Plan / Commit path

#### Scenario: 牵引环带被动外枝时 root 向下触发 cyclic shift
- **GIVEN** R0 到 R7 形成 simple cycle core
- **AND** A--B--C--R0 是唯一右上牵引外枝链
- **AND** R4--S0--S1--S2 是挂在 cycle core 上的被动外枝链
- **AND** A 收到向下 movement contribution
- **WHEN** Forced Adjacency Constraint Movement 求解
- **THEN** A、B、C 沿向下方向压入 cycle entry
- **AND** R0 到 R7 生成顺时针 cyclic shift
- **AND** S0、S1、S2 由 R4 的 cycle motion 带动，最终所有强制相邻 edge 的 Manhattan distance 均为 1
- **AND** 所有 movement 仍进入标准 Movement Reducer / Solve / Plan / Commit path

#### Scenario: 牵引环带被动外枝时 fallback 使用 anchor motion direction
- **GIVEN** R0 到 R7 形成 simple cycle core
- **AND** A--B--C--R0 是唯一右上牵引外枝链
- **AND** R4--S0--S1--S2 是挂在 cycle core 上的被动外枝链
- **AND** A 收到向右 movement contribution
- **WHEN** Forced Adjacency Constraint Movement 求解
- **THEN** A 保留向右 movement
- **AND** B 与 C 按 old-cell transfer 到达可保持 A--B--C 相邻的位置
- **AND** cycle core 与被动外枝按 C 的 anchor motion direction 被带动，而不是按 A 的 root direction 被整体右移
- **AND** 所有强制相邻 edge 的最终 Manhattan distance 均为 1
- **AND** 所有 movement 仍进入标准 Movement Reducer / Solve / Plan / Commit path

#### Scenario: 不支持的复杂环输入稳定失败
- **GIVEN** 一个强制相邻约束 connected component 包含 cycle
- **AND** root Body 不在 cycle core 上，且不存在唯一非 cycle 外枝路径触达 cycle core，或 component 包含多个 cycle / chord / 多入口牵引路径 / 分叉牵引路径
- **WHEN** Forced Adjacency Constraint Movement 求解
- **THEN** 相关 request terminal / unresolved
- **AND** 系统不提交复杂图刚体平移结果
- **AND** 系统不执行全局占位搜索
- **AND** 求解在有界预算内稳定结束

### Requirement: Forced Adjacency Constraint Blocking Boundary
Forced Adjacency Constraint Movement SHALL 只生成 movement contribution 或 approved terminal，不直接处理位置提交。scope 内 co-moving Body 互相腾出的格子由现有 Movement Solve 处理；scope 外 Pushable blocker SHALL 继续走现有 MovePush downstream request 路径；墙或不可推动 blocker SHALL 使相关 movement blocked / failed，禁止部分提交。

#### Scenario: Scope 外 Pushable blocker 创建 downstream PushRequest
- **GIVEN** A--B 是强制相邻约束 relation
- **AND** A 收到向右 movement contribution
- **AND** B 的目标格被 scope 外 Pushable blocker 占用
- **WHEN** Movement Solve 产生 `BlockedByPushable`
- **THEN** Forced Adjacency distance validation 不会在 MovePush handler 前 terminal 原始 request
- **AND** MovePush handler 按现有流程创建 downstream `PushRequest`
- **AND** 当前 tick 不提交 A 已移动而 B 留在原地的半成品

#### Scenario: Wall blocker 阻止整个 scope
- **GIVEN** A--B 是强制相邻约束 relation
- **AND** A 收到向右 movement contribution
- **AND** B 的目标格被不可推动 wall 占用
- **WHEN** Movement Solve / Plan 完成
- **THEN** 相关 request failed / blocked
- **AND** A 与 B 都不提交部分位移

### Requirement: Forced Adjacency Constraint Diagnostics
Forced Adjacency Constraint Movement SHALL 保留 Unity Console 诊断日志，直到用户明确要求删除。日志 SHALL 使用强制相邻约束术语，覆盖 root input、Body-normalized edge、same-Body ignore、connected component、generated contribution、pushable defer、distance validation 和 terminal / conflict reason。

#### Scenario: 求解时输出可诊断日志
- **GIVEN** current tick 存在强制相邻约束 movement root
- **WHEN** Forced Adjacency Constraint Movement 求解
- **THEN** Unity Console 日志包含 `[DEBUG-forced-adjacency]`
- **AND** 日志包含 tick、root request、root Body、direction、endpoint count、Body edge、component size 和 decision
- **AND** terminal / conflict 时日志包含 reason 和 related entity

### Requirement: Forced Adjacency Constraint Boundary
Forced Adjacency Constraint Movement SHALL 始终只是 Movement producer / validator。它 SHALL NOT 创建、销毁、retag 或 mutate constraint relation facts，SHALL NOT 绕过 Movement Reducer、Solve、Plan、Arbitration、Commit 或 Result lifecycle，且 SHALL NOT 保留和 SnakeTendon / SnakeLink 并行的正式求解路径。

#### Scenario: 系统只写 approved movement outputs
- **WHEN** Forced Adjacency Constraint Movement 处理 current tick input
- **THEN** 所有移动意图都表达为 `BehaviorMovementContribution`
- **AND** 失败只通过 approved request terminal path 收口
- **AND** 最终 position authority 仍属于现有 movement commit path
- **AND** relation authority 仍属于 Graph lifecycle
- **AND** 没有第二套 SnakeTendon / SnakeLink movement solver 同时作为正式路径运行

## ADDED Requirements

### Requirement: SnakeLink Undirected Body Trail Movement
SnakeLink Movement SHALL 作为 Movement module 读取 current tick movement contribution 和无向 SnakeLink relation，将每个 endpoint 归一到所属 `Body` 后，沿 SnakeLink body graph 传播每个 connected Body 的本 tick movement direction。root Body SHALL 使用原始 contribution direction；可明确填入父 Body 旧格的相邻 Body SHALL 使用 `parentCell - childCell` direction；侧向分支或歧义分支 SHALL 继承父 Body direction 以保持连接。它 MUST NOT 按固定 leader / follower 解释 SnakeLink，MUST NOT 基于 actor / subject / target 身份拆业务分支，MUST NOT 创建新的行为作用单元，且 MUST NOT 写 `GridPosition`、`BodyMember`、`GraphEdge`、`BehaviorConsequencePlan`、`BehaviorResult` 或 Presentation authority facts。

#### Scenario: 直线链转弯时按旧格蛇行
- **GIVEN** A、B、C 是三个可移动 Body
- **AND** A--B、B--C 是已落地 SnakeLink relation
- **AND** A 位于 `(0,0)`，B 位于 `(-1,0)`，C 位于 `(-2,0)`
- **AND** A 在 current tick 收到向上移动一格的 Move contribution
- **WHEN** SnakeLink Movement 在 Movement Reducer 前求解
- **THEN** 系统为 B 追加向右 movement contribution，使 B 进入 A 的旧格 `(0,0)`
- **AND** 系统为 C 追加向右 movement contribution，使 C 进入 B 的旧格 `(-1,0)`
- **AND** A、B、C 的 movement 进入标准 Movement Reducer / Solve / Plan / Commit path

#### Scenario: 中段侧向 Push 时链条作为一条杆移动
- **GIVEN** A、B、C 通过 SnakeLink relation A--B 和 B--C 连接
- **AND** B 收到向右移动一格的 Push contribution
- **WHEN** SnakeLink Movement 求解
- **THEN** A、B、C 均按向右方向参与本次 movement
- **AND** A 不会因为旧的单向关系被留在原地
- **AND** 因为 B 的移动方向垂直于链条方向，A 与 C 作为侧向连接继承 B 的方向

#### Scenario: 端点被 Push 时仍按旧格蛇行
- **GIVEN** A--B--C 是已落地 SnakeLink relation
- **AND** A 位于 `(0,0)`，B 位于 `(-1,0)`，C 位于 `(-2,0)`
- **AND** A 收到向上移动一格的 Push contribution
- **WHEN** SnakeLink Movement 求解
- **THEN** B 进入 A 的旧格
- **AND** C 进入 B 的旧格
- **AND** 系统不因为 request 是 Push 就把整条链刚体平移

### Requirement: SnakeLink Multiple Connections
SnakeLink Movement SHALL 支持同一个 Body 通过多个 SnakeLink 连接到多个 Body。分叉 SHALL 按同一传播树处理：至多一条相邻边作为旧格传递主链，其余侧向或歧义分支继承父节点方向，避免分离。

#### Scenario: 分叉中一条链蛇行，侧向分支被携带
- **GIVEN** A--B、B--C、B--D、D--E、E--F 是已落地 SnakeLink relation
- **AND** A 位于 `(-1,0)`，B 位于 `(0,0)`，C 位于 `(1,0)`，D 位于 `(0,-1)`，E 位于 `(1,-1)`，F 位于 `(1,-2)`
- **AND** B 收到向左移动一格的 movement contribution
- **WHEN** SnakeLink Movement 求解
- **THEN** B 使用向左 direction
- **AND** A 作为 B 前方被占用方向继承向左 direction
- **AND** C 进入 B 的旧格
- **AND** D 继承 B 的向左 direction
- **AND** E 进入 D 的旧格
- **AND** F 进入 E 的旧格

#### Scenario: 旧格候选目标已被预定时回退为侧向携带
- **GIVEN** A--B、C--B、C--D 是已落地 SnakeLink relation
- **AND** A 位于 `(4,4)`，B 位于 `(4,3)`，C 位于 `(3,3)`，D 位于 `(3,2)`
- **AND** A 收到向下 movement contribution
- **WHEN** SnakeLink Movement 求解 C 相对 B 的旧格蛇行候选
- **AND** C 的旧格候选目标 `(4,3)` 已被 A 预定为最终格
- **THEN** C SHALL 回退为继承 B 的向下 direction
- **AND** D SHALL 继承 C 的向下 direction 或使用不冲突的旧格方向
- **AND** 本次 movement scope 中不得生成两个 Body 占用同一目标格的 plan

#### Scenario: RigidBody endpoint 归一到 Body
- **GIVEN** tile A 和 tile A2 属于同一个 `RigidBodyScopeTag` Body X
- **AND** tile A 与 tile B 通过 SnakeLink 连接
- **WHEN** Body X 收到向左 movement contribution
- **THEN** SnakeLink Movement 将 A endpoint 归一到 Body X
- **AND** Body X 与 B 所属 Body 同属本次 movement scope
- **AND** Body X 内部成员仍由现有 Body movement path 移动

#### Scenario: 同 Body 内 SnakeLink 被忽略
- **GIVEN** tile A 和 tile B 已经属于同一个 `RigidBodyScopeTag` Body X
- **AND** A 与 B 之间存在 SnakeLink relation
- **WHEN** Body X 收到 movement contribution
- **THEN** SnakeLink Movement 不因为 A--B 生成额外 contribution
- **AND** 日志记录该 link 因 same Body 被忽略

### Requirement: SnakeLink Cycle Terminal Without Rotation
SnakeLink Movement SHALL 在 graph 包含 cycle 时稳定结束。v1 SHALL NOT 做自然轮转、占位传播、环方向选择、无限转圈或刚体平移伪装；触达 cycle 时 SHALL terminal / unresolved 相关 request。

#### Scenario: 触达环时失败
- **GIVEN** A--B、B--C、C--D、D--A 形成 SnakeLink cycle
- **AND** C 收到向上 movement contribution
- **WHEN** SnakeLink Movement 求解
- **THEN** 相关 request terminal / unresolved
- **AND** A、B、C、D 不提交刚体平移结果
- **AND** 系统不会产生 C->B、B->A、A->D、D->C 的轮转结果
- **AND** 求解在 O(V + E) 范围内结束

### Requirement: SnakeLink Blocking And Pushable Boundary
SnakeLink Movement SHALL 只生成 movement contribution 或 approved terminal，不直接处理位置提交。scope 内 co-moving Body 互相腾出的格子由现有 Movement Solve 处理；scope 外 Pushable blocker SHALL 继续走现有 MovePush downstream request 路径；墙或不可推动 blocker SHALL 使相关 movement blocked / failed，禁止部分提交。

#### Scenario: Scope 外 Pushable blocker 创建 downstream PushRequest
- **GIVEN** A--B 是 SnakeLink relation
- **AND** A 收到向右 movement contribution
- **AND** B 的目标格被 scope 外 Pushable blocker 占用
- **WHEN** Movement Solve 产生 `BlockedByPushable`
- **THEN** SnakeLink distance validation 不会在 MovePush handler 前 terminal 原始 request
- **AND** MovePush handler 按现有流程创建 downstream `PushRequest`
- **AND** 当前 tick 不提交 A 已移动而 B 留在原地的半成品

#### Scenario: Wall blocker 阻止整个 scope
- **GIVEN** A--B 是 SnakeLink relation
- **AND** A 收到向右 movement contribution
- **AND** B 的目标格被不可推动 wall 占用
- **WHEN** Movement Solve / Plan 完成
- **THEN** 相关 request failed / blocked
- **AND** A 与 B 都不提交部分位移

### Requirement: SnakeLink Distance Invariant And Conflict Handling
SnakeLink Movement SHALL 对本 tick 触达的 SnakeLink edge 保持最终 Manhattan distance = 1。已分离 edge 被触达时 MUST NOT 通过 connected set 平移隐藏错误。一个 SnakeLink connected component 在同一 tick 内出现多个 root movement 时，v1 SHALL 只去重同 request / 同方向重复 contribution；不同方向或不同 request SHALL terminal / conflict，直到另一个 approved change 定义合并规则。

#### Scenario: 已分离 edge 被触达时失败
- **GIVEN** A--B 是 SnakeLink relation
- **AND** A 位于 `(0,0)`，B 位于 `(3,0)`
- **AND** A 收到向右 movement contribution
- **WHEN** SnakeLink Movement 或 post-solve distance validation 处理该 edge
- **THEN** 相关 request terminal / unresolved
- **AND** 日志记录 invalid separated edge
- **AND** 系统不通过让 A 和 B 同方向移动来把分离状态伪装成合法

#### Scenario: 多 root 不同方向冲突
- **GIVEN** A--B--C 属于同一个 SnakeLink connected component
- **AND** A 收到向右 Move contribution
- **AND** C 在同一 tick 收到向上 Push contribution
- **WHEN** SnakeLink Movement 求解
- **THEN** 两个 root request 被标记为 conflict / terminal
- **AND** 不提交任何只满足其中一个 root 的部分 movement

#### Scenario: 同 request 同方向重复输入去重
- **GIVEN** A--B 属于同一个 SnakeLink connected component
- **AND** A 和 B 已经拥有同一 related request 的向右 movement contribution
- **WHEN** SnakeLink Movement 求解
- **THEN** 系统不为 B 添加重复 SnakeLink contribution
- **AND** movement strength 不会因 SnakeLink 被放大

### Requirement: SnakeLink Diagnostics
SnakeLink Movement SHALL 保留 Unity Console 诊断日志，直到用户明确要求删除。日志 SHALL 覆盖 root input、Body-normalized edge、same-Body ignore、connected component、generated contribution、pushable defer、distance validation 和 terminal / conflict reason。

#### Scenario: 求解时输出可诊断日志
- **GIVEN** current tick 存在 SnakeLink movement root
- **WHEN** SnakeLink Movement 求解
- **THEN** Unity Console 日志包含 tick、root request、root Body、direction、endpoint count、Body edge、component size 和 decision
- **AND** terminal / conflict 时日志包含 reason 和 related entity

### Requirement: SnakeLink Movement Boundary
SnakeLink Movement SHALL 始终只是 Movement producer / validator。它 SHALL NOT 创建、销毁、retag 或 mutate SnakeLink relation facts，SHALL NOT 绕过 Movement Reducer、Solve、Plan、Arbitration、Commit 或 Result lifecycle。

#### Scenario: 系统只写 approved movement outputs
- **WHEN** SnakeLink Movement 处理 current tick input
- **THEN** 所有移动意图都表达为 `BehaviorMovementContribution`
- **AND** 失败只通过 approved request terminal path 收口
- **AND** 最终 position authority 仍属于现有 movement commit path
- **AND** relation authority 仍属于 Graph lifecycle

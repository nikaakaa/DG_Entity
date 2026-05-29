## ADDED Requirements

### Requirement: 最终对象效果仲裁边界
行为 final plan arbitration MUST 覆盖作用到同一权威对象、同一权威事实或同一排他 final effect key 的最终效果冲突与共存规则，包括来自不同行为模块的效果。具体模块在产出 final effect 之后，不得私下决定跨模块最终 winner。

#### Scenario: 跨模块 final effect 使用冲突键
- **GIVEN** 两个模块在同一 tick 产出 final effect
- **AND** 这两个 effect 指向同一权威对象、同一权威事实或同一排他 final effect key
- **WHEN** 这些 effect 可能冲突，或需要确定性的共存选择
- **THEN** 它们必须携带显式 plan conflict key，或已批准的等价 final arbitration key
- **AND** 最终接受或拒绝必须在 Commit 前由 Plan Arbitration 或已批准的最终仲裁边界决定

#### Scenario: Module reducer 只处理同域输入
- **GIVEN** 多个输入属于同一个 module domain，例如 movement contribution 或 damage contribution
- **WHEN** 该 domain 有已批准 reducer 或 solver
- **THEN** module reducer 或 solver 可以在 final plan 创建前合并、抵消、夹取、叠加或拒绝这些同域输入
- **AND** 它不得私下决定自己与无关模块 final effect 之间的冲突

#### Scenario: 同一对象多行为效果不隐藏在单个模块里
- **GIVEN** 同一个对象在同一 tick 收到不同 behavior family 的 final effect
- **WHEN** 这些 effect 包括 move、rotate、destroy、damage、tag、attribute、relation 或未来已批准效果
- **THEN** 冲突或共存决策必须通过 final plan conflict key、effect key、authority fact key 或已批准等价键表达
- **AND** 该决策不得依赖具体行为名、module query 顺序或某个模块独占该对象的所有权

#### Scenario: Commit 只写已接受 final effect
- **GIVEN** final arbitration 已经接受和拒绝 plans 或 effects
- **WHEN** Commit 运行
- **THEN** Commit 只为已接受且属于自己已批准 authority boundary 的 final effect 写权威事实
- **AND** 被拒绝或未完成仲裁的 final effect 不得写权威事实

### Requirement: 聚合点职责分类
行为管线聚合 MUST 按职责分类：Claim Arbitration 处理显式执行资源，Module Reducer / Solver 处理同域输入，Plan Arbitration 处理最终对象 / 事实冲突，Commit 处理权威写入。

#### Scenario: Claim 不合并行为效果
- **WHEN** request 声明显式执行资源
- **THEN** Claim Arbitration 可以接受或拒绝这些 resource claim
- **AND** 它不得合并 movement vector、叠加 damage、选择最终对象效果 winner 或写事实

#### Scenario: Module reducer 不拥有最终跨域冲突
- **WHEN** 一个模块聚合自己的 typed input
- **THEN** 它可以产出该 module domain 的 final plan 或 typed final effect
- **AND** 与其他模块 final effect 的跨域冲突必须留给 Plan Arbitration 或已批准的最终仲裁边界

#### Scenario: Plan arbitration 不聚合原始 module input
- **WHEN** final plan 到达 Plan Arbitration
- **THEN** Plan Arbitration 读取 final plan metadata、conflict key、priority、stable sort data、request id、plan id 和已批准 final arbitration key
- **AND** 它不得读取原始 module contribution buffer 来执行模块专属 reducer

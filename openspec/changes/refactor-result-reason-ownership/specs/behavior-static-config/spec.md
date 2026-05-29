## MODIFIED Requirements
### Requirement: 模块拥有自己的静态声明
行为模块 MUST 拥有它引入的 request type、input slot、输出、result reason、plan effect、conflict key、resolver contract 和 authority boundary 的静态声明。构建或烘焙步骤必须把模块声明聚合成统一 catalog，行为管线运行时只消费该 catalog。Core static id 只保留真正跨模块通用的空值、基础 policy / claim resource、共享阶段 result reason 或已批准通用 binding，不得成为 Movement、RigidBody、MovePush 专属 result reason 或其它具体业务 id 的长期归属地。

#### Scenario: 模块声明自己的契约
- **WHEN** 一个行为模块支持某个 request type 或 final effect
- **THEN** 该模块提供它支持的 id、必需输入槽、已批准管线阶段、typed output、result reason id、conflict key id、resolver contract id 等静态声明
- **AND** 共享的 runtime、request、resolver、plan arbitration、commit、result lifecycle 系统不硬编码该模块的具体业务名

#### Scenario: 统一 catalog 只是元数据
- **WHEN** 模块声明被聚合进统一 catalog
- **THEN** catalog 只作为 declaration、validation、routing 和契约查询的元数据
- **AND** 它不得执行 reducer 算法、求解世界事实、选择 plan winner、写权威事实或创建私有 result 路径

#### Scenario: 中心管线不拥有所有行为实例的 switch
- **WHEN** 新增一个行为模块
- **THEN** 该模块可以增加自己的声明元数据和接入已批准阶段的具体系统
- **AND** 行为管线不需要新增覆盖所有具体行为实例的中心 switch

#### Scenario: Core static ids 不拥有 Movement / RigidBody 业务 id
- **WHEN** `BehaviorCoreStaticIds` 或等价 Core static id 容器被检查
- **THEN** 它不声明 `GridDisplacementInput`
- **AND** 它不声明 `TargetScopedRigidBodyResolver`
- **AND** Movement / RigidBody 相关 id 来自模块静态声明、`IdRegistry`、generated catalog 或等价模块所有权位置

#### Scenario: Core result reasons 不拥有 MovePush 业务原因
- **WHEN** Pipeline common result reason 常量或等价 Core result reason 容器被检查
- **THEN** 它不声明 `PushRequestCreated`
- **AND** `PushRequestCreated` 的数字 id 来自 `IdRegistry`、generated catalog 或 MovePush 模块所有权位置
- **AND** VM branch、request-result lifecycle 和测试读取同一个 `BehaviorResultReasonId`

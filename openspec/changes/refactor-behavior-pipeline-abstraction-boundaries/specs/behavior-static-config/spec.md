## MODIFIED Requirements
### Requirement: 业务扩展点使用 id
行为静态配置 MUST 用稳定 id 表达业务扩展点。枚举只允许用于长期稳定的管线控制流，不得承载会持续扩展的业务语义。

#### Scenario: 业务概念使用 id
- **WHEN** 静态配置命名 request type、input slot、input type、resolver contract、scope、target binding、policy、claim resource、module、result reason、trace kind、plan kind、effect kind、authority fact kind、conflict key 或 commit boundary
- **THEN** 这些概念必须由稳定 id 表达
- **AND** 新增行为、模块、原因、效果、trace kind 或冲突键时，不需要扩展中心化业务枚举

#### Scenario: 稳定流程可以保留 enum-like 表达
- **WHEN** 静态配置或运行时数据描述 request step、branch、jump、wait、finish、fail、exact match、any match、plan status、trace enabled state 这类稳定控制流
- **THEN** 这些概念可以使用 enum-like 值
- **AND** 它们不得承载 Move、Push、Damage、Rope、tag 名称、trace business kind 或 result reason 等具体业务含义

#### Scenario: Result 具体原因使用 id
- **WHEN** 一个 request 以 push-created、no-resource、immune、target-missing、blocked-by-policy 或 commit-failed 等具体原因结束
- **THEN** 该具体原因必须表示为 `ResultReasonId` 或已批准的等价 id
- **AND** 行为程序的 branch 配置不需要扩展中心化具体 result enum

### Requirement: 模块拥有自己的静态声明
行为模块 MUST 拥有它引入的 request type、input slot、输出、result reason、trace kind、plan kind、plan effect、conflict key、authority fact kind、resolver contract 和 authority boundary 的静态声明。构建或烘焙步骤必须把模块声明聚合成统一 catalog，行为管线运行时只消费该 catalog。Core static id 只保留真正跨模块通用的空值、基础 policy / claim resource 或已批准通用 binding，不得成为 Movement、RigidBody、GridPosition 或其它具体业务 id 的长期归属地。

#### Scenario: 模块声明自己的契约
- **WHEN** 一个行为模块支持某个 request type、trace kind 或 final effect
- **THEN** 该模块提供它支持的 id、必需输入槽、已批准管线阶段、typed output、result reason id、trace kind id、conflict key id、resolver contract id 等静态声明
- **AND** 共享的 runtime、request、resolver、plan arbitration、commit、trace、result lifecycle 系统不硬编码该模块的具体业务名

#### Scenario: 统一 catalog 只是元数据
- **WHEN** 模块声明被聚合进统一 catalog
- **THEN** catalog 只作为 declaration、validation、routing、debug label 和契约查询的元数据
- **AND** 它不得执行 reducer 算法、求解世界事实、选择 plan winner、写权威事实或创建私有 result 路径

#### Scenario: 中心管线不拥有所有行为实例的 switch
- **WHEN** 新增一个行为模块
- **THEN** 该模块可以增加自己的声明元数据和接入已批准阶段的具体系统
- **AND** 行为管线不需要新增覆盖所有具体行为实例的中心 switch

#### Scenario: Core static ids 不拥有 Movement / RigidBody / GridPosition 业务 id
- **WHEN** `BehaviorCoreStaticIds`、`BehaviorPlanStaticIds` 或等价 Core static id 容器被检查
- **THEN** 它不声明 `GridDisplacementInput`
- **AND** 它不声明 `TargetScopedRigidBodyResolver`
- **AND** 它不声明 `GridPositionFact`、`WriteGridPositionEffect`、`OccupyGridCellEffect` 或 `MoveTargetEffect` 这类 Movement/Grid 具体 id
- **AND** Movement / RigidBody / GridPosition 相关 id 来自模块静态声明、`IdRegistry`、generated catalog 或等价模块所有权位置


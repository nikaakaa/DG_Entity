# behavior-static-config Specification

## Purpose
TBD - created by archiving change add-behavior-static-config-contract. Update Purpose after archive.
## Requirements
### Requirement: 静态行为配置边界
行为静态配置 MUST 只描述稳定的行为管线契约，并使用 id 表达可扩展业务点；它不得携带某一次执行的运行时值。运行时值必须由玩家输入、AI、技能上下文、调试入口、网络输入或其他已批准 request source 在运行时提供。

#### Scenario: 配置只声明契约
- **GIVEN** 一个静态行为配置描述了某个 request step
- **WHEN** 该配置被准备给运行时使用
- **THEN** 它可以声明 `RequestTypeId`、输入槽、结果跳转目标、declaration catalog 条目、module id、policy id、result reason id
- **AND** 它不得包含具体运行时方向值、具体 target entity、本次伤害数值、当前 blocker、当前 winner 或临时查询结果

#### Scenario: 运行时来源提供值
- **GIVEN** 某个 request type 需要 direction、target、amount、source 或 context 之类的输入槽
- **WHEN** 玩家输入桥接、AI、调试工具、技能上下文、网络输入或其他已批准 request source 创建 request
- **THEN** 该来源通过已批准的运行时 request 数据提供具体值
- **AND** 静态配置只声明该输入槽是必需或支持的

#### Scenario: Declaration 不猜运行时值
- **GIVEN** 一个 request 缺少必需的运行时输入槽
- **WHEN** request declaration 阶段处理该 request
- **THEN** declaration 可以通过已批准的 request-result 生命周期拒绝或失败该 request
- **AND** declaration 不得从静态配置里猜测方向、目标、数值或等价运行时值

### Requirement: 业务扩展点使用 id
行为静态配置 MUST 用稳定 id 表达业务扩展点。枚举只允许用于长期稳定的管线控制流，不得承载会持续扩展的业务语义。

#### Scenario: 业务概念使用 id
- **WHEN** 静态配置命名 request type、input slot、input type、resolver contract、scope、target binding、policy、claim resource、module、result reason、plan kind、effect kind、conflict key 或 commit boundary
- **THEN** 这些概念必须由稳定 id 表达
- **AND** 新增行为、模块、原因、效果或冲突键时，不需要扩展中心化业务枚举

#### Scenario: 稳定流程可以保留 enum-like 表达
- **WHEN** 静态配置或运行时数据描述 request step、branch、jump、wait、finish、fail、exact match 或 any match 这类稳定控制流
- **THEN** 这些概念可以使用 enum-like 值
- **AND** 它们不得承载 Move、Push、Damage、Rope、tag 名称或 result reason 等具体业务含义

#### Scenario: Result 具体原因使用 id
- **WHEN** 一个 request 以 push-created、no-resource、immune、target-missing、blocked-by-policy 或 commit-failed 等具体原因结束
- **THEN** 该具体原因必须表示为 `ResultReasonId` 或已批准的等价 id
- **AND** 行为程序的 branch 配置不需要扩展中心化具体 result enum

### Requirement: 模块拥有自己的静态声明
行为模块 MUST 拥有它引入的 request type、input slot、输出、result reason、plan effect、conflict key、resolver contract 和 authority boundary 的静态声明。构建或烘焙步骤必须把模块声明聚合成统一 catalog，行为管线运行时只消费该 catalog。Core static id 只保留真正跨模块通用的空值、基础 policy / claim resource 或已批准通用 binding，不得成为 Movement、RigidBody 或其它具体业务 id 的长期归属地。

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

### Requirement: Request Declaration Catalog 边界
Request declaration catalog 条目 MUST 把 `RequestTypeId` 映射到 declaration 阶段允许使用的契约，例如输入槽要求、resolver contract、scope 或 target binding id、policy id、claim resource id、module id 和 result reason 词汇。应用 catalog 条目必须停留在 request declaration 阶段。

#### Scenario: Declaration catalog 应用契约
- **GIVEN** 一个 request 的 `RequestTypeId` 存在 catalog 条目
- **WHEN** request declaration 阶段处理该 request
- **THEN** 它可以写入已批准的 request declaration 数据、typed input marker 或 translated typed input component、resolver contract marker、policy marker、claim requirement marker、module routing marker 和 result vocabulary reference
- **AND** 它不得解析目标、创建 claim candidate、聚合 module input、创建 final plan、创建 downstream request、创建 behavior result 或写权威事实

#### Scenario: 缺失 catalog 条目时确定性失败
- **GIVEN** 一个 request 需要 declaration，但没有匹配 catalog 条目
- **WHEN** declaration validation 运行
- **THEN** 该 request 必须通过已批准的 terminal 与 request-result 生命周期确定性失败或被拒绝
- **AND** 系统不得根据业务名或 ECS query 顺序猜测 fallback module

#### Scenario: Catalog 不创建第二条管线
- **WHEN** 一个 request 通过静态 catalog 元数据完成 declaration
- **THEN** 它继续进入现有行为服务阶段
- **AND** catalog 不得创建 EventBus、隐藏队列、私有 TickPipeline、私有 commit path 或私有 result lifecycle

### Requirement: 静态行为程序使用 request 与 result id
行为程序配置 MUST 把行为流程表达为静态 request 发起、等待与 result 分支数据。它必须基于稳定 result class id 与 reason id 分支，而不是基于具体业务枚举或调试字符串。

#### Scenario: Program 发出 request id
- **GIVEN** 一个行为程序 step 会发起 request
- **WHEN** runtime 推进到该 step
- **THEN** 它使用配置的 `RequestTypeId` 创建标准 request envelope
- **AND** runtime 不需要知道该 request type 背后的 module、resolver、reducer、solver、plan、commit 或具体业务实现

#### Scenario: Program 按 result id 分支
- **GIVEN** runtime 已消费一个匹配的 behavior result
- **WHEN** branch step 评估 last result
- **THEN** 它可以按 `ResultClassId`、`ResultReasonId` 以及 exact / any reason match mode 匹配
- **AND** 它不得匹配调试字符串或具体 module type name

#### Scenario: Program config 不执行模块策略
- **WHEN** 行为程序根据 request result 分支
- **THEN** 它只更新运行时控制流
- **AND** 它不得运行 module reducer、选择 plan winner、写权威事实，或直接创建 downstream request，除非后续已批准 request step 再发起标准 request

### Requirement: Result 语义直接迁移到 id
本 change 涉及的现有 result 语义 MUST 直接迁移为 `ResultClassId` / `ResultReasonId` 或已批准等价 id。实现不得保留旧 result enum 作为兼容输出、branch 条件或并行 result 事实来源。

#### Scenario: 旧 result enum 不形成桥接路径
- **GIVEN** 现有行为结果语义被纳入本 change 的实现范围
- **WHEN** 行为结果被写入、消费或用于行为程序分支
- **THEN** 写入与消费路径必须使用 `ResultClassId` / `ResultReasonId` 或已批准等价 id
- **AND** 系统不得同时输出旧 enum 与新 id 供不同消费者选择

#### Scenario: 迁移后仍保持单一路径
- **GIVEN** 旧 result enum 语义已经迁移到 id
- **WHEN** Runtime、Result Lifecycle 或测试读取行为结果
- **THEN** 它们读取同一套 id 结果数据
- **AND** 不存在用于兼容旧 enum 的额外 result entity、额外 component、额外 event 或额外 branch path


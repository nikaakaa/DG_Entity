# behavior-static-config-tables Specification

## Purpose
TBD - created by archiving change add-behavior-static-config-tables. Update Purpose after archive.
## Requirements
### Requirement: Excel 行为静态配置表源
行为静态配置表源 MUST 以 Excel 作为人工编辑源，并通过 Luban schema 描述表结构、字段类型、复合字段和基础引用校验。表源只能表达静态契约，不得携带某一次行为执行的运行时值。

#### Scenario: 表源只描述静态契约
- **GIVEN** 一个行为 request declaration 在 Excel 表中配置
- **WHEN** 该表被 Luban 读取并生成配置数据
- **THEN** 表中可以声明 request id、module id、input slot id、resolver contract id、policy id、claim resource id、result reason id 和 trace label
- **AND** 表中不得包含运行时方向、target entity、当前 blocker、本 tick winner、当前格子查询结果或本次执行数值

#### Scenario: 表结构不退化成宽表
- **GIVEN** 某个行为配置需要多个输入槽、多个 result transition 或多个 effect 声明
- **WHEN** 设计 Excel 表结构
- **THEN** 表结构 MUST 使用 Luban 支持的拆表、bean、list、set、map、子标题头、紧凑格式或等价结构化表达
- **AND** 不得通过大量 `input1`、`input2`、`input3`、`result1`、`result2` 空列来表达可变长度数据

### Requirement: IdRegistry 显式数字 id 分配
行为静态配置 MUST 使用 `IdRegistry` 表显式分配所有可扩展业务 id 的运行时数字值。业务表可以填写中文或字符串 id，但运行时生成 catalog MUST 只消费 `IdRegistry` 解析后的数字 id。

#### Scenario: 字符串 id 解析为数字 id
- **GIVEN** `IdRegistry` 中存在 `id = 移动请求`、`kind = RequestType`、`numericId = 2001`
- **AND** `RequestDeclaration` 表中通过 `requestId = 移动请求` 引用它
- **WHEN** 生成运行时 catalog
- **THEN** 生成结果中的 `RequestTypeId` MUST 使用数字值 `2001`
- **AND** 运行时 catalog 不得依赖字符串 `移动请求` 做匹配

#### Scenario: 重复或缺失 id 失败
- **GIVEN** `IdRegistry` 存在重复 `id`、重复 `kind + numericId` 或业务表引用了不存在的 id
- **WHEN** 执行表生成或配置校验
- **THEN** 生成 MUST 失败
- **AND** 错误信息 MUST 指向冲突或缺失的 id

#### Scenario: id kind 必须匹配字段语义
- **GIVEN** `RequestDeclaration.moduleId` 字段需要引用 `kind = Module`
- **WHEN** 表中填入一个 `kind = RequestType` 的 id
- **THEN** 生成或校验 MUST 失败
- **AND** 运行时不得收到 kind 错误的数字 id

### Requirement: Request Declaration 表生成 Catalog
Request Declaration 表 MUST 能生成行为 declaration stage 可直接消费的静态 catalog。第一版 catalog 至少覆盖 request type、module、required input slot、resolver contract、policy、claim resource、missing input reason 和 trace label。

#### Scenario: Move declaration 等价生成
- **GIVEN** Excel 表中配置了 Move request declaration
- **WHEN** 生成静态 catalog
- **THEN** 生成的 Move declaration MUST 与当前手写 Move catalog 语义等价
- **AND** 它仍然只声明 `GridDisplacementInput`、`TargetScopedRigidBodyResolver`、`NonePolicy`、`NoneClaimResource`、缺输入 result reason 和 trace label

#### Scenario: Push declaration 等价生成
- **GIVEN** Excel 表中配置了 Push request declaration
- **WHEN** 生成静态 catalog
- **THEN** 生成的 Push declaration MUST 与当前手写 Push catalog 语义等价
- **AND** 它不得新增 Push 专用运行时分支或私有管线入口

#### Scenario: Catalog 只服务 declaration
- **WHEN** declaration stage 使用生成 catalog 处理 request
- **THEN** 它只能写入已批准的 declaration 契约数据或 typed marker
- **AND** 它不得创建 contribution、final plan、downstream request、behavior result、transient event 或权威事实

### Requirement: 生成 Catalog 不形成分裂路径
生成 catalog MUST 替代长期手写 static catalog 路径。实现可以短期使用旧常量作为测试 oracle，但运行时不得长期保留手写 catalog 和生成 catalog 两条可选路径。

#### Scenario: 运行时只有一条 catalog 路径
- **GIVEN** 生成 catalog 已接入 declaration stage
- **WHEN** 运行时处理 Move 或 Push request
- **THEN** declaration stage MUST 通过生成 catalog 查询静态契约
- **AND** 运行时不得根据条件在手写 MovePush catalog 和生成 catalog 之间切换

#### Scenario: 旧语义只用于迁移验证
- **GIVEN** 实现阶段需要确认生成数据与旧手写语义一致
- **WHEN** 编写自动测试
- **THEN** 测试可以把旧手写常量作为期望值或 oracle
- **AND** 该 oracle 不得成为生产运行时的第二条 catalog 数据源

### Requirement: Python 只写 Excel 源表
Python 工具 MUST 只用于创建或更新 Excel 源表、写入样例数据和执行离线校验。Python 工具不得进入 Unity 运行时，也不得绕过 Luban schema 直接生成权威运行时事实。

#### Scenario: Python 创建稳定样表
- **WHEN** 执行 Python workbook writer
- **THEN** 它 MUST 创建或更新 Luban 可读取的 Excel workbook、sheet、表头、类型行、注释行和 Move / Push 样例数据
- **AND** 重复执行在输入不变时 MUST 产生稳定输出

#### Scenario: Python 不替代运行时管线
- **WHEN** Unity 运行行为 request
- **THEN** Python 工具不得被运行时调用
- **AND** Python 工具不得生成 `GridPosition`、plan winner、behavior result 或其他权威运行时事实

### Requirement: Luban 校验与生成接入
行为静态配置表 MUST 接入现有 Luban 生成流程，并在引用或结构错误时失败。现有 smoke 表生成能力 MUST 在本 change 后继续可用。

#### Scenario: Luban 生成行为配置
- **GIVEN** 行为静态配置 schema 和 Excel 数据已存在
- **WHEN** 运行项目的 Luban 生成命令
- **THEN** 生成输出 MUST 包含行为静态配置对应的数据或代码
- **AND** `--validationFailAsError` 下的引用错误 MUST 阻止生成成功

#### Scenario: Smoke 配置仍可生成
- **GIVEN** 当前 smoke Luban 配置仍在仓库中
- **WHEN** 新增行为静态配置 schema 和数据
- **THEN** 原有 smoke 生成验证 MUST 继续通过
- **AND** 新表不得破坏已有 `Tables` 生成入口

### Requirement: 行为主管线不读取表源原始数据
Unity 行为运行时 MUST 只读取已生成、已解析、适合运行时消费的 catalog 数据。运行时不得解析 Excel 文件、Luban 原始文本、编辑器对象或反射 metadata。

#### Scenario: Runtime 消费数字 catalog
- **GIVEN** 行为静态配置已由 Excel / Luban / 生成步骤转换为运行时 catalog
- **WHEN** Unity 行为管线处理 request
- **THEN** runtime MUST 只读取数字 id 和生成后的静态 catalog
- **AND** runtime 不得打开 Excel、解析 Luban schema、扫描字符串业务名或依赖反射查找模块

#### Scenario: 新增行为不改主管线
- **GIVEN** 一个新行为只需要新增 request declaration 和接入已批准模块阶段
- **WHEN** 新增该行为
- **THEN** 变更 SHOULD 限制在 Excel 配置、IdRegistry 分配、生成 catalog 和必要模块策略 / typed module
- **AND** 不得为了该行为修改行为主管线、私有化聚合点或新增旁路事实写入


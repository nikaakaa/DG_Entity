# runtime-folder-layout Specification

## Purpose
TBD - created by archiving change refactor-runtime-folder-by-layer. Update Purpose after archive.
## Requirements
### Requirement: Runtime Folder Top-Level Boundaries

运行时代码目录 SHALL 先按装载 / 编译边界划分，再按项目领域层划分，而不是先按 DOTS 实现形态划分。

#### Scenario: AOT runtime exposes layer directories first

- **GIVEN** 开发者浏览 `Client/DG_ECS_Client/Assets/Game/Runtime/AOT`
- **WHEN** 他们查看 AOT 运行时代码的顶层目录
- **THEN** 他们能直接看到 `Infrastructure`、`Domain`、`Service`、`Presentation` 四层目录
- **AND** 不需要先进入 `ECS/Component` 或 `ECS/System` 才能判断模块所属领域层

#### Scenario: DOTS implementation shape is nested inside modules

- **GIVEN** 一个 AOT 运行时模块需要同时包含 ECS component 和 ECS system
- **WHEN** 该模块在目录中表达代码结构
- **THEN** `Components` 和 `Systems` 目录位于该领域模块内部
- **AND** `Component`、`System`、`Authoring`、`Baker` 不作为 AOT 运行时代码的第一层业务分类

### Requirement: AOT Folder Refactor Preserves Runtime Semantics

AOT 目录重构 SHALL preserve existing runtime behavior, assembly identity, ECS system ordering, and authority boundaries.

#### Scenario: Code move does not change ECS behavior

- **GIVEN** AOT ECS 文件被移动到新的四层目录结构
- **WHEN** Unity 编译并运行 EditMode 测试
- **THEN** 现有 ECS component shape、system group、update ordering 和 namespace 语义保持不变
- **AND** 测试结果与目录迁移前一致

#### Scenario: Assembly identity remains stable

- **GIVEN** `DG_ECS_Client.ECS` 程序集内的文件被迁移
- **WHEN** Unity 解析 asmdef 和测试程序集引用
- **THEN** `DG_ECS_Client.ECS` 程序集 name 保持不变
- **AND** EditMode 测试程序集仍能引用运行时代码

#### Scenario: Refactor does not create split authority path

- **GIVEN** 目录重构完成
- **WHEN** 检查 Tick、EntityLifecycle、Behavior Resolver、Arbitration、Commit 和 Presentation 的调用边界
- **THEN** 没有新增 EventBus、请求入口、Resolver、Commit、Presentation proxy 或 Domain 权威事实写入路径
- **AND** Presentation 仍然只读事实和 cue，不写 Domain 权威事实

### Requirement: HotUpdate Boundary Is Reserved Without Authority Bypass

HotUpdate SHALL be represented as a separate future loading boundary, but it MUST NOT bypass AOT authority pipelines or introduce unapproved ECS execution paths.

#### Scenario: HotUpdate provides data rather than authoritative writes

- **GIVEN** 未来 HotUpdate 提供行为配置、规则表、VM 指令数据或表现配置
- **WHEN** 这些数据影响运行时行为
- **THEN** 最终权威事实写入仍通过 AOT 中已批准的 Request、Resolver、Arbitration、Commit 和 Domain Fact 链路完成
- **AND** HotUpdate 不直接写 Domain 权威事实

#### Scenario: HotUpdate ECS path requires separate approval

- **GIVEN** 有人希望在 HotUpdate 下新增 ECS system、事实组件、实体销毁入口或 Presentation proxy
- **WHEN** 该能力会改变执行路径或权威事实来源
- **THEN** 必须先创建并批准单独的 OpenSpec change
- **AND** 不能把该能力混入目录重构实施

### Requirement: Path Documentation Tracks Folder Layout

Path and Goal documentation SHALL reflect the approved folder layout and preserve bidirectional dependency links after implementation.

#### Scenario: Path documents point to migrated files

- **GIVEN** AOT 文件完成目录迁移
- **WHEN** 开发者阅读相关 Path 文档
- **THEN** 文档中的当前代码路径指向新的 `Runtime/AOT/{Infrastructure,Domain,Service,Presentation}` 结构
- **AND** 不再把 `Runtime/AOT/ECS/{Component,System,Authoring,Baker}` 作为当前实现路径

#### Scenario: Dependency links remain bidirectional

- **GIVEN** 目录迁移修改了一个或多个 Path 文档
- **WHEN** 运行 Path dependency checker
- **THEN** 每个 `依赖了谁` 和 `被谁依赖` 链接都保持双向一致
- **AND** 不存在缺失文件、相对路径或单向链接错误

